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
    [SerializeField] private TMP_Text guestNameText;
    [SerializeField] private GameObject dialoguePanel;
    [SerializeField] private GameObject patiencePanel;

    [Header("Ticket")]
    [SerializeField] private GameObject ticketObject;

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

    public GuestData CurrentGuest => currentGuest;
    public bool CanSubmitDecision => state == InterviewState.WaitingForQuestion && patience > 0f;
    public float Patience => patience;

    private void Awake()
    {
        if (gameflow == null) gameflow = FindFirstObjectByType<GameFlow>();
        FindGuestUI();
        if (ticketObject != null)
        {
            ticketButton = ticketObject.GetComponent<Button>();
            if (ticketButton == null) ticketButton = ticketObject.GetComponentInChildren<Button>(true);
            if (ticketButton != null)
            {
                if (ticketButton.targetGraphic != null) ticketButton.targetGraphic.raycastTarget = true;
                ticketButton.onClick.AddListener(NotifyTicketReceived);
            }
        }
        if (dialoguePanel != null) dialoguePanel.SetActive(false);
        if (patiencePanel != null) patiencePanel.SetActive(false);
        if (guestNameText != null) guestNameText.text = string.Empty;
        BindQuestionButtons();
        SetTicketVisible(false);
        SetPatience(patience);
        RefreshQuestionButtons();
    }

    [SerializeField] private GameFlow gameflow;
    private Button ticketButton;

    private void FindGuestUI()
    {
        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null) return;
        foreach (Transform item in canvas.GetComponentsInChildren<Transform>(true))
        {
            if (dialoguePanel == null && item.name == "DialoguePanel") dialoguePanel = item.gameObject;
            if (patiencePanel == null && item.name == "PatiencePanel") patiencePanel = item.gameObject;
            if (guestNameText == null && item.name == "NameText") guestNameText = item.GetComponent<TMP_Text>();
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
        RefreshQuestionButtons();
    }

    private void OnDestroy()
    {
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
        currentGuest = guest;
        askedQuestionIds.Clear();
        ticketReceived = false;
        state = guest == null ? InterviewState.NoGuest : InterviewState.WaitingForTicket;
        stateAfterTyping = InterviewState.NoGuest;
        SetPatience(guest == null ? 0f : 100f);
        if (guestNameText != null) guestNameText.text = guest != null ? guest.guestName : string.Empty;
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
        SetTicketVisible(false);

        if (waitingForTicket)
            state = InterviewState.WaitingForQuestion;
        else
            stateAfterTyping = InterviewState.WaitingForQuestion;

        RefreshQuestionButtons();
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

    private void BindQuestionButtons()
    {
        foreach (QuestionButtonBinding binding in questionButtons)
        {
            if (binding == null || binding.button == null)
                continue;

            if (binding.button.targetGraphic != null)
                binding.button.targetGraphic.raycastTarget = true;
            string questionId = binding.questionId;
            if (binding.label == null)
                binding.label = binding.button.GetComponentInChildren<TMP_Text>(true);
            if (binding.label != null)
                binding.label.text = questionId;

            binding.clickHandler = () => AskQuestion(questionId);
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
            patienceFill.fillAmount = patience / 100f;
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