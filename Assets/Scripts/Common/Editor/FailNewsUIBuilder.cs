using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using B = NewspaperUIBuilder;
using T = TutorialUIBuilder;

// 메뉴 ADMIT ONE > 실패 뉴스 화면 만들기
// 사진은 Assets/Sprites의 FailPhoto 그림 3장만 바꾸면 됨
public static class FailNewsUIBuilder
{
    private const string PrefabPath = "Assets/Prefabs/FailNewsUI.prefab";
    private const string PaperPath = "Assets/Sprites/newspaper_dark.png"; // 검게 그을린 신문. 마스터 그림도 들어 있음
    private static readonly Color Light = new Color32(222, 208, 192, 255);
    private static readonly Color Blood = new Color32(206, 40, 38, 255);

    [MenuItem("ADMIT ONE/실패 뉴스 화면 만들기")]
    private static void Build()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (EditorApplication.isPlaying || scene.name != "Main")
        {
            EditorUtility.DisplayDialog("실패 뉴스 화면", "Play를 끄고 Scenes/Main 씬을 연 다음 다시 눌러 주세요.", "확인");
            return;
        }

        Sprite paper = B.LoadSprite(PaperPath);
        Sprite background = B.LoadSprite(B.BackgroundPath);
        if (!B.LoadFonts() || paper == null)
        {
            EditorUtility.DisplayDialog("실패 뉴스 화면", "송명, 고운바탕 폰트 또는 Sprites/newspaper_dark.png를 찾을 수 없어요.", "확인");
            return;
        }

        FailNewsView[] oldViews = Object.FindObjectsOfType<FailNewsView>(true);
        bool hasOldPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) != null;
        if (oldViews.Length > 0 || hasOldPrefab)
        {
            if (!EditorUtility.DisplayDialog("실패 뉴스 화면", "이미 만든 화면이 있어요. 지우고 새로 만들까요? 직접 고친 내용은 사라져요.", "새로 만들기", "취소")) return;
            foreach (FailNewsView oldView in oldViews) Object.DestroyImmediate(oldView.gameObject);
            if (hasOldPrefab) AssetDatabase.DeleteAsset(PrefabPath);
        }

        GameObject root = B.CreateCanvas("FailNewsUI", 11); // 신문보다 위, 결과 화면보다 아래
        var view = new SerializedObject(root.AddComponent<FailNewsView>());
        Image back = B.CreateImage("Panel", root.transform, B.Back, 0f, 0f, 1920f, 1080f);
        if (background != null)
        {
            back.sprite = background;
            back.color = new Color(0.42f, 0.22f, 0.22f); // 배드엔딩은 배경도 어둡고 붉게
        }
        B.Stretch(back.rectTransform);

        Image sheetImage = B.CreateImage("Paper", back.transform, Color.white, 0f, 0f, 1920f, 1080f);
        sheetImage.sprite = paper;
        RectTransform rect = sheetImage.rectTransform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.localScale = Vector3.one * NewspaperView.PaperScale;
        Transform sheet = sheetImage.transform;

        B.CreateText("Title", sheet, B.title, "한밤의 전령", 104f, Light, 60f, 28f, 1800f, 124f, TextAlignmentOptions.Center);
        Set(view, "dayText", B.CreateText("DayText", sheet, B.title, "18XX년 10월 13일", 32f, Light, 64f, 164f, 500f, 46f, TextAlignmentOptions.Left));
        Set(view, "headlineText", B.CreateText("HeadlineText", sheet, B.title, "기사 제목", 62f, Blood, 60f, 230f, 1160f, 98f, TextAlignmentOptions.Left));
        Set(view, "articleText", B.CreateText("ArticleText", sheet, B.body, "기사 내용", 36f, Light, 64f, 868f, 1156f, 165f, TextAlignmentOptions.TopLeft));
        B.CreateText("MasterTitle", sheet, B.title, "마스터의 한마디", 48f, Blood, 1290f, 256f, 552f, 68f, TextAlignmentOptions.Center);
        Set(view, "masterText", B.CreateText("MasterText", sheet, B.title, "마스터의 한마디", 36f, Light, 1296f, 338f, 540f, 235f, TextAlignmentOptions.Top));

        // 사진 칸. 칸보다 큰 사진은 잘려서 보임
        Image frame = B.CreateImage("PhotoFrame", sheet, Color.white, 60f, 342f, 1158f, 510f);
        frame.gameObject.AddComponent<Mask>().showMaskGraphic = false;
        Image photo = B.CreateImage("Photo", frame.transform, Color.white, 0f, 0f, 100f, 100f);
        photo.rectTransform.anchorMin = photo.rectTransform.anchorMax = photo.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        photo.rectTransform.anchoredPosition = Vector2.zero;

        Set(view, "photo", photo);
        Set(view, "monsterAdmittedPhoto", B.LoadSprite("Assets/Sprites/FailPhoto_Monster.png"));
        Set(view, "noAudiencePhoto", B.LoadSprite("Assets/Sprites/FailPhoto_NoAudience.png"));
        Set(view, "noPerformerPhoto", B.LoadSprite("Assets/Sprites/FailPhoto_NoPerformer.png"));
        Set(view, "titleButton", T.CreateArtButton("TitleButton", sheet, "처음으로", "button_red", 60f, B.Cream, 1416f, 915f, 300f, 102f, 38f));
        view.FindProperty("panel").objectReferenceValue = back.gameObject;
        view.ApplyModifiedPropertiesWithoutUndo();
        back.gameObject.SetActive(false);

        PrefabUtility.SaveAsPrefabAssetAndConnect(root, PrefabPath, InteractionMode.AutomatedAction);
        if (Object.FindObjectOfType<EventSystem>() == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        Selection.activeGameObject = root;
        Debug.Log("실패 뉴스 화면을 만들었어요. Command + S로 씬을 저장해 주세요.");
    }

    private static void Set(SerializedObject view, string field, Object value)
    {
        view.FindProperty(field).objectReferenceValue = value;
    }
}
