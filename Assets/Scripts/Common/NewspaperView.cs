using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 신문 화면. 아침에는 신문을 누르면 심사가 시작되고, 영업 중에는 X로 닫음
public class NewspaperView : MonoBehaviour
{
    [SerializeField] private GameObject panel;
    [SerializeField] private Image background;
    [SerializeField] private Sprite morningBackground; // 신문 뒤로 보이는 어두운 매표소

    [Header("신문")]
    [SerializeField] private RectTransform paper;
    [SerializeField] private TMP_Text dayText;
    [SerializeField] private TMP_Text headlineText;
    [SerializeField] private TMP_Text articleText;
    [SerializeField] private Image photo; // Resources/NewsPhoto의 괴물 ID와 같은 이름의 그림. 없으면 빈 칸
    [SerializeField] private TMP_Text guideText;
    [SerializeField] private TMP_Text sideTitleText;
    [SerializeField] private TMP_Text sideText;

    [Header("버튼")]
    [SerializeField] private Button paperButton;  // 아침에 신문을 누르면 심사 시작
    [SerializeField] private Button xButton;      // 영업 중 신문 닫기
    [SerializeField] private Button reopenButton; // 영업 중 오늘 신문 다시 보기

    public const float PaperScale = 0.84f; // 신문 크기. 1이면 화면을 꽉 채움. 실패 뉴스 화면을 만들 때도 씀

    private const int FirstDate = 13; // 1일차가 10월 13일. 하루 지날 때마다 1씩 늘어남

    private Newspaper newspaper;
    private GameFlow gameFlow;
    private GuestQueueController guestQueue;
    private string masterNote; // 튜토리얼에서 광고 대신 보여 줄 마스터의 말. 없으면 null
    private float hoverTime; // 신문에 마우스를 올리고 있던 시간
    private AudioSource audioSource;

    private void Awake()
    {
        panel.SetActive(false);
        reopenButton.gameObject.SetActive(false);
        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;

        newspaper = FindObjectOfType<Newspaper>();
        if (newspaper == null)
        {
            Debug.LogError("씬에 Newspaper가 없음. GameFlow 오브젝트에 추가해야 함");
            return;
        }
        gameFlow = newspaper.GetComponent<GameFlow>();
        guestQueue = FindObjectOfType<GuestQueueController>();

        paperButton.onClick.AddListener(newspaper.Close);
        xButton.onClick.AddListener(newspaper.Close);
        reopenButton.onClick.AddListener(newspaper.Open);
        newspaper.Opened += Show;
        newspaper.Closed += Hide;
        newspaper.AvailableChanged += ShowReopenButton;
        gameFlow.DayEnded += HideAll;
        gameFlow.ResultReported += HideBehindShutter;
    }

    // 아침 신문은 평소에 가만히 있다가, 마우스를 올리면 살짝 움직여서 누를 수 있다고 알려 줌
    private void Update()
    {
        if (!panel.activeSelf) return;
        bool isHovered = newspaper.IsMorning && !GameManager.IsTransitioning
            && RectTransformUtility.RectangleContainsScreenPoint(paper, Input.mousePosition, null);
        hoverTime = isHovered ? hoverTime + Time.unscaledDeltaTime : 0f;

        float target = PaperScale * (1f + 0.01f * (1f - Mathf.Cos(hoverTime * 5f)));
        paper.localScale = Vector3.one * Mathf.MoveTowards(paper.localScale.x, target, 0.1f * Time.unscaledDeltaTime);
    }

    private void ShowReopenButton(bool available)
    {
        reopenButton.gameObject.SetActive(available);
    }

    private void OnDestroy()
    {
        if (newspaper != null)
        {
            newspaper.Opened -= Show;
            newspaper.Closed -= Hide;
            newspaper.AvailableChanged -= ShowReopenButton;
        }
        if (gameFlow == null) return;
        gameFlow.DayEnded -= HideAll;
        gameFlow.ResultReported -= HideBehindShutter;
    }

    // 접힌 신문은 심사 화면보다 앞에 있어서, 포획 셔터가 움직이는 동안 잠깐 숨김
    private void HideBehindShutter(GuestResult result)
    {
        if (result.decision != GuestData.Decision.Capture || !gameFlow.IsDayRunning) return;
        StopAllCoroutines();
        StartCoroutine(HideReopenButton());
    }

