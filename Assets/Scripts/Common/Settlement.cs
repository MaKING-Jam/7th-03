using System;
using System.Collections.Generic;
using UnityEngine;

// 하루 공연 실패 이유. None이면 성공
// LowScore는 하루가 아니라 3일을 마친 뒤 최종 등급이 F일 때
public enum FailReason { None, MonsterAdmitted, NoAudience, NoPerformer, LowScore }

// 하루 정산 결과
[Serializable]
public class DaySettlement
{
    public int day;

    public int audienceCount;  // 입장시킨 인간
    public int performerCount; // 포획한 괴물
    public int audienceScore;
    public int performerScore;
    public int newsBonus;      // 무대에 올린 괴물이 오늘 큰 기사에 나왔을 때만
    public int clapScore;      // 공연 중 장갑을 눌러 얻은 점수
    public int penalty;        // 0 또는 음수
    public int total;          // 총 박수. 0보다 작아지지 않음

    public int wrongCaptureCount; // 잘못 포획한 손님 (인간)
    public int wrongAdmitCount;   // 잘못 입장시킨 괴물. 1명이라도 있으면 배드엔딩
    public int wrongRejectCount;  // 잘못 입장을 거부한 손님 (인간)
    public int leftCount;         // 기다리다 떠난 손님

    public GuestData performer;  // 무대에 올린 괴물. 실패한 날은 null
    public bool matchesNews;     // 무대에 올린 괴물이 오늘 큰 기사에 나왔는지

    public FailReason failReason;
    public bool IsFailed => failReason != FailReason.None; // true면 배드엔딩
}

// 하루가 끝나면 박수 점수를 계산하고, 3일 동안의 기록과 최종 등급을 알려 줌. GameFlow와 같은 오브젝트에 붙임
[RequireComponent(typeof(GameFlow))]
public class Settlement : MonoBehaviour
{
    public DaySettlement Last { get; private set; } // 가장 최근 하루의 정산
    public int TotalApplause { get; private set; }  // 1일차부터 쌓인 박수
    public IReadOnlyList<DaySettlement> History => history; // 1일차부터 쌓인 정산
    public string FinalGrade => GetGrade(TotalApplause, dayBalance != null ? dayBalance.grades : new BalanceData().grades);

    public bool IsChoosingPerformer { get; private set; } // 백스테이지에서 고르는 중

    public event Action<List<GuestData>> PerformerNeeded; // 포획한 괴물 중 무대에 올릴 한 명을 골라야 할 때
    public event Action<DaySettlement> Settled; // 정산이 끝나면 결과 전달. 공연 화면은 여기서 시작

    private GameFlow gameFlow;
    private List<GuestResult> dayResults;
    private IReadOnlyList<NewsData> dayNews;
    private BalanceData dayBalance;
    private readonly List<DaySettlement> history = new List<DaySettlement>();

    private void OnEnable()
    {
        gameFlow = GetComponent<GameFlow>();
        gameFlow.DayEnded += Settle;
    }

    private void OnDisable()
    {
        gameFlow.DayEnded -= Settle;
    }

    // 새 게임을 시작할 때 이전 기록을 지움
    public void ResetTotal()
    {
        Last = null;
        TotalApplause = 0;
        history.Clear();
    }

    private void Settle(int day, List<GuestResult> results)
    {
        // 신문 없이 시작한 날(테스트)은 보너스 없이 기본 점수로 계산
        Newspaper newspaper = GetComponent<Newspaper>();
        bool hasNews = newspaper != null && newspaper.Data != null && newspaper.Day == day;
        dayNews = hasNews ? newspaper.TodayNews : new List<NewsData>();
        dayBalance = hasNews ? newspaper.Data.balance : new BalanceData();

        dayResults = results;

        // 실패한 날은 공연이 없으므로 바로 정산
        Last = Calculate(day, dayResults, null, dayNews, dayBalance);
        List<GuestData> monsters = GetCapturedMonsters(results);
        if (Last.IsFailed)
        {
            Finish();
        }
        else if (PerformerNeeded == null)
        {
            SetPerformer(monsters.Find(m => IsInNews(m.monsterId, dayNews)) ?? monsters[0]); // 백스테이지가 없으면 자동으로 고름
        }
        else
        {
            IsChoosingPerformer = true;
            PerformerNeeded.Invoke(monsters);
        }
    }

    // 무대에 올릴 괴물이 정해지면 보너스를 더해 정산을 끝냄
    public void SetPerformer(GuestData performer)
    {
        IsChoosingPerformer = false;
        Last = Calculate(Last.day, dayResults, performer, dayNews, dayBalance);
        Finish();
    }

    // 공연 중 장갑을 누를 때마다 부름. 정산은 공연 전에 끝나므로 나중에 더함
    public void AddClap(bool isRainbow)
    {
        if (Last == null || Last.IsFailed) return;
        int score = isRainbow ? dayBalance.rainbowClapScore : dayBalance.clapScore;
        Last.clapScore += score;
        Last.total += score;
        TotalApplause += score;
    }

    public BalanceData Balance => dayBalance ?? new BalanceData();

    private void Finish()
    {
        TotalApplause += Last.total;
        history.Add(Last);
        Settled?.Invoke(Last);
    }

