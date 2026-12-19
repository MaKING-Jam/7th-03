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
// 신문은 아침 신문과 같은 그림과 글자 위치를 씀. 사진은 Assets/Sprites의 FailPhoto 그림 3장만 바꾸면 됨
public static class FailNewsUIBuilder
{
    private const string PrefabPath = "Assets/Prefabs/FailNewsUI.prefab";

    [MenuItem("ADMIT ONE/실패 뉴스 화면 만들기")]
    private static void Build()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (EditorApplication.isPlaying || scene.name != "Main")
        {
            EditorUtility.DisplayDialog("실패 뉴스 화면", "Play를 끄고 Scenes/Main 씬을 연 다음 다시 눌러 주세요.", "확인");
            return;
        }

        Sprite paper = B.LoadSprite(B.PaperPath);
        Sprite background = B.LoadSprite("Assets/Sprites/BackStageScene_Background.png");
        if (!B.LoadFonts() || paper == null)
        {
            EditorUtility.DisplayDialog("실패 뉴스 화면", "송명, 고운바탕 폰트 또는 Sprites/newspaper.png를 찾을 수 없어요.", "확인");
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
            back.color = new Color(0.2f, 0.17f, 0.17f); // 신문만 보이게 아주 어둡게
        }
        B.Stretch(back.rectTransform);

        Transform sheet = B.BuildPaper(back.transform, paper, view, 960f);
        view.FindProperty("guideTitleText").objectReferenceValue = sheet.Find("GuideTitle").GetComponent<TMP_Text>();

        // 사진 칸. 칸보다 큰 사진은 잘려서 보임
        Image frame = B.CreatePaperImage("PhotoFrame", sheet, 42f, 344f, 796f, 368f);
        frame.gameObject.AddComponent<Mask>().showMaskGraphic = false;
        Image photo = B.CreateImage("Photo", frame.transform, new Color(1f, 1f, 1f, 0.94f), 0f, 0f, 100f, 100f);
        photo.rectTransform.anchorMin = photo.rectTransform.anchorMax = photo.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        photo.rectTransform.anchoredPosition = Vector2.zero;

        view.FindProperty("photo").objectReferenceValue = photo;
        view.FindProperty("monsterAdmittedPhoto").objectReferenceValue = B.LoadSprite("Assets/Sprites/FailPhoto_Monster.png");
        view.FindProperty("noAudiencePhoto").objectReferenceValue = B.LoadSprite("Assets/Sprites/FailPhoto_NoAudience.png");
        view.FindProperty("noPerformerPhoto").objectReferenceValue = B.LoadSprite("Assets/Sprites/FailPhoto_NoPerformer.png");
        view.FindProperty("nextButton").objectReferenceValue = T.CreateArtButton("NextButton", back.transform, "결과 보기", "button_cream", 75f, T.Wine, 1610f, 960f, 270f, 82f, 34f);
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
}
