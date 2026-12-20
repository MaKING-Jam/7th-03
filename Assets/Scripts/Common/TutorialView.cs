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
    private RemainingGuestsSign remainingSign;
    private Coroutine typing;
    private Applause glovePractice;
    private Transform focus; // 지금 봐야 하는 것. 살짝 커졌다 작아짐
    private Vector2 masterPosition;
    private Vector2 ticketPosition;

    private void Awake()
    {
        panel.SetActive(false);
        masterPosition = master.rectTransform.anchoredPosition;
        ticketPosition = ((RectTransform)ticketButton.transform).anchoredPosition;

        dialoguePanel = lineText.transform.parent.gameObject;
        remainingSign = RemainingGuestsSign.Create(questionPanel.transform);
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
        // 연습 대사를 빨리 읽는 클릭은 허용하되, 장갑이 나오면 장갑만 누를 수 있다.
        clickArea.gameObject.SetActive(!isWaiting || line.IsGlovePractice);
        ticketButton.interactable = isWaiting && line.target == "Ticket";
        questionButton.interactable = isWaiting && line.target == "Question";
        captureButton.interactable = isWaiting && line.target == "Capture";
        hintText.text = isWaiting ? "" : "클릭해서 계속"; // 티켓과 신문은 흰 테두리로 알려 줌
        if (questionButton.interactable) SetFocus(questionButton.transform);
        if (captureButton.interactable) SetFocus(captureButton.transform);

        // 신문이 대사창을 가리므로, 신문을 읽는 동안의 대사는 신문 안에 보여 줌
        bool isReading = isWaiting && line.action == TutorialAction.WaitClose;
        if (newspaperView != null) newspaperView.SetMasterNote(isReading ? line.text : null);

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
            case "ShowDecision":
                decisionPanel.SetActive(true);
                ShowRemaining(1); // 손님 역할을 맡은 마스터 한 명
                break;
            case "CaptureEffect":
                ShowRemaining(0);
                StartCoroutine(PlayCapture());
                break;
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

    // 실제 게임과 같이 질문 한 번에 10% 감소 (Balance.csv의 QuestionCost)
    private IEnumerator DecreasePatience()
    {
        for (float t = 0f; t < 1f; t += Time.deltaTime)
        {
            SetPatience(Mathf.Lerp(100f, 90f, t));
            yield return null;
        }
        SetPatience(90f);
    }

    private IEnumerator PlayCapture()
    {
        GameSfx.PlayHandcuffs();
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
            if (!newspaper.IsOpen) GameSfx.KeepTyping(); // 신문을 읽는 동안은 대사창이 가려짐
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
        if (tutorial.IsRunning && tutorial.Current.IsGlovePractice)
        {
            clickArea.gameObject.SetActive(false);
            StartCoroutine(PracticeGlove(tutorial.Current));
        }
    }

    private IEnumerator PracticeGlove(TutorialLine line)
    {
        if (glovePractice == null)
        {
            // 공연 패널은 비활성 상태다. 그림만 참조하고 연습용 버튼을 별도로 만든다.
            Applause stage = FindObjectOfType<Applause>(true);
            if (stage != null) glovePractice = stage.CreatePractice(dialoguePanel.transform);
        }

        if (glovePractice != null)
        {
            bool rainbow = line.target == Tutorial.RainbowGlove;
            hintText.text = rainbow ? "무지개 장갑을 클릭하세요" : "흰 장갑을 클릭하세요";
            yield return glovePractice.Practice(rainbow);
        }
        else
        {
            Debug.LogError("공연 장갑을 찾을 수 없어 박수 연습을 건너뜁니다.");
        }

        if (tutorial.IsRunning && tutorial.Current == line)
            tutorial.Click(line.target);
    }

    private void Hide()
    {
        StopAllCoroutines();
        footsteps.Stop();
        if (glovePractice != null) glovePractice.gameObject.SetActive(false);
        typing = null;
        SetFocus(null);
        if (newspaperView != null) newspaperView.SetMasterNote(null);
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
        ShowRemaining(0);
        master.sprite = humanSprite;
        PlaceMaster(1f, 0f);
        SetPatience(100f);
    }

    private void ShowRemaining(int count)
    {
        if (remainingSign != null) remainingSign.Show(count);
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
}
