using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// 공연 화면. 무대에 올린 괴물의 그림 2장을 번갈아 보여 주고, 끝나면 다음 날이나 엔딩으로 넘어감
// 그림이 없는 괴물은 공연 없이 바로 넘어감
public class PerformanceView : MonoBehaviour
{
    [Serializable]
    private class Act
    {
        public string monsterId; // Guests.csv의 MonsterID
        public Sprite first;
        public Sprite second;
    }

    // 그림마다 조명이 비출 곳. 화면 왼쪽 끝이 0, 오른쪽 끝이 1920
    [Serializable]
    private class Spot
    {
        public Sprite act;
        public float x;
    }

    [SerializeField] private GameObject panel;
    [SerializeField] private Image actImage;
    [SerializeField] private Image blackout; // 시작과 끝에 화면을 덮는 검은 막
    [SerializeField] private Applause applause; // 비어 있으면 박수 없이 진행
    [SerializeField] private List<Act> acts = new List<Act>();

    [Header("조명")]
    [SerializeField] private Image spotlight; // 가운데만 뚫린 어두운 막. 비어 있으면 조명 없이 진행
    [SerializeField] private List<Spot> spots = new List<Spot>();
    [SerializeField] private float spotMoveSeconds = 0.25f; // 조명이 다음 자리로 옮겨 가는 시간

    [Header("시간(초)")]
    [SerializeField] private float totalSeconds = 10f; // 공연 전체 길이. 어두워지는 시간 포함
    [SerializeField] private float switchSeconds = 1f; // 그림이 바뀌는 간격
    [SerializeField] private float fadeSeconds = 0.5f;

    private GameSession session;
    private Settlement settlement;
    private bool isPlaying;

    private void Awake()
    {
        panel.SetActive(false);
        session = FindObjectOfType<GameSession>();
        if (session == null)
        {
            Debug.LogError("씬에 GameSession이 없음. GameFlow 오브젝트에 추가해야 함");
            return;
        }

        settlement = session.GetComponent<Settlement>();
        settlement.Settled += OnSettled;
    }

    private void OnDestroy()
    {
        if (settlement != null) settlement.Settled -= OnSettled;
    }

    private void OnSettled(DaySettlement result)
    {
        if (result.IsFailed || session.SkipsPerformance) return; // GameSession이 바로 넘김
        StopAllCoroutines(); // 미리보기 중이었으면 멈춤
        Close();
        StartCoroutine(PlayThenGoNext(result));
    }

    private IEnumerator PlayThenGoNext(DaySettlement result)
    {
        GuestData performer = result.performer;
        Act act = acts.Find(a => performer != null && a.monsterId == performer.monsterId);
        if (act == null)
        {
            Debug.Log("공연 그림이 없어서 바로 넘어감");
            yield return null; // 정산을 받는 다른 화면들이 끝난 뒤에 넘어감
        }
        else
        {
            yield return Play(act, result.matchesNews, settlement.AddClap);
        }
        StageSound.End();
        session.GoNext();

        // 전환용 검은 화면이 다 덮이기 전에 창구가 비치지 않게, 다음 신문이나 엔딩이 준비될 때까지 검은 채로 둠
        Newspaper newspaper = session.GetComponent<Newspaper>();
        while (GameManager.IsTransitioning && !newspaper.IsMorning && !session.HasEnded) yield return null;
        Close();
    }

    // hasRainbow는 무지개 장갑이 나오는 날인지, onClap은 장갑을 누를 때마다 부를 것
    private IEnumerator Play(Act act, bool hasRainbow, Action<bool> onClap)
    {
        isPlaying = true;
        Newspaper newspaper = session.GetComponent<Newspaper>();
        if (newspaper != null) newspaper.HideReopenButton(); // 창구에 놓인 신문이 무대를 가리지 않게 함

        panel.SetActive(true);
        StageSound.PlayPerformanceMusic();
        if (applause != null)
        {
            applause.SetScores(settlement.Balance.clapScore, settlement.Balance.rainbowClapScore);
            applause.Begin(hasRainbow, onClap);
        }
        for (float time = 0f; time < totalSeconds; time += Time.deltaTime)
        {
            StageSound.SetPerformanceFade((totalSeconds - time) / Mathf.Max(0.8f, fadeSeconds));
            bool isFirst = (int)(time / switchSeconds) % 2 == 0;
            actImage.sprite = isFirst ? act.first : act.second;
            if (spotlight != null) MoveSpotlight(act, isFirst, time);
            if (applause != null)
            {
                applause.SetTime(time);
                StageSound.SetClaps(applause.HitRatio);
            }
            SetBlackout(Mathf.Max(1f - time / fadeSeconds, 1f - (totalSeconds - time) / fadeSeconds));
            yield return null;
        }
        SetBlackout(1f);
        if (applause != null) applause.Clear();
    }

    private void Close()
    {
        panel.SetActive(false);
        isPlaying = false;
    }

    // 그림이 바뀌면 조명이 이전 자리에서 새 자리로 따라감
    private void MoveSpotlight(Act act, bool isFirst, float time)
    {
        float to = FindSpot(isFirst ? act.first : act.second);
        float from = time < switchSeconds ? to : FindSpot(isFirst ? act.second : act.first);
        float x = Mathf.SmoothStep(from, to, time % switchSeconds / spotMoveSeconds);
        spotlight.rectTransform.anchoredPosition = new Vector2(x - 960f, 0f);
    }

    private float FindSpot(Sprite sprite)
    {
        Spot spot = spots.Find(s => s.act == sprite);
        return spot != null ? spot.x : 960f;
    }

    private void SetBlackout(float alpha)
    {
        blackout.color = new Color(0f, 0f, 0f, Mathf.Clamp01(alpha));
    }

    // 확인용: 게임 진행에는 영향 없이 공연만 봄
    [ContextMenu("테스트: 첫 번째 공연 미리보기")]
    private void TestPlay()
    {
        if (Application.isPlaying && acts.Count > 0) PreviewMonster(acts[0].monsterId);
    }

    // 확인용: 백스테이지 미리보기에서 고른 괴물의 공연을 이어서 보여 줌
    public void PreviewMonster(string monsterId)
    {
        Act act = acts.Find(a => a.monsterId == monsterId);
        if (isPlaying || act == null) return;
        StartCoroutine(Preview(act));
    }

    private IEnumerator Preview(Act act)
    {
        yield return Play(act, true, null); // 미리보기에서는 무지개 장갑도 볼 수 있게 함
        StageSound.End();
        Close();
    }
}
