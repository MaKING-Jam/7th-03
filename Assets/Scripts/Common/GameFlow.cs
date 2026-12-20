using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class GuestResult
{
    public GuestData guest;
    public GuestData.Decision decision;
    public bool isCorrect;
}

public class GameFlow : MonoBehaviour
{
    public const int LastDay = 3;

    public int CurrentDay { get; private set; }
    public HashSet<string> CapturedMonsterIds { get; } = new HashSet<string>();
    public List<QuestionData> ActiveQuestions { get; private set; } = new List<QuestionData>();

    public void ConfigureQuestions(GameData data)
    {
        ActiveQuestions = new List<QuestionData>();
        string[] basicIds = { "Q001", "Q002", "Q003", "Q004" };
        foreach (string id in basicIds)
        {
            QuestionData question = data.questions.Find(q => q.id == id);
            if (question == null)
            {
                Debug.LogError("기본 질문을 찾을 수 없습니다: " + id);
                return;
            }
            ActiveQuestions.Add(question);
        }

        // 이전 날짜에 해금한 질문도 유지한다.
        var unlocked = new List<string>(UnlockedQuestionIds);
        unlocked.Sort(StringComparer.Ordinal);
        foreach (string id in unlocked)
        {
            QuestionData question = data.questions.Find(q => q.id == id);
            if (question != null && !ActiveQuestions.Exists(q => q.id == id))
                ActiveQuestions.Add(question);
            else if (question == null)
                Debug.LogWarning("신문 질문을 찾을 수 없습니다: " + id);
        }
    }
    public bool IsDayRunning { get; private set; }

    // 신문으로 열린 질문 id. 다음 날에도 유지됨
    public HashSet<string> UnlockedQuestionIds { get; } = new HashSet<string>();

    public event Action<int, List<GuestData>> DayStarted;   // 섞인 순서의 손님 목록 전달
    public event Action<GuestResult> ResultReported;
    public event Action<int, List<GuestResult>> DayEnded;   // 손님별 심사 결과 전달

    private readonly List<GuestResult> results = new List<GuestResult>();
    private int guestCount;
    private string lastFace; // 전날 마지막 손님의 그림

    // 하루 시작. 손님 구성은 그대로 두고 순서만 섞음
    public void StartDay(int day, List<GuestData> guests)
    {
        if (IsDayRunning || guests == null || guests.Count == 0)
        {
            Debug.LogError("하루를 시작할 수 없음: 이미 진행 중이거나 손님이 없음");
            return;
        }

        CurrentDay = day;
        guestCount = guests.Count;
        results.Clear();
        IsDayRunning = true;

        List<GuestData> order = Shuffle(guests);
        AvoidLastFace(order);
        lastFace = order[order.Count - 1].spriteName;
        DayStarted?.Invoke(day, order);
    }

    // 전날 마지막 손님과 같은 얼굴이 바로 이어서 나오지 않게, 첫 손님을 다른 손님과 바꿈
    private void AvoidLastFace(List<GuestData> order)
    {
        if (order.Count < 2 || string.IsNullOrEmpty(lastFace) || order[0].spriteName != lastFace) return;
        int other = UnityEngine.Random.Range(1, order.Count);
        GuestData first = order[0];
        order[0] = order[other];
        order[other] = first;
    }

    // 원래 목록은 바꾸지 않고, 순서를 섞은 새 목록을 돌려줌
    public static List<GuestData> Shuffle(List<GuestData> guests)
    {
        var order = new List<GuestData>(guests);
        for (int i = order.Count - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);
            GuestData temp = order[i];
            order[i] = order[j];
            order[j] = temp;
        }
        return order;
    }

    // 손님 한 명의 심사가 끝날 때마다 호출
    public void ReportResult(
        GuestData guest,
        GuestData.Decision decision)
    {
        if (!IsDayRunning || guest == null)
            return;
        if (decision != GuestData.Decision.Admit && decision != GuestData.Decision.Reject
            && decision != GuestData.Decision.Capture && decision != GuestData.Decision.Left)
            return;

        // 같은 손님 결과가 두 번 들어오는 것을 방지
        if (results.Exists(entry => entry.guest == guest))
            return;

        GuestResult result = new GuestResult
        {
            guest = guest,
            decision = decision,
            isCorrect = IsCorrect(guest.type, decision)
        };
        results.Add(result);
        if (guest.type == GuestData.GuestType.Monster && decision == GuestData.Decision.Capture
            && !string.IsNullOrEmpty(guest.monsterId))
            CapturedMonsterIds.Add(guest.monsterId);

        if (results.Count >= guestCount)
        {
            IsDayRunning = false;
            DayEnded?.Invoke(
                CurrentDay,
                new List<GuestResult>(results)
            );
        }
        ResultReported?.Invoke(result);
    }

    public static bool IsCorrect(
        GuestData.GuestType type,
        GuestData.Decision decision)
    {
        switch (type)
        {
            case GuestData.GuestType.Human:
                return decision == GuestData.Decision.Admit;

            case GuestData.GuestType.Monster:
                return decision == GuestData.Decision.Capture;

            default:
                return false;
        }
    }

#if UNITY_EDITOR
    [ContextMenu("테스트: 하루 진행")]
    private void TestDay()
    {
        if (IsDayRunning)
        {
            Debug.LogWarning("이미 하루가 진행 중임");
            return;
        }

        GuestData human =
            ScriptableObject.CreateInstance<GuestData>();
        human.id = "test1";
        human.type = GuestData.GuestType.Human;

        GuestData monster =
            ScriptableObject.CreateInstance<GuestData>();
        monster.id = "test2";
        monster.type = GuestData.GuestType.Monster;

        Action<int, List<GuestResult>> log = (day, list) =>
        {
            int correctCount = list.FindAll(result => result.isCorrect).Count;
            Debug.Log($"{day}일차 종료, {list.Count}명 중 정답 {correctCount}명");
        };

        DayEnded += log;

        StartDay(1, new List<GuestData> { human, monster });

        if (IsDayRunning)
        {
            ReportResult(human, GuestData.Decision.Admit);
            ReportResult(monster, GuestData.Decision.Reject);
        }

        DayEnded -= log;

        Destroy(human);
        Destroy(monster);
    }

    [ContextMenu("테스트: 손님 순서 섞기")]
    private void TestShuffle()
    {
        var guests = new List<GuestData>();
        for (int i = 1; i <= 5; i++)
        {
            GuestData guest = ScriptableObject.CreateInstance<GuestData>();
            guest.id = "손님" + i;
            guests.Add(guest);
        }

        for (int i = 1; i <= 3; i++)
            Debug.Log($"{i}번째: " + string.Join(", ", Shuffle(guests).ConvertAll(g => g.id)));

        guests.ForEach(g => Destroy(g));
    }
#endif
}