    private IEnumerator HideReopenButton()
    {
        reopenButton.gameObject.SetActive(false);
        yield return null;
        while (guestQueue != null && guestQueue.IsShutterMoving) yield return null;
        if (gameFlow.IsDayRunning && !panel.activeSelf) reopenButton.gameObject.SetActive(newspaper.ShowsReopenButton);
    }

    private void Show(IReadOnlyList<NewsData> articles)
    {
        ShowArticles(articles);

        bool isMorning = newspaper.IsMorning;
        paperButton.interactable = isMorning;
        xButton.gameObject.SetActive(!isMorning);
        paper.localScale = Vector3.one * PaperScale;

        // 뒤에서 손님이 오가는 게 비치지 않게 매표소 배경으로 완전히 가림
        background.sprite = morningBackground;
        background.color = Color.white;

        panel.SetActive(true);
        reopenButton.gameObject.SetActive(false);
        if (isMorning || newspaper.IsTutorial) StartCoroutine(PlayRustle());
    }

    // DAY 1이 보이는 동안은 조용하다가, 화면이 밝아지며 신문이 보일 때 소리가 남
    private IEnumerator PlayRustle()
    {
        yield return null;
        while (GameManager.IsBlack) yield return null;
        GameAudio.PlayNewspaper(audioSource);
    }

    // 신문에 찍히는 날짜. 실패 뉴스에서도 씀
    public static string GetDateText(int day)
    {
        return $"18XX년 10월 {FirstDate + day - 1}일";
    }

    // 사진 비율이 달라도 칸을 꽉 채우고, 넘치는 부분은 잘림. 실패 뉴스에서도 씀
    public static void FitPhoto(Image photo, Sprite sprite)
    {
        photo.sprite = sprite;
        photo.enabled = sprite != null;
        if (sprite == null) return;

        Rect frame = ((RectTransform)photo.transform.parent).rect;
        float scale = Mathf.Max(frame.width / sprite.rect.width, frame.height / sprite.rect.height);
        photo.rectTransform.sizeDelta = sprite.rect.size * scale;
    }

    // 첫 번째 기사는 왼쪽에 크게, 나머지는 오른쪽 아래 상자에 표시
    private void ShowArticles(IReadOnlyList<NewsData> articles)
    {
        dayText.text = GetDateText(newspaper.Day);
        headlineText.text = articles[0].title;
        articleText.text = articles[0].articleText;
        string monsterId = articles[0].targetMonsterId;
        FitPhoto(photo, string.IsNullOrEmpty(monsterId) ? null : Resources.Load<Sprite>("NewsPhoto/" + monsterId));

        var guides = new List<string>();
        var sides = new List<string>();
        for (int i = 0; i < articles.Count; i++)
        {
            if (!string.IsNullOrEmpty(articles[i].guide)) guides.Add(articles[i].guide);
            if (i > 0) sides.Add(articles[i].articleText);
        }
        guideText.text = string.Join("\n\n", guides);

        // 기사가 하나뿐이면 서커스 광고
        bool hasSide = sides.Count > 0;
        sideTitleText.text = hasSide ? articles[1].title : "서커스 ADMIT ONE";
        sideText.text = hasSide ? string.Join("\n\n", sides) : "오늘 밤 막이 오릅니다.\n평생 본 적 없는 단원들이 기다립니다.";
        ShowMasterNote();
    }

    // 튜토리얼에서 신문을 읽는 동안 오른쪽 아래 칸에 마스터의 말을 보여 줌
    public void SetMasterNote(string text)
    {
        masterNote = text;
        if (panel.activeSelf) ShowMasterNote();
    }

    private void ShowMasterNote()
    {
        if (string.IsNullOrEmpty(masterNote)) return;
        sideTitleText.text = "마스터의 한마디";
        sideText.text = masterNote;
    }

    private void Hide()
    {
        panel.SetActive(false);
        reopenButton.gameObject.SetActive(newspaper.ShowsReopenButton);
    }

    // 하루가 끝나면 신문과 다시 보기 버튼을 모두 숨김
    private void HideAll(int day, List<GuestResult> results)
    {
        newspaper.Close();
        reopenButton.gameObject.SetActive(false);
    }
}
