using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// Next, End: 클릭하면 넘어감 / WaitClick: Target을 눌러야 넘어감 / WaitClose: Target을 닫아야 넘어감
public enum TutorialAction { Next, WaitClick, WaitClose, End }

[Serializable]
public class TutorialLine
{
    public bool IsGlovePractice => action == TutorialAction.WaitClick &&
        (target == Tutorial.WhiteGlove || target == Tutorial.RainbowGlove);

    public string id;
    public string text;
    public string expression; // Normal, Smile, Monster
    public TutorialAction action;
    public string target;     // WaitClick에서 누를 대상
    public string eventName;  // ShowTicket, ShowQuestion, HighlightPatience, DecreasePatience, ShowDecision, CaptureEffect
}

// 튜토리얼 진행. 대사와 순서는 Resources/CSV/TutorialDialogue.csv에서 읽음
[RequireComponent(typeof(GameSession), typeof(Newspaper))]
public class Tutorial : MonoBehaviour
{
    private const string DayOneScene = "Day1";
    private const string NewspaperTarget = "Newspaper";
    public const string WhiteGlove = "WhiteGlove";
    public const string RainbowGlove = "RainbowGlove";
    private static readonly string[] ClickTargets = { "Ticket", NewspaperTarget, "Question", "Capture", WhiteGlove, RainbowGlove };

    [SerializeField] private string newsMonsterId = "M_HARRY"; // 튜토리얼 신문에 나올 괴물

    public bool IsRunning { get; private set; }
    public TutorialLine Current { get; private set; }

    // 화면 아무 곳이나 클릭해서 넘어갈 수 있는 대사인지
    public bool CanClickNext => IsRunning && !IsWaiting(Current);

    public event Action<TutorialLine> LineShown;
    public event Action Finished;

    private Newspaper newspaper;
    private GameSession session;
    private List<TutorialLine> lines = new List<TutorialLine>();
    private int index;
    private bool hasNews;

    private void Awake()
    {
        newspaper = GetComponent<Newspaper>();
        session = GetComponent<GameSession>();
        newspaper.Opened += OnNewspaperOpened;
        newspaper.Closed += OnNewspaperClosed;
    }

    private void OnDestroy()
    {
        if (newspaper == null) return;
        newspaper.Opened -= OnNewspaperOpened;
        newspaper.Closed -= OnNewspaperClosed;
    }

    // 타이틀의 게임 시작 버튼에 연결. 튜토리얼이 끝나면 1일차가 시작됨
    public void StartTutorial()
    {
        if (IsRunning || session.IsBusy) return;

        lines = GameDataLoader.LoadTutorial();
        if (lines.Count == 0)
        {
            LoadDayOne();
            return;
        }

        IsRunning = true;
        PrepareNewspaper(); // 신문은 처음부터 창구 위에 놓여 있음
        index = -1;
        Advance();
    }

    // 대사 화면을 클릭했을 때
    public void ClickNext()
    {
        if (CanClickNext) Advance();
    }

    // 지금 기다리는 대상의 클릭만 처리한다.
    public void Click(string target)
    {
        if (IsRunning && Current.action == TutorialAction.WaitClick && Current.target == target) Advance();
    }

    public void Skip()
    {
        if (IsRunning) Finish();
    }

    // 처리할 수 없는 대상이면 진행이 막히지 않게 클릭으로 넘어감
    private bool IsWaiting(TutorialLine line)
    {
        if (line.target == NewspaperTarget && !hasNews) return false;
        if (line.action == TutorialAction.WaitClick) return Array.IndexOf(ClickTargets, line.target) >= 0;
        return line.action == TutorialAction.WaitClose && line.target == NewspaperTarget && newspaper.IsOpen;
    }

    private void Advance()
    {
        index++;
        if (index >= lines.Count)
        {
            Finish();
            return;
        }

        Current = lines[index];
        if (Current.action == TutorialAction.WaitClick && !IsWaiting(Current))
            Debug.LogError($"TutorialDialogue {Current.id}번: 기다릴 수 없는 Target: {Current.target}");
        LineShown?.Invoke(Current);
    }

    private void PrepareNewspaper()
    {
        NewsData news = GameDataLoader.Load().news.Find(n => n.targetMonsterId == newsMonsterId);
        hasNews = news != null;
        if (hasNews) newspaper.PrepareTutorialNews(news);
    }

    private void OnNewspaperOpened(IReadOnlyList<NewsData> articles)
    {
        Click(NewspaperTarget);
    }

    private void OnNewspaperClosed()
    {
        if (IsRunning && Current.action == TutorialAction.WaitClose && Current.target == NewspaperTarget) Advance();
    }

    private void Finish()
    {
        IsRunning = false;
        Current = null;
        LoadDayOne();
    }

    private void LoadDayOne()
    {
        Time.timeScale = 1f;
        GameManager.LoadScene(DayOneScene, () =>
        {
            newspaper.ClearTutorialNews();
            Finished?.Invoke();
        });
    }

#if UNITY_EDITOR
    // 확인용: Play 중 컴포넌트 우클릭 메뉴에서 실행
    [ContextMenu("테스트: 튜토리얼 시작")]
    private void TestStart()
    {
        StartTutorial();
    }
#endif
}
