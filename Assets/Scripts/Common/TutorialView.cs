using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 튜토리얼 화면. 단장이 손님 역할을 하며 티켓, 질문, 인내심, 심사를 알려 줌
public class TutorialView : MonoBehaviour
{
    [SerializeField] private GameObject panel;
    [SerializeField] private Button clickArea; // 화면 전체. 클릭으로 넘어가는 대사에서만 켜짐
    [SerializeField] private Button skipButton;

    [Header("대사")]
    [SerializeField] private TMP_Text lineText;
    [SerializeField] private TMP_Text hintText;
    [SerializeField] private GameObject newsNote; // 신문이 열려 있을 때 신문 옆에 보이는 대사
    [SerializeField] private TMP_Text newsNoteText;
    [SerializeField] private float charactersPerSecond = 30f;

    // SpriteCatalog에 MASTER_HUMAN, MASTER_MONSTER가 있으면 그 그림을 씀
    [Header("마스터 그림. 포획 전에는 인간, 포획한 뒤에는 끝까지 괴물")]
    [SerializeField] private Image master;
    [SerializeField] private Sprite humanSprite;
    [SerializeField] private Sprite monsterSprite;

    [Header("심사")]
    [SerializeField] private Button ticketButton;
    [SerializeField] private RectTransform ticketOnDesk; // 받은 뒤 창구 위에 눕혀 놓은 티켓
    [SerializeField] private GameObject questionPanel;
    [SerializeField] private Button questionButton;
    [SerializeField] private CanvasGroup questionGroup;
    [SerializeField] private GameObject patiencePanel;
    [SerializeField] private RectTransform patienceFill;
    [SerializeField] private TMP_Text patienceText;
    [SerializeField] private GameObject decisionPanel;
    [SerializeField] private Button captureButton;
    [SerializeField] private Image flash; // 포획할 때 화면이 번쩍임

    // 마스터가 무대 안쪽에서 창구로 걸어 나오는 움직임
    private const float WalkSeconds = 2.5f;
    private const float StepsPerSecond = 2f;
    private const float BobHeight = 8f;
    private const float FarScale = 0.5f;      // 멀리 있을 때의 크기
    private const float FarBrightness = 0.25f;
    private static readonly Vector2 FarOffset = new Vector2(85f, 170f); // 도착할 자리에서 무대 안쪽까지

    private Tutorial tutorial;
    private Newspaper newspaper;
    private NewspaperView newspaperView;
    private AudioSource footsteps;
    private GameObject dialoguePanel;
    private Coroutine typing;
    private Transform focus; // 지금 봐야 하는 것. 살짝 커졌다 작아짐
    private Vector2 masterPosition;
    private Vector2 ticketPosition;

    private void Awake()
    {
        panel.SetActive(false);
        newsNote.SetActive(false);
        masterPosition = master.rectTransform.anchoredPosition;
        ticketPosition = ((RectTransform)ticketButton.transform).anchoredPosition;

        dialoguePanel = lineText.transform.parent.gameObject;
        footsteps = gameObject.AddComponent<AudioSource>();
        footsteps.playOnAwake = false;

        tutorial = FindObjectOfType<Tutorial>();
        if (tutorial == null)
        {
            Debug.LogError("씬에 Tutorial이 없음. GameFlow 오브젝트에 추가해야 함");
            return;
        }
        newspaper = tutorial.GetComponent<Newspaper>();
        newspaperView = FindObjectOfType<NewspaperView>();

        SpriteCatalog catalog = Resources.Load<SpriteCatalog>("GuestData/SpriteCatalog");
        if (catalog != null && catalog.TryGet("MASTER_HUMAN", out Sprite human)) humanSprite = human;
        if (catalog != null && catalog.TryGet("MASTER_MONSTER", out Sprite monster)) monsterSprite = monster;

        clickArea.onClick.AddListener(OnClick);
        skipButton.onClick.AddListener(tutorial.Skip);
        ticketButton.onClick.AddListener(ClickTicket);
        questionButton.onClick.AddListener(ClickQuestion);
        captureButton.onClick.AddListener(ClickCapture);
        tutorial.LineShown += Show;
        tutorial.Finished += Hide;
    }

    private void OnDestroy()
    {
        if (tutorial == null) return;
        tutorial.LineShown -= Show;
        tutorial.Finished -= Hide;
    }

    private void Update()
    {
        if (focus != null) focus.localScale = Vector3.one * (1f + 0.02f * (1f + Mathf.Sin(Time.time * 5f)));
    }

