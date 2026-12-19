using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class GuestInterviewController : MonoBehaviour
{
    private enum InterviewState
    {
        NoGuest,
        WaitingForTicket,
        ReceivingTicket,
        WaitingForQuestion,
        TypingAnswer,
        Decision
    }

    [Serializable]
    private sealed class QuestionButtonBinding
    {
        public string questionId = string.Empty;
        public Button button = null;
        public TMP_Text label;

        [NonSerialized] public UnityAction clickHandler;
    }

    [Header("Guest UI")]
    [SerializeField] private GameObject dialoguePanel;
    [SerializeField] private GameObject patiencePanel;

    [Header("Ticket")]
    [SerializeField] private GameObject ticketObject;
    [SerializeField] private GameObject ticketOnDesk;

    [Header("Patience UI")]
    [SerializeField] private Image patienceFill;
    [SerializeField] private TMP_Text patiencePercentText;
    [SerializeField] private TMP_Text patienceWarningText;
    [SerializeField, Min(0f)] private float patienceWarningThreshold = 20f;
    [SerializeField, Min(0f)] private float patienceDecayPerSecond = 0.5f;
    [SerializeField, Min(0f)] private float questionPatienceCost = 20f;

    [Header("Question UI")]
    [SerializeField] private List<QuestionButtonBinding> questionButtons = new List<QuestionButtonBinding>();
    [SerializeField] private TMP_Text answerText;
    [SerializeField, Min(0f)] private float typewriterSecondsPerCharacter = 0.03f;

    private readonly HashSet<string> askedQuestionIds = new HashSet<string>();
    private GuestData currentGuest;
    private InterviewState state = InterviewState.NoGuest;
    private InterviewState stateAfterTyping = InterviewState.NoGuest;
    private float patience;
    private Coroutine typingCoroutine;
    private bool ticketReceived;
    private bool warningShown;
    private Coroutine ticketAnimation;
    private RectTransform movingTicket;
    private Vector2 ticketStartPosition;
    private Vector3 ticketStartScale;

    public GuestData CurrentGuest => currentGuest;
    public bool CanSubmitDecision => state == InterviewState.WaitingForQuestion && patience > 0f;
    public float Patience => patience;

    private void Awake()
    {
        if (gameflow == null) gameflow = FindFirstObjectByType<GameFlow>();
        FindGuestUI();
        // Older prefabs reference the whole Panel. Resolve the actual ticket inside it.
        Transform ticketRoot = ticketObject != null ? ticketObject.transform : null;
        if (ticketRoot != null && ticketRoot.name != "Ticket")
        {
            Transform ticket = FindNamed(ticketRoot, "Ticket");
            if (ticket != null) ticketObject = ticket.gameObject;
        }
        if (ticketOnDesk == null && ticketRoot != null)
        {
            Transform desk = FindNamed(ticketRoot, "TicketOnDesk");
            if (desk != null) ticketOnDesk = desk.gameObject;
        }
        if (ticketOnDesk != null)
        {
            Image deskImage = ticketOnDesk.GetComponent<Image>();
            Sprite flat = Resources.Load<Sprite>("Art/UI/ticket_flat");
            if (deskImage != null && flat != null)
            {
                deskImage.sprite = flat;
                deskImage.color = Color.white;
                deskImage.raycastTarget = false;
            }
            ticketOnDesk.SetActive(false);
        }
        if (ticketObject != null)
        {
            ticketButton = ticketObject.GetComponent<Button>();
            if (ticketButton == null) ticketButton = ticketObject.GetComponentInChildren<Button>(true);
            if (ticketButton == null && ticketObject.GetComponent<Image>() != null)
                ticketButton = ticketObject.AddComponent<Button>();
            if (ticketButton != null)
            {
                if (ticketButton.targetGraphic != null) ticketButton.targetGraphic.raycastTarget = true;
                ticketButton.onClick.AddListener(NotifyTicketReceived);
            }
        }
        if (dialoguePanel != null) dialoguePanel.SetActive(false);
        if (patiencePanel != null) patiencePanel.SetActive(false);
        EnsureQuestionSlot();
        BindQuestionButtons();
        if (gameflow != null) gameflow.DayStarted += HandleDayStarted;
        SetTicketVisible(false);
        SetPatience(patience);
        RefreshQuestionButtons();
    }

    [SerializeField] private GameFlow gameflow;
    private Button ticketButton;

    private static Transform FindNamed(Transform root, string objectName)
    {
        foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
            if (child.name == objectName) return child;
        return null;
    }

    private void FindGuestUI()
    {
        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null) return;
        foreach (Transform item in canvas.GetComponentsInChildren<Transform>(true))
        {
            if (dialoguePanel == null && item.name == "DialoguePanel") dialoguePanel = item.gameObject;
            if (patiencePanel == null && item.name == "PatiencePanel") patiencePanel = item.gameObject;
        }
    }

    private void Update()
    {
        if (state != InterviewState.WaitingForQuestion || patience <= 0f)
            return;

        SetPatience(patience - patienceDecayPerSecond * Time.deltaTime);
        if (patience <= 0f)
        {
            ReportPatienceExpired();
            return;
        }
        if (!warningShown && patience <= patienceWarningThreshold && currentGuest != null)
        {
            warningShown = true;
            if (!string.IsNullOrWhiteSpace(currentGuest.warningLine))
            {
                StartTyping(currentGuest.warningLine, InterviewState.WaitingForQuestion);
                return;
            }
        }
        RefreshQuestionButtons();
    }

    private void HandleDayStarted(int day, List<GuestData> guests)
    {
        ReadBalance(day);
        ApplyQuestionSelection();
    }

    // 인내심 숫자는 Balance.csv를 따름. 없으면 인스펙터 값을 그대로 씀
    private void ReadBalance(int day)
    {
        Newspaper newspaper = gameflow.GetComponent<Newspaper>();
        if (newspaper == null || newspaper.Data == null) return;
        BalanceData balance = newspaper.Data.balance;
        patienceWarningThreshold = balance.warningThreshold;
        patienceDecayPerSecond = balance.timeDecay;

        // 뒤로 갈수록 질문 비용이 커짐. Days.csv가 비어 있으면 Balance.csv 값을 씀
        DayData dayData = newspaper.Data.days.Find(d => d.day == day);
        questionPatienceCost = dayData != null && dayData.questionCost > 0 ? dayData.questionCost : balance.questionCost;
    }

    private void OnDestroy()
    {
        if (gameflow != null) gameflow.DayStarted -= HandleDayStarted;
        if (ticketButton != null) ticketButton.onClick.RemoveListener(NotifyTicketReceived);
        foreach (QuestionButtonBinding binding in questionButtons)
        {
            if (binding.button != null && binding.clickHandler != null)
                binding.button.onClick.RemoveListener(binding.clickHandler);
        }
    }

    // Call after GuestView has displayed the guest.
    public void BeginGuest(GuestData guest)
    {
        StopTyping();
        StopTicketAnimation();
        warningShown = false;
        currentGuest = guest;
        askedQuestionIds.Clear();
        ApplyQuestionSelection();
        ticketReceived = false;
        if (ticketOnDesk != null) ticketOnDesk.SetActive(false);
        state = guest == null ? InterviewState.NoGuest : InterviewState.WaitingForTicket;
        stateAfterTyping = InterviewState.NoGuest;
        SetPatience(guest == null ? 0f : 100f);
        if (dialoguePanel != null) dialoguePanel.SetActive(false);
        if (patiencePanel != null) patiencePanel.SetActive(guest != null);

        if (answerText != null)
        {
            answerText.text = string.Empty;
            answerText.maxVisibleCharacters = int.MaxValue;
        }

        SetTicketVisible(false);

        if (guest != null)
        {
            // The caller displays GuestView before this method, so the ticket is revealed after the guest.
            SetTicketVisible(true);

            if (!string.IsNullOrWhiteSpace(guest.firstLine))
                StartTyping(guest.firstLine, InterviewState.WaitingForTicket);
        }

        RefreshQuestionButtons();
    }

    // The ticket button calls this after the player receives the ticket.
    public void NotifyTicketReceived()
    {
        if (currentGuest == null || ticketReceived)
            return;

        bool waitingForTicket = state == InterviewState.WaitingForTicket;
        bool greetingIsTyping = state == InterviewState.TypingAnswer
            && stateAfterTyping == InterviewState.WaitingForTicket;
        if (!waitingForTicket && !greetingIsTyping)
            return;

        ticketReceived = true;
        if (waitingForTicket) state = InterviewState.ReceivingTicket;
        else stateAfterTyping = InterviewState.ReceivingTicket;
        RefreshQuestionButtons();
        ticketAnimation = StartCoroutine(MoveTicketToDesk());
    }

    private IEnumerator MoveTicketToDesk()
    {
        if (ticketObject != null && ticketOnDesk != null)
        {
            movingTicket = ticketObject.GetComponent<RectTransform>();
            var destination = ticketOnDesk.GetComponent<RectTransform>();
            if (movingTicket != null && destination != null)
            {
                ticketStartPosition = movingTicket.anchoredPosition;
                ticketStartScale = movingTicket.localScale;
                Vector3 from = movingTicket.position;
                Vector3 to = destination.position;
                if (ticketButton != null) ticketButton.interactable = false;
                for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime * 2.5f)
                {
                    float smooth = Mathf.SmoothStep(0f, 1f, t);
                    movingTicket.position = Vector3.Lerp(from, to, smooth);
                    movingTicket.localScale = Vector3.Scale(ticketStartScale,
                        new Vector3(1f + 0.1f * smooth, 1f - 0.4f * smooth, 1f));
                    yield return null;
                }
                RestoreTicket();
            }
        }
        SetTicketVisible(false);
        if (ticketOnDesk != null) ticketOnDesk.SetActive(true);
        if (state == InterviewState.TypingAnswer)
            stateAfterTyping = InterviewState.WaitingForQuestion;
        else state = InterviewState.WaitingForQuestion;
        ticketAnimation = null;
        RefreshQuestionButtons();
    }

    private void RestoreTicket()
    {
        if (movingTicket == null) return;
        movingTicket.anchoredPosition = ticketStartPosition;
        movingTicket.localScale = ticketStartScale;
        movingTicket = null;
        if (ticketButton != null) ticketButton.interactable = true;
    }

    private void StopTicketAnimation()
    {
        if (ticketAnimation != null) StopCoroutine(ticketAnimation);
        ticketAnimation = null;
        RestoreTicket();
    }
    public void ReportPatienceExpired()
    {
        if (currentGuest == null || patience > 0f || state != InterviewState.WaitingForQuestion)
            return;
        if (gameflow == null || !gameflow.IsDayRunning)
        {
            Debug.LogError("[GuestInterview] Active GameFlow is required to report departure.", this);
            return;
        }

        GuestData guest = currentGuest;
        state = InterviewState.Decision;
        RefreshQuestionButtons();
        gameflow.ReportResult(guest, GuestData.Decision.Left);
    }

    public void NotifyDecisionStarted()
    {
        if (currentGuest == null || !ticketReceived)
            return;

        state = InterviewState.Decision;
        RefreshQuestionButtons();
    }

    private void EnsureQuestionSlot()
    {
        // 기본 4개와 날짜별 신문 질문 3개에 사용할 버튼을 준비한다.
        while (questionButtons.Count >= 2 && questionButtons.Count < 7)
        {
            Button previous = questionButtons[questionButtons.Count - 2]?.button;
            Button last = questionButtons[questionButtons.Count - 1]?.button;
            if (previous == null || last == null || last.transform.parent == null) return;
            var clone = Instantiate(last.gameObject, last.transform.parent, false).GetComponent<Button>();
            clone.name = "QuestionNewspaper_" + (questionButtons.Count + 1);
            var rect = clone.transform as RectTransform;
            var lastRect = last.transform as RectTransform;
            var previousRect = previous.transform as RectTransform;
            if (rect != null && lastRect != null && previousRect != null
                && last.transform.parent.GetComponent<UnityEngine.UI.LayoutGroup>() == null)
                rect.anchoredPosition = lastRect.anchoredPosition + (lastRect.anchoredPosition - previousRect.anchoredPosition);
            clone.transform.SetSiblingIndex(last.transform.GetSiblingIndex() + 1);
            questionButtons.Add(new QuestionButtonBinding { button = clone, label = clone.GetComponentInChildren<TMP_Text>(true) });
        }
        ArrangeQuestionButtons();
    }

    // 7개가 모두 나와도 질문판 안에 들어가게 같은 간격으로 놓음
    private void ArrangeQuestionButtons()
    {
        const float spacing = 68f;
        if (questionButtons.Count == 0 || questionButtons[0]?.button == null) return;
        var first = questionButtons[0].button.transform as RectTransform;
        if (first == null) return;
        for (int i = 1; i < questionButtons.Count; i++)
            if (questionButtons[i]?.button != null && questionButtons[i].button.transform is RectTransform rect)
                rect.anchoredPosition = first.anchoredPosition + Vector2.down * (spacing * i);
    }

    private void ApplyQuestionSelection()
    {
        if (gameflow == null || gameflow.ActiveQuestions.Count == 0) return;
        for (int i = 0; i < questionButtons.Count; i++)
        {
            var binding = questionButtons[i];
            if (binding?.button == null) continue;
            bool visible = i < gameflow.ActiveQuestions.Count;
            binding.button.gameObject.SetActive(visible);
            if (!visible) { binding.questionId = string.Empty; continue; }
            QuestionData question = gameflow.ActiveQuestions[i];
            binding.questionId = question.id;
            // 복제한 버튼은 반드시 자신의 자식 라벨을 사용한다.
            binding.label = binding.button.GetComponentInChildren<TMP_Text>(true);
            if (binding.label != null)
            {
                binding.label.text = question.text;
                binding.label.enableAutoSizing = true;
                binding.label.fontSizeMin = 12f;
                binding.label.enableWordWrapping = false;
                binding.label.margin = new Vector4(36f, 0f, 36f, 0f); // 버튼 양쪽 별 장식과 겹치지 않게 함
            }
        }
    }

    private void BindQuestionButtons()
    {
        foreach (QuestionButtonBinding binding in questionButtons)
        {
            if (binding == null || binding.button == null)
                continue;

            if (binding.button.targetGraphic != null)
                binding.button.targetGraphic.raycastTarget = true;

            if (binding.label == null)
                binding.label = binding.button.GetComponentInChildren<TMP_Text>(true);
            if (binding.label != null)
                binding.label.text = string.Empty; // 질문 글은 하루가 시작될 때 채움

            binding.clickHandler = () => AskQuestion(binding.questionId);
            binding.button.onClick.AddListener(binding.clickHandler);
        }
    }

    private void AskQuestion(string questionId)
    {
        if (state != InterviewState.WaitingForQuestion || currentGuest == null)
            return;
        if (string.IsNullOrWhiteSpace(questionId) || askedQuestionIds.Contains(questionId))
            return;

        string answer = currentGuest.GetAnswer(questionId);
        if (string.IsNullOrWhiteSpace(answer))
        {
            Debug.LogWarning("[GuestInterview] 답변 데이터가 없습니다: " + currentGuest.id + " / " + questionId, this);
            RefreshQuestionButtons();
            return;
        }

        askedQuestionIds.Add(questionId);
        SetPatience(patience - questionPatienceCost);
        if (patience <= 0f)
        {
            ReportPatienceExpired();
            return;
        }
        StartTyping(answer, InterviewState.WaitingForQuestion);
    }

    private void StartTyping(string text, InterviewState returnState)
    {
        if (string.IsNullOrEmpty(text))
        {
            state = returnState;
            RefreshQuestionButtons();
            return;
        }

        if (dialoguePanel != null) dialoguePanel.SetActive(true);
        stateAfterTyping = returnState;
        state = InterviewState.TypingAnswer;
        RefreshQuestionButtons();

        if (answerText == null)
        {
            Debug.LogError("[GuestInterview] 대사/답변을 표시할 TMP_Text를 연결해 주세요.", this);
            FinishTyping();
            return;
        }

        typingCoroutine = StartCoroutine(TypeAnswer(text));
    }

    // Uses TMP's character visibility reveal from the supplied GameView code.
    private IEnumerator TypeAnswer(string text)
    {
        answerText.text = text;
        answerText.maxVisibleCharacters = 0;

        float shown = 0f;
        float charactersPerSecond = typewriterSecondsPerCharacter <= 0f
            ? float.MaxValue
            : 1f / typewriterSecondsPerCharacter;

        while (shown < text.Length)
        {
            if (state != InterviewState.TypingAnswer)
                yield break;

            yield return null;
            shown += charactersPerSecond * Time.unscaledDeltaTime;
            answerText.maxVisibleCharacters = Mathf.FloorToInt(shown);
            GameSfx.KeepTyping();
        }

        FinishTyping();
    }

    // Reveals the whole line, then restores the state that was active before typing.
    private void FinishTyping()
    {
        if (typingCoroutine != null)
        {
            StopCoroutine(typingCoroutine);
            typingCoroutine = null;
        }

        if (answerText != null)
            answerText.maxVisibleCharacters = int.MaxValue;

        if (currentGuest != null && state == InterviewState.TypingAnswer)
            state = stateAfterTyping;

        stateAfterTyping = InterviewState.NoGuest;
        RefreshQuestionButtons();
    }

    private void StopTyping()
    {
        if (typingCoroutine != null)
        {
            StopCoroutine(typingCoroutine);
            typingCoroutine = null;
        }
    }

    private void SetTicketVisible(bool visible)
    {
        if (ticketObject != null)
            ticketObject.SetActive(visible);
    }

    // Keeps the gauge fill and percentage label in sync.
    private void SetPatience(float value)
    {
        patience = Mathf.Clamp(value, 0f, 100f);

        if (patienceFill != null)
            patienceFill.rectTransform.anchorMax = new Vector2(patience / 100f, 1f); // 끝의 손잡이도 같이 움직임
        if (patiencePercentText != null)
            patiencePercentText.text = Mathf.RoundToInt(patience) + "%";

        if (patienceWarningText != null)
        {
            bool showWarning = currentGuest != null && patience <= patienceWarningThreshold;
            patienceWarningText.text = !showWarning
                ? string.Empty
                : patience <= 0f ? "인내심이 다했습니다." : "인내심이 얼마 남지 않았습니다.";
            patienceWarningText.gameObject.SetActive(currentGuest != null);
        }
    }

    private void RefreshQuestionButtons()
    {
        foreach (QuestionButtonBinding binding in questionButtons)
        {
            if (binding == null || binding.button == null)
                continue;

            bool hasAnswer = currentGuest != null
                && !string.IsNullOrWhiteSpace(binding.questionId)
                && !string.IsNullOrWhiteSpace(currentGuest.GetAnswer(binding.questionId));
            bool notAsked = !askedQuestionIds.Contains(binding.questionId);
            binding.button.interactable = state == InterviewState.WaitingForQuestion
                && patience > 0f
                && hasAnswer
                && notAsked;
        }
    }
}