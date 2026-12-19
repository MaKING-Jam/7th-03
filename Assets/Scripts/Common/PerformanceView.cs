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

    [SerializeField] private GameObject panel;
    [SerializeField] private Image actImage;
    [SerializeField] private Image blackout; // 시작과 끝에 화면을 덮는 검은 막
    [SerializeField] private List<Act> acts = new List<Act>();

    [Header("시간(초)")]
    [SerializeField] private float totalSeconds = 10f; // 공연 전체 길이. 어두워지는 시간 포함
    [SerializeField] private float switchSeconds = 2.5f; // 그림이 바뀌는 간격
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
        panel.SetActive(false);
        isPlaying = false;
        StartCoroutine(PlayThenGoNext(result.performer));
    }

    private IEnumerator PlayThenGoNext(GuestData performer)
    {
        Act act = acts.Find(a => performer != null && a.monsterId == performer.monsterId);
        if (act == null)
        {
            Debug.Log("공연 그림이 없어서 바로 넘어감");
            yield return null; // 정산을 받는 다른 화면들이 끝난 뒤에 넘어감
        }
        else
        {
            yield return Play(act);
        }
        session.GoNext();
    }

    private IEnumerator Play(Act act)
    {
        isPlaying = true;
        Newspaper newspaper = session.GetComponent<Newspaper>();
        if (newspaper != null) newspaper.HideReopenButton(); // 창구에 놓인 신문이 무대를 가리지 않게 함

        panel.SetActive(true);
        for (float time = 0f; time < totalSeconds; time += Time.deltaTime)
        {
            bool isFirst = (int)(time / switchSeconds) % 2 == 0;
            actImage.sprite = isFirst ? act.first : act.second;
            SetBlackout(Mathf.Max(1f - time / fadeSeconds, 1f - (totalSeconds - time) / fadeSeconds));
            yield return null;
        }
        panel.SetActive(false);
        isPlaying = false;
    }

    private void SetBlackout(float alpha)
    {
        blackout.color = new Color(0f, 0f, 0f, Mathf.Clamp01(alpha));
    }

    // 확인용: 게임 진행에는 영향 없이 공연만 봄
    [ContextMenu("테스트: 첫 번째 공연 미리보기")]
    private void TestPlay()
    {
        if (Application.isPlaying && !isPlaying && acts.Count > 0) StartCoroutine(Play(acts[0]));
    }
}
