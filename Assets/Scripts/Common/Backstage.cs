using System;
using System.Collections.Generic;
using UnityEngine;

// 백스테이지 대사. Resources/CSV/Backstage.csv에서 읽음
[Serializable]
public class BackstageLine
{
    public string monsterId;
    public string line;       // 카드에 보이는 말
    public string pickedLine; // 골랐을 때 카드에 보이는 말
    public int height;        // 카드 안 그림의 높이. 창 높이는 504이고 그림은 창 바닥에 붙음
    public int moveDown;      // 그림을 아래로 내리는 정도. 크게 키울 때 머리가 올라가지 않게 씀
}

// 하루 심사가 끝나면 포획한 괴물 중 한 명을 골라 무대에 올림. GameFlow와 같은 오브젝트에 붙임
// 흐름: 심사 끝 -> 백스테이지 -> Pick -> Settlement.Settled (고른 괴물은 settlement.Last.performer)
[RequireComponent(typeof(Settlement))]
public class Backstage : MonoBehaviour
{
    public bool IsOpen { get; private set; }

    public event Action<IReadOnlyList<GuestData>> Opened; // 고를 수 있는 괴물 전달
    public event Action Closed;

    private Settlement settlement;
    private List<GuestData> candidates = new List<GuestData>();
#if UNITY_EDITOR
    private bool isPreview;
#endif

    private void Awake()
    {
        settlement = GetComponent<Settlement>();
        settlement.PerformerNeeded += Open;
    }

    private void OnDestroy()
    {
        if (settlement != null) settlement.PerformerNeeded -= Open;
    }

    private void Open(List<GuestData> monsters)
    {
        candidates = monsters;
        IsOpen = true;
        Opened?.Invoke(candidates);
    }

    public void Pick(GuestData performer)
    {
        if (!IsOpen || !candidates.Contains(performer)) return;

        IsOpen = false;
        Closed?.Invoke();
#if UNITY_EDITOR
        if (isPreview)
        {
            isPreview = false;
            PerformanceView performance = FindObjectOfType<PerformanceView>();
            if (performance != null) performance.PreviewMonster(performer.monsterId);
            return;
        }
#endif
        settlement.SetPerformer(performer);
    }

#if UNITY_EDITOR
    // 확인용: 점수에 영향 없이 화면만 띄워 봄. 이어서 눌러도 바로 바뀜
    [ContextMenu("테스트: 괴물 1명 미리보기")]
    private void TestOne()
    {
        Preview(1);
    }

    [ContextMenu("테스트: 괴물 2명 미리보기")]
    private void TestTwo()
    {
        Preview(2);
    }

    [ContextMenu("테스트: 괴물 3명 미리보기")]
    private void TestThree()
    {
        Preview(3);
    }

    public void Preview(params string[] monsterIds)
    {
        if (IsOpen && !isPreview) return;
        isPreview = true;
        Open(GameDataLoader.Load().guests.FindAll(g => Array.IndexOf(monsterIds, g.monsterId) >= 0));
    }

    private void Preview(int count)
    {
        if (IsOpen && !isPreview) return; // 실제로 고르는 중이면 방해하지 않음

        List<GuestData> monsters = GameDataLoader.Load().guests.FindAll(g => g.type == GuestData.GuestType.Monster);
        isPreview = true;
        Open(monsters.GetRange(0, Mathf.Min(count, monsters.Count)));
    }
#endif
}