    private void Show(TutorialLine line)
    {
        if (panel.activeSelf)
        {
            ShowLine(line);
            return;
        }

        ResetScreen();
        panel.SetActive(true);
        StartCoroutine(EnterThenShow(line));
    }

    // 첫 대사는 마스터가 창구까지 걸어온 뒤에 나옴
    private IEnumerator EnterThenShow(TutorialLine line)
    {
        dialoguePanel.SetActive(false);
        clickArea.gameObject.SetActive(false);

        PlaceMaster(0f, 0f);
        while (GameManager.IsTransitioning) yield return null; // 화면이 다 밝아진 뒤에 출발

        float nextStep = 0f;
        for (float time = 0f; time < WalkSeconds; time += Time.deltaTime)
        {
            if (time >= nextStep)
            {
                GameAudio.PlayStep(footsteps);
                nextStep += 1f / StepsPerSecond;
            }
            PlaceMaster(time / WalkSeconds, BobHeight * Mathf.Abs(Mathf.Sin(time * StepsPerSecond * Mathf.PI)));
            yield return null;
        }
        PlaceMaster(1f, 0f);
        footsteps.Stop();

        if (!tutorial.IsRunning) yield break; // 걸어오는 동안 건너뛰기를 누름
        dialoguePanel.SetActive(true);
        ShowLine(line);
    }

    // progress가 0이면 무대 안쪽, 1이면 창구 앞. 다가올수록 커지고 밝아짐
    private void PlaceMaster(float progress, float bob)
    {
        RectTransform rect = master.rectTransform;
        float scale = Mathf.Lerp(FarScale, 1f, progress);

        // 크기가 바뀌어도 그림 아래쪽 가운데를 기준으로 움직이게 함
        var fromFeet = new Vector2((rect.pivot.x - 0.5f) * rect.rect.width, rect.pivot.y * rect.rect.height);
        Vector2 feet = masterPosition - fromFeet + FarOffset * (1f - progress);
        rect.anchoredPosition = feet + fromFeet * scale + Vector2.up * (bob * scale);
        rect.localScale = new Vector3(scale, scale, 1f);

        float brightness = Mathf.Lerp(FarBrightness, 1f, Mathf.Clamp01(progress * 1.3f));
        master.color = new Color(brightness, brightness, brightness);
    }

    private void ShowLine(TutorialLine line)
    {
        SetFocus(null);
        if (line.eventName == "CaptureEffect") master.sprite = monsterSprite;
        PlayEvent(line.eventName);

        bool isWaiting = !tutorial.CanClickNext;
        clickArea.gameObject.SetActive(!isWaiting);
        ticketButton.interactable = isWaiting && line.target == "Ticket";
        questionButton.interactable = isWaiting && line.target == "Question";
        captureButton.interactable = isWaiting && line.target == "Capture";
        hintText.text = isWaiting ? GetHint(line.target) : "클릭해서 계속";
        if (ticketButton.interactable) SetFocus(ticketButton.transform);
        if (questionButton.interactable) SetFocus(questionButton.transform);
        if (captureButton.interactable) SetFocus(captureButton.transform);
        if (isWaiting && line.action == TutorialAction.WaitClick && line.target == "Newspaper" && newspaperView != null) SetFocus(newspaperView.ReopenButton);

        newsNote.SetActive(isWaiting && line.action == TutorialAction.WaitClose);
        newsNoteText.text = line.text;

        if (typing != null) StopCoroutine(typing);
        typing = StartCoroutine(Type(line.text));
    }

    private void PlayEvent(string eventName)
    {
        switch (eventName)
        {
            case "ShowTicket": ticketButton.gameObject.SetActive(true); break;
            case "ShowQuestion": questionPanel.SetActive(true); break;
            case "HighlightPatience":
                patiencePanel.SetActive(true);
                SetFocus(patiencePanel.transform);
                break;
            case "DecreasePatience":
                patiencePanel.SetActive(true);
                SetFocus(patiencePanel.transform);
                StartCoroutine(DecreasePatience());
                break;
            case "ShowDecision": decisionPanel.SetActive(true); break;
            case "CaptureEffect": StartCoroutine(PlayCapture()); break;
            case "":
            case "None": break;
            default: Debug.LogError($"TutorialDialogue: 모르는 Event: {eventName}"); break;
        }
    }

