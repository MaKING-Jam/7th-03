using System;
using System.Collections.Generic;
using UnityEngine;

// 하루 공연 실패 이유. None이면 성공
public enum FailReason { None, MonsterAdmitted, NoAudience, NoPerformer }

// 하루 정산 결과. 결과 화면은 이 값만 보여 주면 됨
[Serializable]
public class DaySettlement
{
    public int day;

    public int audienceCount;  // 입장시킨 인간
    public int performerCount; // 포획한 괴물
    public int audienceScore;
    public int performerScore;
    public int newsBonus;
    public int penalty;        // 0 또는 음수
    public int total;          // 총 박수. 0보다 작아지지 않음
    public string grade;

    public FailReason failReason;
    public bool IsFailed => failReason != FailReason.None; // true면 배드엔딩
}

// 하루가 끝나면 박수 점수와 등급을 계산함. GameFlow와 같은 오브젝트에 붙임
[RequireComponent(typeof(GameFlow))]
public class Settlement : MonoBehaviour
{
    public DaySettlement Last { get; private set; } // 가장 최근 하루의 정산
    public int TotalApplause { get; private set; }  // 1일차부터 쌓인 박수

    public event Action<DaySettlement> Settled; // 정산이 끝나면 결과 전달

    private GameFlow gameFlow;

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
    }

    private void Settle(int day, List<GuestResult> results)
    {
        // 신문 없이 시작한 날(테스트)은 보너스 없이 기본 점수로 계산
        Newspaper newspaper = GetComponent<Newspaper>();
        bool hasNews = newspaper != null && newspaper.Data != null && newspaper.Day == day;
        IReadOnlyList<NewsData> news = hasNews ? newspaper.TodayNews : new List<NewsData>();
        BalanceData balance = hasNews ? newspaper.Data.balance : new BalanceData();

        Last = Calculate(day, results, news, balance);
        TotalApplause += Last.total;
        Settled?.Invoke(Last);
    }

    public static DaySettlement Calculate(int day, List<GuestResult> results, IReadOnlyList<NewsData> todayNews, BalanceData balance)
    {
        var settlement = new DaySettlement { day = day };
        bool monsterAdmitted = false;

        foreach (GuestResult result in results)
        {
            bool isMonster = result.guest.type == GuestData.GuestType.Monster;
            switch (result.decision)
            {
                case GuestData.Decision.Admit:
                    if (isMonster) monsterAdmitted = true;
                    else settlement.audienceCount++;
                    break;

                case GuestData.Decision.Capture:
                    if (!isMonster)
                    {
                        settlement.penalty += balance.humanCaptureScore;
                        break;
                    }
                    settlement.performerCount++;
                    if (IsInNews(result.guest.monsterId, todayNews)) settlement.newsBonus += balance.newsBonusScore;
                    break;

                case GuestData.Decision.Reject:
                    settlement.penalty += isMonster ? balance.monsterRejectScore : balance.humanRejectScore;
                    break;

                case GuestData.Decision.Left:
                    settlement.penalty += balance.leftScore;
                    break;
            }
        }

        settlement.audienceScore = settlement.audienceCount * balance.humanAdmitScore;
        settlement.performerScore = settlement.performerCount * balance.monsterCaptureScore;
        settlement.total = Mathf.Max(0, settlement.audienceScore + settlement.performerScore + settlement.newsBonus + settlement.penalty);
        settlement.grade = GetGrade(settlement.total, balance.grades);

        if (monsterAdmitted) settlement.failReason = FailReason.MonsterAdmitted;
        else if (settlement.audienceCount == 0) settlement.failReason = FailReason.NoAudience;
        else if (settlement.performerCount == 0) settlement.failReason = FailReason.NoPerformer;

        return settlement;
    }

    // 같은 괴물이 기사 여러 개에 나와도 보너스는 한 번
    private static bool IsInNews(string monsterId, IReadOnlyList<NewsData> todayNews)
    {
        if (string.IsNullOrEmpty(monsterId)) return false;
        foreach (NewsData news in todayNews)
            if (news.bonusMonsterId == monsterId) return true;
        return false;
    }

    // 점수가 기준 이상인 등급 중 가장 높은 것
    private static string GetGrade(int total, List<GradeData> grades)
    {
        GradeData best = null;
        foreach (GradeData grade in grades)
            if (total >= grade.minScore && (best == null || grade.minScore > best.minScore)) best = grade;
        return best != null ? best.grade : "F";
    }

    // 확인용: 실제 진행에는 영향 없이 계산만 해 봄
    [ContextMenu("테스트: 박수 정산")]
    private void TestSettlement()
    {
        GuestData human = ScriptableObject.CreateInstance<GuestData>();
        human.type = GuestData.GuestType.Human;
        GuestData monster = ScriptableObject.CreateInstance<GuestData>();
        monster.type = GuestData.GuestType.Monster;
        monster.monsterId = "test";
        var news = new List<NewsData> { new NewsData { bonusMonsterId = "test" } };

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

        LogSettlement("성공 예시", Calculate(1, success, news, new BalanceData()));
        LogSettlement("실패 예시", Calculate(1, fail, news, new BalanceData()));

        Destroy(human);
        Destroy(monster);
    }

    private static void LogSettlement(string title, DaySettlement s)
    {
        Debug.Log($"{title}: 관객 {s.audienceCount}명 {s.audienceScore}, 공연진 {s.performerCount}명 {s.performerScore}, 보너스 {s.newsBonus}, 감점 {s.penalty}, 총 {s.total}, 등급 {s.grade}, 배드엔딩 {s.IsFailed} ({s.failReason})");
    }
}
