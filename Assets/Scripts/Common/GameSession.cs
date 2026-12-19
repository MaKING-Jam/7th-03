using System;
using System.Collections.Generic;
using UnityEngine;

public enum EndingType { Normal, Bad }

// 새 게임 시작부터 엔딩까지의 진행. GameFlow와 같은 오브젝트에 붙임
// StartNewGame -> 신문 -> 심사 -> 백스테이지에서 괴물 고르기 -> 정산(Settled) -> 공연 -> GoNext -> 다음 날 신문 또는 엔딩(GameEnded)
[RequireComponent(typeof(GameFlow), typeof(Newspaper), typeof(Settlement))]
public class GameSession : MonoBehaviour
{
    // 타이틀이 다른 씬에 있으면 켬. 이 씬이 열리자마자 튜토리얼 시작 (Tutorial이 없거나 꺼져 있으면 1일차)
    [SerializeField] private bool startOnPlay = false;

    // 켜면 공연 화면 없이 바로 다음으로 넘어감. 끄면 공연 화면이 끝날 때 GoNext를 부름
    [SerializeField] private bool skipPerformance = true;

    public bool HasEnded { get; private set; }
    public bool SkipsPerformance => skipPerformance;

    public event Action<EndingType> GameEnded; // 엔딩 화면을 띄울 때 사용

    private GameFlow gameFlow;
    private Newspaper newspaper;
    private Settlement settlement;
    private bool isGoingNext;

    private void Awake()
    {
        gameFlow = GetComponent<GameFlow>();
        newspaper = GetComponent<Newspaper>();
        settlement = GetComponent<Settlement>();
        settlement.Settled += OnSettled;
    }

    private void OnDestroy()
    {
        if (settlement != null) settlement.Settled -= OnSettled;
    }

    private void OnSettled(DaySettlement result)
    {
        isGoingNext = skipPerformance || result.IsFailed; // 실패한 날은 공연이 없음
    }

    // 정산을 받는 다른 화면들이 모두 끝난 뒤에 넘어가도록 다음 프레임에 진행
    private void Update()
    {
        if (!isGoingNext || GameManager.IsTransitioning) return;
        isGoingNext = false;
        GoNext();
    }

    private void Start()
    {
        if (!startOnPlay) return;
        Tutorial tutorial = GetComponent<Tutorial>();
        if (tutorial != null && tutorial.enabled) tutorial.StartTutorial();
        else StartNewGame();
    }

    // CSV를 읽고 1일차부터 시작. 튜토리얼부터 하려면 Tutorial의 StartTutorial을 부름
    public void StartNewGame()
    {
        if (IsBusy)
        {
            Debug.LogError("하루가 진행 중이라 새 게임을 시작할 수 없음. 중간에 다시 시작하려면 씬을 다시 불러와야 함");
            return;
        }

        HasEnded = false;
        gameFlow.UnlockedQuestionIds.Clear();
        gameFlow.CapturedMonsterIds.Clear();
        settlement.ResetTotal();
        newspaper.StartMorning(GameDataLoader.Load(), 1);
        GameManager.ShowDayCard(1);
    }

    // 공연이 끝나면 부름. 다음 날로 가거나 엔딩을 알림. 엔딩이면 결과 화면이 뜸
    public void GoNext()
    {
        if (HasEnded || settlement.Last == null || IsBusy) return;
        if (!GameManager.FadeAction(AdvanceChapter)) isGoingNext = true;
    }

    private void AdvanceChapter()
    {
        if (HasEnded || settlement.Last == null || IsBusy) return; // 중복 클릭 무시

        if (settlement.Last.IsFailed) End(EndingType.Bad);
        else if (settlement.Last.day >= GameFlow.LastDay) End(settlement.FinalGrade == "F" ? EndingType.Bad : EndingType.Normal);
        else
        {
            int nextDay = settlement.Last.day + 1;
            newspaper.StartMorning(newspaper.Data, nextDay);
            GameManager.ShowDayCard(nextDay);
        }
    }

    private void End(EndingType ending)
    {
        HasEnded = true;
        Debug.Log($"{ending} 엔딩, 누적 박수 {settlement.TotalApplause}");
        GameEnded?.Invoke(ending);
    }

    public bool IsBusy => gameFlow.IsDayRunning || newspaper.IsMorning || settlement.IsChoosingPerformer;

    // 확인용: Play 중 컴포넌트 우클릭 메뉴에서 1, 2, 3 순서로 반복
    [ContextMenu("테스트 1: 새 게임 시작")]
    private void TestStart()
    {
        StartNewGame();
    }

    [ContextMenu("테스트 2: 오늘 손님 모두 맞히기")]
    private void TestClearDay()
    {
        newspaper.Close();
        if (!gameFlow.IsDayRunning) return;

        List<GuestData> guests = newspaper.Data.GetGuests(gameFlow.CurrentDay);
        foreach (GuestData guest in guests)
            gameFlow.ReportResult(guest, guest.type == GuestData.GuestType.Human ? GuestData.Decision.Admit : GuestData.Decision.Capture);
        if (settlement.IsChoosingPerformer) Debug.Log("백스테이지에서 무대에 올릴 괴물을 고르세요");
        else Debug.Log($"{settlement.Last.day}일차 손님 {guests.Count}명, 박수 {settlement.Last.total}");
    }

    [ContextMenu("테스트 2-2: 오늘 손님 모두 입장시켜서 실패하기")]
    private void TestFailDay()
    {
        newspaper.Close();
        if (!gameFlow.IsDayRunning) return;

        foreach (GuestData guest in newspaper.Data.GetGuests(gameFlow.CurrentDay))
            gameFlow.ReportResult(guest, GuestData.Decision.Admit);
    }

    [ContextMenu("테스트 3: 다음으로")]
    private void TestNext()
    {
        GoNext();
    }
}