    private void ClickTicket()
    {
        tutorial.Click("Ticket");
        StartCoroutine(MoveTicket());
    }

    // 창구로 옮기면서 납작해지다가 눕힌 티켓 그림으로 바뀜
    private IEnumerator MoveTicket()
    {
        var ticket = (RectTransform)ticketButton.transform;
        for (float t = 0f; t < 1f; t += Time.deltaTime * 2.5f)
        {
            float smooth = Mathf.SmoothStep(0f, 1f, t);
            ticket.anchoredPosition = Vector2.Lerp(ticketPosition, ticketOnDesk.anchoredPosition, smooth);
            ticket.localScale = new Vector3(Mathf.Lerp(1f, 1.15f, smooth), Mathf.Lerp(1f, 0.6f, smooth), 1f);
            yield return null;
        }
        ticketButton.gameObject.SetActive(false);
        ticketOnDesk.gameObject.SetActive(true);
    }

    private void ClickQuestion()
    {
        questionGroup.alpha = 0.55f; // 이미 한 질문은 흐리게
        tutorial.Click("Question");
    }

    private void ClickCapture()
    {
        tutorial.Click("Capture");
    }

    // 실제 게임과 같이 질문 한 번에 20% 감소
    private IEnumerator DecreasePatience()
    {
        for (float t = 0f; t < 1f; t += Time.deltaTime)
        {
            SetPatience(Mathf.Lerp(100f, 80f, t));
            yield return null;
        }
        SetPatience(80f);
    }

    private IEnumerator PlayCapture()
    {
        newspaper.HideReopenButton(); // 신문이 번쩍이는 화면보다 앞에 있어서 잠깐 숨김
        flash.gameObject.SetActive(true);
        for (float t = 0f; t < 1f; t += Time.deltaTime * 1.5f)
        {
            Color color = flash.color;
            color.a = 1f - t;
            flash.color = color;
            float shake = Mathf.Sin(t * 60f) * 14f * (1f - t);
            master.rectTransform.anchoredPosition = masterPosition + new Vector2(shake, 0f);
            yield return null;
        }
        flash.gameObject.SetActive(false);
        master.rectTransform.anchoredPosition = masterPosition;
        newspaper.RestoreReopenButton();
    }

    private IEnumerator Type(string text)
    {
        lineText.text = text;
        lineText.maxVisibleCharacters = 0;
        float shown = 0f;
        while (shown < text.Length)
        {
            yield return null;
            shown += charactersPerSecond * Time.deltaTime;
            lineText.maxVisibleCharacters = Mathf.FloorToInt(shown);
        }
        FinishTyping();
    }

    // 글자가 나오는 중이면 한 번에 다 보여 주고, 다 나왔으면 다음 대사로
    private void OnClick()
    {
        if (typing != null) FinishTyping();
        else tutorial.ClickNext();
    }

    private void FinishTyping()
    {
        if (typing != null) StopCoroutine(typing);
        typing = null;
        lineText.maxVisibleCharacters = int.MaxValue;
    }

    private void Hide()
    {
        StopAllCoroutines();
        footsteps.Stop();
        typing = null;
        SetFocus(null);
        newsNote.SetActive(false);
        panel.SetActive(false);
    }

    private void ResetScreen()
    {
        ticketButton.gameObject.SetActive(false);
        ((RectTransform)ticketButton.transform).anchoredPosition = ticketPosition;
        ticketButton.transform.localScale = Vector3.one;
        ticketOnDesk.gameObject.SetActive(false);
        questionPanel.SetActive(false);
        patiencePanel.SetActive(false);
        decisionPanel.SetActive(false);
        flash.gameObject.SetActive(false);
        questionGroup.alpha = 1f;
        master.sprite = humanSprite;
        PlaceMaster(1f, 0f);
        SetPatience(100f);
    }

    private void SetPatience(float value)
    {
        patienceFill.anchorMax = new Vector2(value / 100f, 1f);
        patienceText.text = $"{Mathf.RoundToInt(value)}%";
    }

    private void SetFocus(Transform target)
    {
        if (focus != null) focus.localScale = Vector3.one;
        focus = target;
    }

    private static string GetHint(string target)
    {
        switch (target)
        {
            case "Ticket": return "티켓을 클릭하세요";
            case "Newspaper": return "창구 위의 신문을 클릭하세요";
            case "Question": return "질문을 클릭하세요";
            case "Capture": return "포획을 클릭하세요";
            default: return "";
        }
    }
}
