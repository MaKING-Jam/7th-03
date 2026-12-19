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

    [Header("Patience UI")]
    [SerializeField] private Image patienceFill;
    [SerializeField] private TMP_Text patiencePercentText;
    [SerializeField] private TMP_Text patienceStatusText;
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
    private float patience;
    private Coroutine typingCoroutine;

    public GuestData CurrentGuest => currentGuest;
    public bool CanSubmitDecision => state == InterviewState.WaitingForQuestion;
    public float Patience => patience;

    private void Awake()
    {
        BindQuestionButtons();
        UpdatePatienceUI();
        RefreshQuestionButtons();
    }

    private void Update()
    {
        if (state != InterviewState.WaitingForQuestion || patience <= 0f)
            return;

        patience = Mathf.Max(0f, patience - patienceDecayPerSecond * Time.deltaTime);
        UpdatePatienceUI();
        RefreshQuestionButtons();
    }

    private void OnDestroy()
    {
        foreach (QuestionButtonBinding binding in questionButtons)
        {
            if (binding.button != null && binding.clickHandler != null)
                binding.button.onClick.RemoveListener(binding.clickHandler);
        }
    }

    public void BeginGuest(GuestData guest)
    {
        StopTyping();
        currentGuest = guest;
        askedQuestionIds.Clear();
        patience = guest == null ? 0f : 100f;
        state = guest == null ? InterviewState.NoGuest : InterviewState.WaitingForTicket;

        if (answerText != null)
            answerText.text = string.Empty;

        UpdatePatienceUI();
        RefreshQuestionButtons();
    }

    // Call after the player clicks and receives the ticket.
    public void NotifyTicketReceived()
    {
        if (currentGuest == null || state != InterviewState.WaitingForTicket)
            return;

        state = InterviewState.WaitingForQuestion;
        UpdatePatienceUI();
        RefreshQuestionButtons();
    }

    public void NotifyDecisionStarted()
    {
        if (currentGuest == null)
            return;

        state = InterviewState.Decision;
        UpdatePatienceUI();
        RefreshQuestionButtons();
    }

    private void BindQuestionButtons()
    {
        foreach (QuestionButtonBinding binding in questionButtons)
        {
            if (binding == null || binding.button == null)
                continue;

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
        patience = Mathf.Max(0f, patience - questionPatienceCost);
        state = InterviewState.TypingAnswer;
        UpdatePatienceUI();
        RefreshQuestionButtons();

        if (answerText == null)
        {
            Debug.LogError("[GuestInterview] 답변을 표시할 TMP_Text를 연결해 주세요.", this);
            FinishTyping();
            return;
        }

        typingCoroutine = StartCoroutine(TypeAnswer(answer));
    }

    private IEnumerator TypeAnswer(string answer)
    {
        answerText.text = string.Empty;
        for (int visibleCharacters = 1; visibleCharacters <= answer.Length; visibleCharacters++)
        {
            if (state != InterviewState.TypingAnswer)
                yield break;

            answerText.text = answer.Substring(0, visibleCharacters);
            if (typewriterSecondsPerCharacter > 0f)
                yield return new WaitForSecondsRealtime(typewriterSecondsPerCharacter);
            else
                yield return null;
        }

        FinishTyping();
    }

    private void FinishTyping()
    {
        typingCoroutine = null;
        if (currentGuest != null && state == InterviewState.TypingAnswer)
            state = InterviewState.WaitingForQuestion;

        UpdatePatienceUI();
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

    private void UpdatePatienceUI()
    {
        float normalizedPatience = Mathf.Clamp01(patience / 100f);
        if (patienceFill != null)
            patienceFill.fillAmount = normalizedPatience;
        if (patiencePercentText != null)
            patiencePercentText.text = Mathf.CeilToInt(patience) + "%";
        if (patienceStatusText != null)
            patienceStatusText.text = state == InterviewState.WaitingForQuestion && patience > 0f ? "감소 중" : "정지";

        if (patienceWarningText != null)
        {
            bool showWarning = currentGuest != null && patience <= patienceWarningThreshold;
            patienceWarningText.text = !showWarning ? string.Empty : patience <= 0f ? "인내심이 다했습니다." : "인내심이 얼마 남지 않았습니다.";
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