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
    [SerializeField] private TMP_Text dayLabel; // 왼쪽 위 DAY 1. 아침에만 보임

    [Header("신문")]
    [SerializeField] private RectTransform paper;
    [SerializeField] private TMP_Text dayText;
    [SerializeField] private TMP_Text headlineText;
    [SerializeField] private TMP_Text articleText;
    [SerializeField] private TMP_Text guideText;
    [SerializeField] private TMP_Text sideTitleText;
    [SerializeField] private TMP_Text sideText;

    [Header("버튼")]
    [SerializeField] private Button paperButton;  // 아침에 신문을 누르면 심사 시작
    [SerializeField] private Button xButton;      // 영업 중 신문 닫기
    [SerializeField] private Button reopenButton; // 영업 중 오늘 신문 다시 보기

    // 포획 셔터(GuestShutter)가 내려갔다 올라오는 시간. 씬이나 프리팹에 옛날 값이 남지 않게 코드에 고정함
    private const float ShutterSeconds = 4.2f;

    public Transform ReopenButton => reopenButton.transform; // 튜토리얼에서 눌러야 할 때 움직이게 함

    // 튜토리얼에서는 오른쪽에 마스터 대사가 있어서 왼쪽에 작게 놓음
    private static readonly Vector2 CenterPosition = new Vector2(960f, -540f);
    private static readonly Vector2 TutorialPosition = new Vector2(626f, -571f);
    private const float CenterScale = 1.06f;

    private Newspaper newspaper;
    private GameFlow gameFlow;

    private void Awake()
    {
        panel.SetActive(false);
        reopenButton.gameObject.SetActive(false);

        newspaper = FindObjectOfType<Newspaper>();
        if (newspaper == null)
        {
            Debug.LogError("씬에 Newspaper가 없음. GameFlow 오브젝트에 추가해야 함");
            return;
        }
        gameFlow = newspaper.GetComponent<GameFlow>();

        paperButton.onClick.AddListener(newspaper.Close);
        xButton.onClick.AddListener(newspaper.Close);
        reopenButton.onClick.AddListener(newspaper.Open);
        newspaper.Opened += Show;
        newspaper.Closed += Hide;
        newspaper.AvailableChanged += ShowReopenButton;
        gameFlow.DayEnded += HideAll;
        gameFlow.ResultReported += HideBehindShutter;
    }

    // 아침 신문은 눌러야 넘어가므로 티켓처럼 살짝 움직여서 알려 줌
    private void Update()
    {
        if (panel.activeSelf && newspaper.IsMorning) paper.localScale = Vector3.one * (CenterScale * (1f + 0.01f * (1f + Mathf.Sin(Time.time * 5f))));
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
        yield return new WaitForSecondsRealtime(ShutterSeconds);
        if (gameFlow.IsDayRunning && !panel.activeSelf) reopenButton.gameObject.SetActive(newspaper.ShowsReopenButton);
    }

    private void Show(IReadOnlyList<NewsData> articles)
    {
        ShowArticles(articles);

        bool isMorning = newspaper.IsMorning;
        dayLabel.gameObject.SetActive(isMorning);
        dayLabel.text = $"DAY {newspaper.Day}";
        paperButton.interactable = isMorning;
        xButton.gameObject.SetActive(!isMorning);
        paper.anchoredPosition = newspaper.IsTutorial ? TutorialPosition : CenterPosition;
        paper.localScale = Vector3.one * (newspaper.IsTutorial ? 1f : CenterScale);

        // 아침에는 뒤를 완전히 가리고, 영업 중에는 심사 화면이 비치게 함
        Color color = background.color;
        color.a = isMorning ? 1f : 0.8f;
        background.color = color;

        panel.SetActive(true);
        reopenButton.gameObject.SetActive(false);
    }

    // 첫 번째 기사는 왼쪽에 크게, 나머지는 오른쪽 아래 상자에 표시
    private void ShowArticles(IReadOnlyList<NewsData> articles)
    {
        dayText.text = $"제{newspaper.Day}일";
        headlineText.text = articles[0].title;
        articleText.text = articles[0].articleText;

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
