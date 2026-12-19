using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// 공연 중 화면 아래에서 올라와 박수 치는 관객의 손. PerformanceView가 매 프레임 SetTime을 부름
// 한 명씩 따라 치기 시작해서 점점 늘어나고, 마지막에는 모두 빠르게 침
public class Applause : MonoBehaviour
{
    [Serializable]
    private class Hands
    {
        public Image image;
        public float appearSeconds; // 공연 시작 뒤 나오는 때
        public Sprite open;         // 벌린 손
        public Sprite near;         // 부딪히기 직전과 직후
        public Sprite closed;       // 붙어 있는 손
    }

    [SerializeField] private List<Hands> hands = new List<Hands>();

    [Header("빠르기(초)")]
    [SerializeField] private float clapSeconds = 0.46f;     // 박수 한 번에 걸리는 시간
    [SerializeField] private float fastClapSeconds = 0.32f; // 마지막에 빠르게 칠 때
    [SerializeField] private float fastFrom = 7f;           // 빠르게 치기 시작하는 때
    [SerializeField] private float riseSeconds = 0.5f;      // 아래에서 올라오는 시간

    [Header("흔들림")]
    [SerializeField] private float swayAngle = 3f;
    [SerializeField] private float swayHeight = 6f;
    [SerializeField] private float hitScale = 0.06f; // 부딪히는 순간 커지는 정도

    private Vector2[] restPositions;
    private Vector3[] restScales; // 좌우를 뒤집은 손은 x가 -1

    // 공연이 시작된 뒤 지난 시간에 맞춰 손의 모양과 위치를 정함
    public void SetTime(float time)
    {
        if (restPositions == null) SaveRest();
        for (int i = 0; i < hands.Count; i++) Move(i, time);
    }

    // 지금 박수 치고 있는 관객의 비율 (0~1). 박수 소리 크기에 씀
    public float GetClappingRatio(float time)
    {
        if (hands.Count == 0) return 0f;
        return (float)hands.FindAll(h => time > h.appearSeconds).Count / hands.Count;
    }

    private void Move(int i, float time)
    {
        Hands hand = hands[i];
        float shownTime = time - hand.appearSeconds;
        hand.image.enabled = shownTime > 0f;
        if (shownTime <= 0f) return;

        // 사람마다 빠르기와 시작이 다르고, 같은 사람도 박자가 조금씩 흔들림
        float claps = Mathf.Min(time, fastFrom) / clapSeconds + Mathf.Max(0f, time - fastFrom) / fastClapSeconds;
        float phase = claps * (1f + (i * 3 % 5 - 2) * 0.05f) + i * 0.37f + 0.12f * Mathf.Sin(time * 1.3f + i * 2f);
        phase -= Mathf.Floor(phase); // 박수 한 번을 0에서 1로 봄. 0이 부딪히는 순간

        hand.image.sprite = GetSprite(hand, phase);
        float hitPower = Mathf.Max(0f, 1f - phase / 0.2f);

        float hidden = 1f - Mathf.Clamp01(shownTime / riseSeconds);
        RectTransform rect = hand.image.rectTransform;
        float y = swayHeight * Mathf.Sin(time * 2.3f + i) - rect.sizeDelta.y * hidden * hidden * hidden;
        rect.anchoredPosition = restPositions[i] + new Vector2(0f, y);
        rect.localEulerAngles = new Vector3(0f, 0f, swayAngle * Mathf.Sin(time * 1.7f + i * 1.9f));
        rect.localScale = restScales[i] * (1f + hitScale * hitPower);
    }

    private static Sprite GetSprite(Hands hand, float phase)
    {
        if (phase < 0.32f) return hand.closed;
        if (phase < 0.46f) return hand.near;
        if (phase < 0.84f) return hand.open;
        return hand.near;
    }

    private void SaveRest()
    {
        restPositions = new Vector2[hands.Count];
        restScales = new Vector3[hands.Count];
        for (int i = 0; i < hands.Count; i++)
        {
            restPositions[i] = hands[i].image.rectTransform.anchoredPosition;
            restScales[i] = hands[i].image.rectTransform.localScale;
        }
    }
}
