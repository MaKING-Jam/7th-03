using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 실패 뉴스 한 건. Resources/CSV/FailNews.csv에서 읽음
public class FailNews
{
    public string headline;
    public string article;
    public string masterWords; // 마스터의 한마디
}

// 배드엔딩의 마지막 화면인 신문. 처음으로를 누르면 타이틀로 돌아감
public class FailNewsView : MonoBehaviour
{
    private const string TitleScene = "TitleScene";

    [SerializeField] private GameObject panel;
    [SerializeField] private Button titleButton;

    [Header("신문")]
    [SerializeField] private TMP_Text dayText;
    [SerializeField] private TMP_Text headlineText;
    [SerializeField] private TMP_Text articleText;
    [SerializeField] private TMP_Text masterText;

    [Header("실패 이유별 사진")]
    [SerializeField] private Image photo;
    [SerializeField] private Sprite monsterAdmittedPhoto;
    [SerializeField] private Sprite noAudiencePhoto;
    [SerializeField] private Sprite noPerformerPhoto;

    private void Awake()
    {
        panel.SetActive(false);
        titleButton.onClick.AddListener(GoTitle);
    }

    public void Show(int day, FailReason reason)
    {
        FailNews news = GameDataLoader.LoadFailNews(reason);
        dayText.text = NewspaperView.GetDateText(day);
        headlineText.text = news.headline;
        articleText.text = news.article;
        masterText.text = news.masterWords;
        panel.SetActive(true);
        ShowPhoto(GetPhoto(reason));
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
            case FailReason.NoAudience: return noAudiencePhoto;
            case FailReason.NoPerformer: return noPerformerPhoto;
            default: return monsterAdmittedPhoto;
        }
    }

    private void GoTitle()
    {
        GameManager.LoadScene(TitleScene);
    }

    // 확인용: Play 중 컴포넌트 우클릭 메뉴에서 실행
    [ContextMenu("테스트: 괴물 입장 뉴스")]
    private void TestMonster()
    {
        Show(2, FailReason.MonsterAdmitted);
    }

    [ContextMenu("테스트: 관객 0명 뉴스")]
    private void TestAudience()
    {
        Show(1, FailReason.NoAudience);
    }

    [ContextMenu("테스트: 공연진 0명 뉴스")]
    private void TestPerformer()
    {
        Show(3, FailReason.NoPerformer);
    }
}
