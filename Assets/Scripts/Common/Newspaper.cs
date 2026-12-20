using System;
using System.Collections.Generic;
using UnityEngine;

// 오늘의 신문. GameFlow와 같은 오브젝트에 붙임
// 하루 흐름: StartMorning -> 신문 열림 -> 처음 닫으면 질문 해금 -> 손님 심사 시작
[RequireComponent(typeof(GameFlow))]
public class Newspaper : MonoBehaviour
{
    // 열려 있는 동안 질문과 심사는 막고, 인내심은 계속 줄어듦
    public bool IsOpen { get; private set; }

    public int Day { get; private set; }
    public GameData Data { get; private set; }

    // 하루 시작 전 첫 신문이면 true, 영업 중 다시 본 거면 false
    public bool IsMorning => isWaitingFirstRead;

    public bool IsTutorial => isTutorial;

    // 신문을 닫은 뒤 다시 보기 버튼을 남겨 둘지. 백스테이지에서는 그 화면의 버튼을 씀
    public bool ShowsReopenButton
    {
        get
        {
            Backstage backstage = GetComponent<Backstage>();
            if (backstage != null && backstage.IsOpen) return false;
            return isTutorial || isWaitingFirstRead || GetComponent<GameFlow>().IsDayRunning;
        }
    }

    // 오늘 기사만 들어 있음. 다음 날이 되면 바뀌어서 이전 신문은 볼 수 없음
    public IReadOnlyList<NewsData> TodayNews => todayNews;

    public event Action<IReadOnlyList<NewsData>> Opened; // 신문 화면 띄우기
    public event Action Closed;                          // 신문 화면 닫기
    public event Action<bool> AvailableChanged;          // 영업 전후에 신문 보기 버튼을 켜고 끔
    public event Action<List<string>> QuestionsUnlocked; // 새로 열린 질문 id 전달

    private List<NewsData> todayNews = new List<NewsData>();
    private bool isWaitingFirstRead;
    private bool isTutorial;

    // 하루의 시작. 기사를 정하고 신문을 펼침
    public void StartMorning(GameData gameData, int newDay)
    {
        if (isWaitingFirstRead || GetComponent<GameFlow>().IsDayRunning)
        {
            Debug.LogError("신문을 시작할 수 없음: 이미 하루가 진행 중임");
            return;
        }

        DayData dayData = gameData.days.Find(d => d.day == newDay);
        if (dayData == null)
        {
            Debug.LogError($"{newDay}일차 데이터를 찾을 수 없음");
            return;
        }

        GameDataLoader.PrepareDay(gameData, dayData, GetComponent<GameFlow>().CapturedMonsterIds,
            GetComponent<GameFlow>().UnlockedQuestionIds);
        Data = gameData;
        Day = newDay;
        todayNews = PickNews(gameData, dayData, dayData.randomNewsCount);
        isWaitingFirstRead = true;

        if (todayNews.Count > 0) Open();
        else FinishFirstRead(); // 기사가 없는 날은 바로 심사 시작
    }

    // 튜토리얼용. 하루를 시작하지 않고 신문 보기 버튼만 켬
    public void PrepareTutorialNews(NewsData news)
    {
        Day = 1;
        isTutorial = true;
        todayNews = new List<NewsData> { news };
        AvailableChanged?.Invoke(true);
    }

    public void ClearTutorialNews()
    {
        isTutorial = false;
        Close();
        todayNews = new List<NewsData>();
        AvailableChanged?.Invoke(false);
    }

    public void HideReopenButton()
    {
        AvailableChanged?.Invoke(false);
    }

    // HideReopenButton으로 잠깐 숨긴 신문을 다시 놓음
    public void RestoreReopenButton()
    {
        AvailableChanged?.Invoke(ShowsReopenButton);
    }

    // 오늘 신문 열기. 영업 중 다시 볼 때도 사용
    public void Open()
    {
        if (IsOpen || todayNews.Count == 0) return;
        IsOpen = true;
        Opened?.Invoke(todayNews);
    }

    public void Close()
    {
        if (!IsOpen) return;
        IsOpen = false;
        Closed?.Invoke();
        if (isWaitingFirstRead) FinishFirstRead();
    }

    private void FinishFirstRead()
    {
        isWaitingFirstRead = false;
        GameFlow gameFlow = GetComponent<GameFlow>();

        DayData dayData = Data.days.Find(d => d.day == Day);
        var newIds = new List<string>();
        NewsData featured = dayData == null ? null : todayNews.Find(n => n.id == dayData.featuredNewsId);
        if (featured != null && !string.IsNullOrEmpty(featured.unlockQuestionId)
            && gameFlow.UnlockedQuestionIds.Add(featured.unlockQuestionId))
            newIds.Add(featured.unlockQuestionId);

        gameFlow.ConfigureQuestions(Data);
        if (newIds.Count > 0) QuestionsUnlocked?.Invoke(newIds);
        gameFlow.StartDay(Day, Data.GetGuests(Day));
    }

    // 필수 기사는 모두 넣고, 랜덤 후보에서 count개를 겹치지 않게 뽑음
    public static List<NewsData> PickNews(GameData gameData, DayData dayData, int count)
    {
        var result = new List<NewsData>();
        foreach (string id in dayData.requiredNewsIds) AddNews(gameData, id, result);

        var pool = new List<string>(dayData.newsPool);
        int target = result.Count + count;
        while (pool.Count > 0 && result.Count < target)
        {
            int index = UnityEngine.Random.Range(0, pool.Count);
            AddNews(gameData, pool[index], result);
            pool.RemoveAt(index);
        }
        return result;
    }

    private static void AddNews(GameData gameData, string id, List<NewsData> result)
    {
        NewsData news = gameData.news.Find(n => n.id == id);
        if (news == null) Debug.LogError($"신문 기사 id를 찾을 수 없음: {id}");
        else if (!result.Contains(news)) result.Add(news);
    }

#if UNITY_EDITOR
    // 확인용: 실제 CSV 데이터로 1일차 신문을 펼친 채 둠. 화면에서 직접 닫아 보기
    [ContextMenu("테스트: 1일차 신문 펼치기")]
    private void TestOpen()
    {
        StartMorning(GameDataLoader.Load(), 1);
    }

    // 확인용: Play 중 컴포넌트 우클릭 메뉴에서 실행. 실제 CSV로 1, 2일차를 진행
    [ContextMenu("테스트: 신문 흐름")]
    private void TestNewspaper()
    {
        GameFlow gameFlow = GetComponent<GameFlow>();
        if (isWaitingFirstRead || gameFlow.IsDayRunning)
        {
            Debug.LogWarning("하루가 진행 중이라 테스트할 수 없음");
            return;
        }

        GameData sample = GameDataLoader.Load();
        for (int testDay = 1; testDay <= 2; testDay++)
        {
            StartMorning(sample, testDay);
            string articles = string.Join(" / ", todayNews.ConvertAll(n => n.articleText));
            Close();
            Debug.Log($"{testDay}일차 신문: {articles}\n열린 질문: {string.Join(", ", gameFlow.UnlockedQuestionIds)}, 심사 시작: {gameFlow.IsDayRunning}");

            foreach (GuestData guest in sample.GetGuests(testDay))
                gameFlow.ReportResult(guest, GuestData.Decision.Reject);
        }
        gameFlow.UnlockedQuestionIds.Clear();
        todayNews = new List<NewsData>();
    }
#endif
}
