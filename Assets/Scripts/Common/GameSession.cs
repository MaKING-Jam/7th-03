using System;
using System.Collections.Generic;
using UnityEngine;

public enum EndingType { Normal, Bad }

// 새 게임 시작부터 엔딩까지의 진행. GameFlow와 같은 오브젝트에 붙임
// StartNewGame -> 신문 -> 심사 -> 백스테이지에서 괴물 고르기 -> 정산(Settled) -> GoNext -> 다음 날 신문 또는 엔딩(GameEnded)
[RequireComponent(typeof(GameFlow), typeof(Newspaper), typeof(Settlement))]
public class GameSession : MonoBehaviour
{
    // 타이틀이 다른 씬에 있으면 켬. 이 씬이 열리자마자 튜토리얼 시작 (Tutorial이 없거나 꺼져 있으면 1일차)
    [SerializeField] private bool startOnPlay = false;

    public bool HasEnded { get; private set; }

    public event Action<EndingType> GameEnded; // 엔딩 화면을 띄울 때 사용

    private GameFlow gameFlow;
    private Newspaper newspaper;
    private Settlement settlement;

    private void Awake()
    {
        gameFlow = GetComponent<GameFlow>();
        newspaper = GetComponent<Newspaper>();
        settlement = GetComponent<Settlement>();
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
        settlement.ResetTotal();
        newspaper.StartMorning(GameDataLoader.Load(), 1);
    }

    // 결과 화면의 다음 버튼에 연결. 다음 날로 가거나 엔딩을 알림
    public void GoNext()
    {
        if (HasEnded || settlement.Last == null || IsBusy) return; // 중복 클릭 무시

        if (settlement.Last.IsFailed) End(EndingType.Bad);
        else if (settlement.Last.day >= GameFlow.LastDay) End(EndingType.Normal);
        else newspaper.StartMorning(newspaper.Data, settlement.Last.day + 1);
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
        else Debug.Log($"{settlement.Last.day}일차 손님 {guests.Count}명, 박수 {settlement.Last.total}, 등급 {settlement.Last.grade}");
    }

    [ContextMenu("테스트 3: 다음으로")]
    private void TestNext()
    {
        GoNext();
    }
}
