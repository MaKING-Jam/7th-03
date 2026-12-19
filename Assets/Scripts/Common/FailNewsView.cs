using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 실패 뉴스 한 건. Resources/CSV/FailNews.csv에서 읽음
public class FailNews
{
    public string headline;
    public string article;
    public string quoteTitle; // 오른쪽 위 칸
    public string quote;
    public string sideTitle;  // 오른쪽 아래 칸
    public string side;
}

// 배드엔딩 때 결과 화면보다 먼저 나오는 신문. 결과 보기를 누르면 결과 화면으로 넘어감
public class FailNewsView : MonoBehaviour
{
    [SerializeField] private GameObject panel;
    [SerializeField] private Button nextButton;

    [Header("신문")]
    [SerializeField] private TMP_Text dayText;
    [SerializeField] private TMP_Text headlineText;
    [SerializeField] private TMP_Text articleText;
    [SerializeField] private TMP_Text guideTitleText;
    [SerializeField] private TMP_Text guideText;
    [SerializeField] private TMP_Text sideTitleText;
    [SerializeField] private TMP_Text sideText;

    [Header("실패 이유별 사진")]
    [SerializeField] private Image photo;
    [SerializeField] private Sprite monsterAdmittedPhoto;
    [SerializeField] private Sprite noAudiencePhoto;
    [SerializeField] private Sprite noPerformerPhoto;

    private Action onNext;
    private Sprite desertedCircus;
    private Sprite emptyRing;

    private void Awake()
    {
        panel.SetActive(false);
        nextButton.onClick.AddListener(Next);
    }

    public void Show(int day, FailReason reason, Action next)
    {
        onNext = next;
        FailNews news = GameDataLoader.LoadFailNews(reason);
        dayText.text = $"제{day}일";
        headlineText.text = news.headline;
        articleText.text = news.article;
        guideTitleText.text = news.quoteTitle;
        guideText.text = news.quote;
        sideTitleText.text = news.sideTitle;
        sideText.text = news.side;
        ShowPhoto(GetPhoto(reason));
        panel.SetActive(true);
    }

    // 사진 비율이 달라도 칸을 꽉 채우고, 넘치는 부분은 잘림
    private void ShowPhoto(Sprite sprite)
    {
        photo.sprite = sprite;
        photo.enabled = sprite != null;
        if (sprite == null) return;

        Rect frame = ((RectTransform)photo.transform.parent).rect;
        float scale = Mathf.Max(frame.width / sprite.rect.width, frame.height / sprite.rect.height);
        photo.rectTransform.sizeDelta = sprite.rect.size * scale;
    }

    private Sprite GetPhoto(FailReason reason)
    {
        switch (reason)
        {
            case FailReason.ExcessHumanCapture: return LoadPressPhoto(ref desertedCircus, "DesertedCircus", noAudiencePhoto);
            case FailReason.NoAudience: return noAudiencePhoto;
            case FailReason.NoPerformer: return LoadPressPhoto(ref emptyRing, "EmptyRing", noPerformerPhoto);
            default: return monsterAdmittedPhoto;
        }
    }

    private static Sprite LoadPressPhoto(ref Sprite cached, string name, Sprite fallback)
    {
        if (cached != null) return cached;
        Texture2D texture = Resources.Load<Texture2D>("FailNewsArt/" + name);
        if (texture == null) return fallback;
        cached = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f));
        return cached;
    }

    private void OnDestroy()
    {
        if (desertedCircus != null) Destroy(desertedCircus);
        if (emptyRing != null) Destroy(emptyRing);
    }

    private void Next()
    {
        panel.SetActive(false);
        onNext?.Invoke();
    }

    // 확인용: Play 중 컴포넌트 우클릭 메뉴에서 실행
    [ContextMenu("테스트: 인간 과다 포획 뉴스")]
    private void TestExcessCapture()
    {
        Show(2, FailReason.ExcessHumanCapture, null);
    }

    [ContextMenu("테스트: 괴물 입장 뉴스")]
    private void TestMonster()
    {
        Show(2, FailReason.MonsterAdmitted, null);
    }

    [ContextMenu("테스트: 관객 0명 뉴스")]
    private void TestAudience()
    {
        Show(1, FailReason.NoAudience, null);
    }

    [ContextMenu("테스트: 공연진 0명 뉴스")]
    private void TestPerformer()
    {
        Show(3, FailReason.NoPerformer, null);
    }
}
