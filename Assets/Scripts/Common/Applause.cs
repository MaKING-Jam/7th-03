using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 공연 중 관객석 아래에서 하나씩 올라오는 박수 장갑. 누르면 박수 점수를 얻음
// PerformanceView가 공연을 시작할 때 Begin을, 매 프레임 SetTime을 부름
public class Applause : MonoBehaviour
{
    // 장갑이 올라오는 자리. 흰 장갑 그림도 여기에 연결돼 있음
    [Serializable]
    private class Hands
    {
        public Image image;
        public float appearSeconds; // 지금은 안 씀. 화면 만들기 메뉴와 프리팹에 남아 있어서 지우지 않음
        public Sprite open;         // 벌린 손
        public Sprite near;         // 부딪히기 직전과 직후
        public Sprite closed;       // 붙어 있는 손
    }

    private class Glove
    {
        public int slot;
        public float appearTime;
        public bool isRainbow;
        public float hitTime = -1f; // 누른 때. 아직 안 눌렀으면 -1
        public TMP_Text scoreText;
        public bool IsHit => hitTime >= 0f;
    }

    // 하루에 나오는 장갑. 마지막 장갑이 공연 끝의 어두워지는 시간에 걸리지 않게 간격을 1초보다 조금 짧게 함
    public const int GloveCount = 9;
    public const int RainbowCount = 3; // 신문 큰 기사의 괴물이 공연할 때만 섞여 나옴
    private const float FirstSeconds = 1f;
    private const float IntervalSeconds = 0.93f;

    private const string SpriteFolder = "Applause/";

    [SerializeField] private List<Hands> hands = new List<Hands>();

    [Header("시간(초)")]
    [SerializeField] private float staySeconds = 1f;    // 장갑이 떠 있는 시간
    [SerializeField] private float moveSeconds = 0.12f; // 올라오고 내려가는 데 걸리는 시간. 떠 있는 시간에 포함
    [SerializeField] private float clapSeconds = 0.4f;  // 박수 한 번에 걸리는 시간
    [SerializeField] private float fadeSeconds = 0.35f; // 누른 장갑이 사라지는 시간
    [SerializeField] private float scoreSeconds = 0.7f; // +2가 떠 있는 시간

    [Header("누른 장갑")]
    [SerializeField] private float hitScale = 0.15f;
    [SerializeField] private float hitRise = 30f;

    private static readonly Color RainbowScoreColor = new Color(1f, 0.87f, 0.35f);
    private static readonly Color32 ScoreOutlineColor = new Color32(170, 25, 38, 255);

    private readonly List<Glove> gloves = new List<Glove>();
    private Vector2[] restPositions;
    private Vector3[] restScales; // 좌우를 뒤집은 손은 x가 -1
    private Image[] outlines;     // 누르면 보이는 흰 테두리
    private Sprite rainbowOpen;
    private Sprite rainbowClosed;
    private Sprite whiteOutline;
    private Sprite rainbowOutline;
    private TMP_FontAsset font;
    private Action<bool> onHit;
    private int whiteScore;
    private int rainbowScore;

    // 연습은 공연과 별도 인스턴스에서 장갑 한 쌍만 사용한다.
    private Button practiceButton;

