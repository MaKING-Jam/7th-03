using System.Collections;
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
    private const float FadeSeconds = 1.4f;
    private const float BeforeGlow = 0.45f;
    private const float GlowIn = 1.35f;
    private const float GlowOut = 1.65f;
    private const float AfterGlow = 0.55f;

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
        NewspaperView.FitPhoto(photo, GetPhoto(reason));
    }

    private Sprite GetPhoto(FailReason reason)
    {
        switch (reason)
        {
            case FailReason.LowScore:
            case FailReason.NoAudience: return noAudiencePhoto;
            case FailReason.NoPerformer: return noPerformerPhoto;
            default: return monsterAdmittedPhoto;
        }
    }

    private void GoTitle()
    {
        GameManager.LoadScene(TitleScene, fadeSeconds: FadeSeconds, whileBlack: PlayMasterEye);
    }

    // 신문을 내리기 전에 인쇄된 눈만 암전용 막 위에 다시 그린다.
    private IEnumerator PlayMasterEye(Image blackout)
    {
        Image paper = masterText.GetComponentInParent<Image>();
        Shader shader = Resources.Load<Shader>("BadEndingEye");
        yield return new WaitForSecondsRealtime(BeforeGlow);

        if (paper == null || paper.sprite == null || shader == null || !shader.isSupported)
        {
            Debug.LogWarning("배드엔딩 신문 또는 눈 셰이더가 없어 암전만 진행합니다.");
            yield break;
        }

        var corners = new Vector3[4];
        var glow = new Material(shader);
        Material previous = blackout.material;
        try
        {
            glow.SetTexture("_PaperTex", paper.sprite.texture);
            glow.SetVector("_PaperUV", UnityEngine.Sprites.DataUtility.GetOuterUV(paper.sprite));
            blackout.material = glow;

            for (float t = 0f; t < GlowIn + GlowOut; t += Time.unscaledDeltaTime)
            {
                if (paper == null) break;
                // 신문과 암전용 캔버스의 화면 비율 설정이 달라서 실제 표시 영역을 사용한다.
                paper.rectTransform.GetWorldCorners(corners);
                Camera cam = paper.canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : paper.canvas.worldCamera;
                Vector2 min = RectTransformUtility.WorldToScreenPoint(cam, corners[0]);
                Vector2 max = RectTransformUtility.WorldToScreenPoint(cam, corners[2]);
                glow.SetVector("_PaperRect", new Vector4(min.x / Screen.width, min.y / Screen.height,
                    (max.x - min.x) / Screen.width, (max.y - min.y) / Screen.height));
                float pulse = t < GlowIn ? Mathf.SmoothStep(0f, 1f, t / GlowIn)
                    : Mathf.SmoothStep(1f, 0f, (t - GlowIn) / GlowOut);
                glow.SetFloat("_Pulse", pulse);
                yield return null;
            }
        }
        finally
        {
            blackout.material = previous;
            Destroy(glow);
        }
        yield return new WaitForSecondsRealtime(AfterGlow);
    }

#if UNITY_EDITOR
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

    [ContextMenu("테스트: 점수 부족(F) 뉴스")]
    private void TestLowScore()
    {
        Show(3, FailReason.LowScore);
    }
#endif
}
