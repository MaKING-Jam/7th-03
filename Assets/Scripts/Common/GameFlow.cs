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
    public bool IsDayRunning { get; private set; }

    public event Action<int, List<GuestData>> DayStarted;
    public event Action<int, List<GuestResult>> DayEnded;

    private readonly List<GuestResult> results = new List<GuestResult>();
    private int guestCount;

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

        DayStarted?.Invoke(day, new List<GuestData>(guests));
    }

    public void ReportResult(
        GuestData guest,
        GuestData.Decision decision)
    {
        if (!IsDayRunning || guest == null)
            return;

        // 같은 손님 결과가 두 번 들어오는 것을 방지
        if (results.Exists(result => result.guest == guest))
            return;

        results.Add(new GuestResult
        {
            guest = guest,
            decision = decision,
            isCorrect = IsCorrect(guest.type, decision)
        });

        if (results.Count >= guestCount)
        {
            IsDayRunning = false;
            DayEnded?.Invoke(
                CurrentDay,
                new List<GuestResult>(results)
            );
        }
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

            case GuestData.GuestType.Danger:
                return decision == GuestData.Decision.Reject;

            default:
                return false;
        }
    }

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
}