    public Applause CreatePractice(Transform dialogue)
    {
        Hands art = hands.Find(h => h != null && h.open != null && h.near != null && h.closed != null);
        if (art == null) return null;

        var root = new GameObject("GlovePractice", typeof(RectTransform), typeof(RectMask2D), typeof(Applause));
        var area = (RectTransform)root.transform;
        area.SetParent(dialogue, false);
        // 마스터 오른편, 신문과 대사창 바로 위에서 올라온다.
        area.anchorMin = area.anchorMax = new Vector2(0.8f, 1f);
        area.pivot = new Vector2(0.5f, 0f);
        area.anchoredPosition = new Vector2(0f, 100f);
        area.sizeDelta = new Vector2(450f, 430f);

        var image = new GameObject("GloveButton", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        var rect = image.rectTransform;
        rect.SetParent(area, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = new Vector2(380f, 370f);

        Applause practice = root.GetComponent<Applause>();
        practice.hands.Add(new Hands { image = image, open = art.open, near = art.near, closed = art.closed });
        practice.staySeconds = float.PositiveInfinity;
        practice.clapSeconds = clapSeconds;
        practice.Prepare();
        practice.outlines[0].raycastTarget = false;
        Button button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.transition = Selectable.Transition.None;
        button.onClick.AddListener(() => button.interactable = false);
        practice.practiceButton = button;
        root.SetActive(false);
        return practice;
    }

    // 시간 제한, 점수 글자, 정산 콜백 없이 기존 대기 및 클릭 연출만 재생한다.
    public IEnumerator Practice(bool rainbow)
    {
        var glove = new Glove { isRainbow = rainbow };
        gameObject.SetActive(true);
        practiceButton.interactable = true;
        for (float t = 0f; practiceButton.interactable; t += Time.deltaTime)
        {
            ShowWaiting(glove, t);
            yield return null;
        }

        StageSound.PlayPracticeClap();
        for (float t = 0f; t < fadeSeconds; t += Time.deltaTime)
        {
            ShowHit(glove, t);
            yield return null;
        }
        Clear();
        gameObject.SetActive(false);
    }

    // 지금까지 누른 장갑의 비율 (0~1). 박수 소리 크기에 씀
    public float HitRatio => (float)gloves.FindAll(g => g.IsHit).Count / GloveCount;

    // 공연을 시작할 때 장갑 순서를 새로 정함. onHit은 장갑을 누를 때마다 불리고, 무지개 장갑이면 true
    public void Begin(bool hasRainbow, Action<bool> onHit)
    {
        Prepare();
        Clear();
        this.onHit = onHit;

        int previous = -1;
        for (int i = 0; i < GloveCount; i++)
        {
            int slot = UnityEngine.Random.Range(0, hands.Count);
            if (slot == previous) slot = (slot + UnityEngine.Random.Range(1, hands.Count)) % hands.Count; // 같은 자리에 연달아 나오지 않게 함
            gloves.Add(new Glove { slot = slot, appearTime = FirstSeconds + IntervalSeconds * i });
            previous = slot;
        }

        // 첫 장갑은 항상 흰색으로 두고, 나머지 중에서 무지개를 고름
        for (int count = hasRainbow ? RainbowCount : 0; count > 0;)
        {
            Glove glove = gloves[UnityEngine.Random.Range(1, GloveCount)];
            if (glove.isRainbow) continue;
            glove.isRainbow = true;
            count--;
        }
    }

    // 공연이 시작된 뒤 지난 시간에 맞춰 장갑을 움직이고, 누른 장갑을 확인함
    public void SetTime(float time)
    {
        if (restPositions == null) Prepare();
        for (int i = 0; i < hands.Count; i++)
        {
            hands[i].image.enabled = false;
            outlines[i].enabled = false;
        }

        bool isClicked = Input.GetMouseButtonDown(0) && !GameMenu.IsOpen;
        foreach (Glove glove in gloves)
        {
            float shownTime = time - glove.appearTime;
            if (!glove.IsHit)
            {
                if (shownTime < 0f || shownTime > staySeconds) continue;
                ShowWaiting(glove, shownTime);
                if (!isClicked || !IsUnderMouse(glove)) continue;

                isClicked = false; // 한 번에 하나만 누름
                glove.hitTime = time;
                glove.scoreText = CreateScoreText(glove);
                onHit?.Invoke(glove.isRainbow);
            }
            ShowHit(glove, time - glove.hitTime);
        }
    }

    // 공연이 끝나거나 멈추면 남은 글자와 장갑을 치움
    public void Clear()
    {
        foreach (Glove glove in gloves)
            if (glove.scoreText != null) Destroy(glove.scoreText.gameObject);
        gloves.Clear();
        if (outlines == null) return;
        for (int i = 0; i < hands.Count; i++)
        {
            hands[i].image.enabled = false;
            outlines[i].enabled = false;
        }
    }

    // 아래에서 올라와 박수 치다가 다시 내려감
    private void ShowWaiting(Glove glove, float shownTime)
    {
        Hands hand = hands[glove.slot];
        float phase = shownTime / clapSeconds % 1f; // 박수 한 번을 0에서 1로 봄. 0이 부딪히는 순간
        hand.image.enabled = true;
        hand.image.sprite = GetSprite(glove, phase);
        hand.image.color = Color.white;

        float hidden = Mathf.Clamp01(Mathf.Max(1f - shownTime / moveSeconds, 1f - (staySeconds - shownTime) / moveSeconds));
        RectTransform rect = hand.image.rectTransform;
        rect.anchoredPosition = restPositions[glove.slot] + Vector2.down * (rect.sizeDelta.y * hidden * hidden);
        rect.localScale = restScales[glove.slot];
    }

    // 손을 모은 채 흰 테두리로 강조되고, 커지면서 사라짐
    private void ShowHit(Glove glove, float hitTime)
    {
        if (hitTime < fadeSeconds)
        {
            Hands hand = hands[glove.slot];
            float progress = hitTime / fadeSeconds;
            var color = new Color(1f, 1f, 1f, Mathf.Clamp01(2f - 2f * progress)); // 절반까지는 또렷하게 보임
            Vector2 position = restPositions[glove.slot] + Vector2.up * (hitRise * progress);
            Vector3 scale = restScales[glove.slot] * (1f + hitScale * Mathf.Min(1f, progress * 4f));

            hand.image.sprite = glove.isRainbow ? rainbowClosed : hand.closed;
            outlines[glove.slot].sprite = glove.isRainbow ? rainbowOutline : whiteOutline;
            foreach (Image image in new[] { hand.image, outlines[glove.slot] })
            {
                image.enabled = image.sprite != null;
                image.color = color;
                image.rectTransform.anchoredPosition = position;
                image.rectTransform.localScale = scale;
            }
        }

        if (glove.scoreText == null) return;
        float scoreProgress = Mathf.Clamp01(hitTime / scoreSeconds);
        glove.scoreText.rectTransform.anchoredPosition = GetScorePosition(glove) + Vector2.up * (70f * scoreProgress);
        glove.scoreText.alpha = Mathf.Clamp01(2f - 2f * scoreProgress);
    }

    private Sprite GetSprite(Glove glove, float phase)
    {
        Hands hand = hands[glove.slot];
        bool isClosed = phase < 0.4f;
        if (glove.isRainbow) return isClosed ? rainbowClosed : rainbowOpen;
        if (isClosed) return hand.closed;
        return phase < 0.5f || phase > 0.9f ? hand.near : hand.open;
    }

    private bool IsUnderMouse(Glove glove)
    {
        return RectTransformUtility.RectangleContainsScreenPoint(hands[glove.slot].image.rectTransform, Input.mousePosition, null);
    }

    private Vector2 GetScorePosition(Glove glove)
    {
        return restPositions[glove.slot] + Vector2.up * (hands[glove.slot].image.rectTransform.sizeDelta.y + 40f);
    }

    private TMP_Text CreateScoreText(Glove glove)
    {
        var go = new GameObject("Score", typeof(RectTransform));
        go.transform.SetParent(transform, false);
        var text = go.AddComponent<TextMeshProUGUI>();
        if (font != null) text.font = font;
        text.text = $"+{(glove.isRainbow ? rainbowScore : whiteScore)}";
        text.fontSize = glove.isRainbow ? 96f : 76f;
        text.color = glove.isRainbow ? RainbowScoreColor : Color.white;
        text.alignment = TextAlignmentOptions.Center;
        text.fontMaterial.SetFloat(ShaderUtilities.ID_FaceDilate, 0.2f); // 테두리 때문에 글자가 얇아지지 않게
        text.outlineColor = ScoreOutlineColor;
        text.outlineWidth = 0.28f;
        text.raycastTarget = false;
        text.rectTransform.anchorMin = text.rectTransform.anchorMax = new Vector2(0.5f, 0f);
        text.rectTransform.sizeDelta = new Vector2(300f, 120f);
        return text;
    }

    // +2, +5로 보여 줄 숫자. 실제 점수는 Balance.csv에서 읽음
    public void SetScores(int white, int rainbow)
    {
        whiteScore = white;
        rainbowScore = rainbow;
    }

    private void Prepare()
    {
        if (restPositions != null) return;
        rainbowOpen = LoadSprite("Clap_Rainbow_1");
        rainbowClosed = LoadSprite("Clap_Rainbow_3");
        whiteOutline = LoadSprite("Clap_White_Outline");
        rainbowOutline = LoadSprite("Clap_Rainbow_Outline");
        foreach (TMP_FontAsset asset in Resources.FindObjectsOfTypeAll<TMP_FontAsset>())
            if (asset.name.StartsWith("SongMyung")) font = asset; // 게임 제목과 같은 글꼴

        restPositions = new Vector2[hands.Count];
        restScales = new Vector3[hands.Count];
        outlines = new Image[hands.Count];
        for (int i = 0; i < hands.Count; i++)
        {
            RectTransform rect = hands[i].image.rectTransform;
            restPositions[i] = rect.anchoredPosition;
            restScales[i] = rect.localScale;

            // 테두리는 손을 복제해서 바로 뒤에 놓음
            outlines[i] = Instantiate(hands[i].image, transform, false);
            outlines[i].name = hands[i].image.name + "_Outline";
            outlines[i].transform.SetSiblingIndex(hands[i].image.transform.GetSiblingIndex());
            outlines[i].enabled = false;
        }
    }

    private static Sprite LoadSprite(string fileName)
    {
        Sprite sprite = Resources.Load<Sprite>(SpriteFolder + fileName);
        if (sprite == null) Debug.LogError($"장갑 그림을 찾을 수 없음: Resources/{SpriteFolder}{fileName}");
        return sprite;
    }
}