    private static List<GuestData> GetCapturedMonsters(List<GuestResult> results)
    {
        var monsters = new List<GuestData>();
        foreach (GuestResult result in results)
            if (result.guest.type == GuestData.GuestType.Monster && result.decision == GuestData.Decision.Capture) monsters.Add(result.guest);
        return monsters;
    }

    public static DaySettlement Calculate(int day, List<GuestResult> results, GuestData performer, IReadOnlyList<NewsData> todayNews, BalanceData balance)
    {
        var settlement = new DaySettlement { day = day };
        bool monsterAdmitted = false;

        foreach (GuestResult result in results)
        {
            bool isMonster = result.guest.type == GuestData.GuestType.Monster;
            switch (result.decision)
            {
                case GuestData.Decision.Admit:
                    if (!isMonster)
                    {
                        settlement.audienceCount++;
                        break;
                    }
                    monsterAdmitted = true;
                    settlement.wrongAdmitCount++;
                    break;

                case GuestData.Decision.Capture:
                    if (!isMonster)
                    {
                        settlement.penalty += balance.humanCaptureScore;
                        settlement.wrongCaptureCount++;
                        break;
                    }
                    settlement.performerCount++;
                    break;

                case GuestData.Decision.Reject:
                    settlement.penalty += isMonster ? balance.monsterRejectScore : balance.humanRejectScore;
                    if (!isMonster) settlement.wrongRejectCount++;
                    break;

                case GuestData.Decision.Left:
                    settlement.penalty += balance.leftScore;
                    settlement.leftCount++;
                    break;
            }
        }

        settlement.performer = performer;
        settlement.matchesNews = performer != null && IsInNews(performer.monsterId, todayNews);
        if (settlement.matchesNews) settlement.newsBonus = balance.newsBonusScore;

        settlement.audienceScore = settlement.audienceCount * balance.humanAdmitScore;
        settlement.performerScore = settlement.performerCount * balance.monsterCaptureScore;
        settlement.total = Mathf.Max(0, settlement.audienceScore + settlement.performerScore + settlement.newsBonus + settlement.penalty);

        if (monsterAdmitted) settlement.failReason = FailReason.MonsterAdmitted;
        else if (settlement.performerCount == 0) settlement.failReason = FailReason.NoPerformer;
        else if (settlement.audienceCount == 0) settlement.failReason = FailReason.NoAudience;

        return settlement;
    }

    // 오늘 신문의 큰 기사에 나온 괴물만 보너스. 그날 나온 괴물이 모두 작은 기사로도 실려서, 작은 기사는 보지 않음
    // 큰 기사의 괴물은 그날 꼭 나오므로 매일 받을 수 있음
    private static bool IsInNews(string monsterId, IReadOnlyList<NewsData> todayNews)
    {
        if (string.IsNullOrEmpty(monsterId) || todayNews.Count == 0) return false;
        NewsData main = todayNews[0]; // 첫 번째가 큰 기사
        return main.targetMonsterId == monsterId || main.bonusMonsterId == monsterId;
    }

    // 점수가 기준 이상인 등급 중 가장 높은 것
    private static string GetGrade(int total, List<GradeData> grades)
    {
        GradeData best = null;
        foreach (GradeData grade in grades)
            if (total >= grade.minScore && (best == null || grade.minScore > best.minScore)) best = grade;
        return best != null ? best.grade : "F";
    }

#if UNITY_EDITOR
    // 확인용: 실제 진행에는 영향 없이 계산만 해 봄
    [ContextMenu("테스트: 박수 정산")]
    private void TestSettlement()
    {
        GuestData human = ScriptableObject.CreateInstance<GuestData>();
        human.type = GuestData.GuestType.Human;
        GuestData monster = ScriptableObject.CreateInstance<GuestData>();
        monster.type = GuestData.GuestType.Monster;
        monster.monsterId = "test";
        var news = new List<NewsData> { new NewsData { category = "Bonus", bonusMonsterId = "test" } };

        var success = new List<GuestResult>
        {
            new GuestResult { guest = human, decision = GuestData.Decision.Admit },
            new GuestResult { guest = human, decision = GuestData.Decision.Admit },
            new GuestResult { guest = human, decision = GuestData.Decision.Admit },
            new GuestResult { guest = human, decision = GuestData.Decision.Reject },
            new GuestResult { guest = monster, decision = GuestData.Decision.Capture }
        };
        var fail = new List<GuestResult>
        {
            new GuestResult { guest = human, decision = GuestData.Decision.Admit },
            new GuestResult { guest = monster, decision = GuestData.Decision.Admit }
        };

        LogSettlement("성공 예시", Calculate(1, success, monster, news, new BalanceData()));
        LogSettlement("실패 예시", Calculate(1, fail, null, news, new BalanceData()));

        Destroy(human);
        Destroy(monster);
    }

    private static void LogSettlement(string title, DaySettlement s)
    {
        Debug.Log($"{title}: 관객 {s.audienceCount}명 {s.audienceScore}, 공연진 {s.performerCount}명 {s.performerScore}, 보너스 {s.newsBonus}, 감점 {s.penalty}, 총 {s.total}, 배드엔딩 {s.IsFailed} ({s.failReason})");
    }
#endif
}
