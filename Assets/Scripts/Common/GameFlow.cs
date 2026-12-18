using System;
using System.Collections.Generic;
using UnityEngine;

public class GuestResult
{
    public GuestData guest;
    public Decision decision;
    public bool isCorrect;
}

public class GameFlow : MonoBehaviour
{
    public const int LastDay = 3;

    public int CurrentDay { get; private set; }
    public bool IsDayRunning { get; private set; }

    // 신문으로 열린 질문 id. 다음 날에도 유지됨
    public HashSet<string> UnlockedQuestionIds { get; } = new HashSet<string>();

    public event Action<int, List<GuestData>> DayStarted;   // A가 받아서 심사 시작
    public event Action<int, List<GuestResult>> DayEnded;   // C가 받아서 공연, 정산 표시

    private readonly List<GuestResult> results = new List<GuestResult>();
    private int guestCount;

    // 하루 시작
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
        DayStarted?.Invoke(day, guests);
    }

    // A가 손님 한 명의 심사가 끝날 때마다 호출
    public void ReportResult(GuestData guest, Decision decision)
    {
        if (!IsDayRunning || guest == null) return;
        if (results.Exists(r => r.guest == guest)) return; // 중복 보고 무시

        results.Add(new GuestResult
        {
            guest = guest,
            decision = decision,
            isCorrect = IsCorrect(guest.type, decision)
        });

        if (results.Count >= guestCount)
        {
            IsDayRunning = false;
            DayEnded?.Invoke(CurrentDay, new List<GuestResult>(results));
        }
    }

    public static bool IsCorrect(GuestType type, Decision decision)
    {
        switch (type)
        {
            case GuestType.Human: return decision == Decision.Admit;
            case GuestType.Monster: return decision == Decision.Capture;
            default: return false;
        }
    }

    // 확인용: Play 중 컴포넌트 우클릭 메뉴에서 실행
    [ContextMenu("테스트: 하루 진행")]
    private void TestDay()
    {
        var human = new GuestData { id = "test1", type = GuestType.Human };
        var monster = new GuestData { id = "test2", type = GuestType.Monster };
        Action<int, List<GuestResult>> log = (day, list) =>
            Debug.Log($"{day}일차 종료, {list.Count}명 중 정답 {list.FindAll(r => r.isCorrect).Count}명");

        DayEnded += log;
        StartDay(1, new List<GuestData> { human, monster });
        ReportResult(human, Decision.Admit);
        ReportResult(monster, Decision.Reject);
        DayEnded -= log;
    }
}