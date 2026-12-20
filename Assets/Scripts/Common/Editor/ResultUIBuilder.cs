using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using B = NewspaperUIBuilder;
using T = TutorialUIBuilder;

// 메뉴 ADMIT ONE > 결과 화면 만들기
// 결과 화면 프리팹을 만들고 Main 씬에 올림. 글자 위치는 ResultScene_Background의 두 종이에 맞춤
public static class ResultUIBuilder
{
    private const string PrefabPath = "Assets/Prefabs/ResultUI.prefab";
    private const string BackgroundPath = "Assets/Sprites/ResultScene_Background.png";

    private static readonly Color Ink = new Color32(40, 12, 10, 255);

    [MenuItem("ADMIT ONE/결과 화면 만들기")]
    private static void Build()
    {
        Scene scene = SceneManager.GetActiveScene();
        GameSession session = Object.FindObjectOfType<GameSession>();
        if (EditorApplication.isPlaying || scene.name != "Main" || session == null)
        {
            EditorUtility.DisplayDialog("결과 화면", "Play를 끄고 GameSession이 있는 Scenes/Main 씬을 연 다음 다시 눌러 주세요.", "확인");
            return;
        }

        Sprite background = B.LoadSprite(BackgroundPath);
        if (!B.LoadFonts() || background == null)
        {
            EditorUtility.DisplayDialog("결과 화면", "송명, 고운바탕 폰트 또는 ResultScene_Background 그림을 찾을 수 없어요.", "확인");
            return;
        }

        ResultView[] oldViews = Object.FindObjectsOfType<ResultView>(true);
        bool hasOldPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) != null;
        if (oldViews.Length > 0 || hasOldPrefab)
        {
            if (!EditorUtility.DisplayDialog("결과 화면", "이미 만든 화면이 있어요. 지우고 새로 만들까요? 직접 고친 내용은 사라져요.", "새로 만들기", "취소")) return;
            foreach (ResultView oldView in oldViews) Object.DestroyImmediate(oldView.gameObject);
            if (hasOldPrefab) AssetDatabase.DeleteAsset(PrefabPath);
        }

        GameObject root = B.CreateCanvas("ResultUI", 12); // 다른 모든 화면보다 위
        var view = new SerializedObject(root.AddComponent<ResultView>());
        Image back = B.CreateImage("Panel", root.transform, Color.white, 0f, 0f, 1920f, 1080f);
        back.sprite = background;
        B.Stretch(back.rectTransform);

        BuildSettlement(back.transform, view);
        BuildGrade(back.transform, view);
        view.FindProperty("panel").objectReferenceValue = back.gameObject;
        view.ApplyModifiedPropertiesWithoutUndo();
        back.gameObject.SetActive(false);

        PrefabUtility.SaveAsPrefabAssetAndConnect(root, PrefabPath, InteractionMode.AutomatedAction);
        if (Object.FindObjectOfType<EventSystem>() == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        Selection.activeGameObject = root;
        Debug.Log("결과 화면을 만들었어요. Command + S로 씬을 저장해 주세요.");
    }

    // 왼쪽 종이. 날짜별 박수와 3일 동안의 합계
    private static void BuildSettlement(Transform p, SerializedObject view)
    {
        B.CreateText("Title", p, B.title, "공연 정산서", 54f, T.Wine, 200f, 160f, 600f, 70f, TextAlignmentOptions.Center);
        B.CreateImage("TitleLine", p, T.Wine, 215f, 240f, 570f, 3f);

        B.CreateText("DayHeader", p, B.title, "날짜", 26f, T.Wine, 225f, 256f, 160f, 40f, TextAlignmentOptions.Left);
        B.CreateText("PerformerHeader", p, B.title, "무대에 오른 단원", 26f, T.Wine, 375f, 256f, 250f, 40f, TextAlignmentOptions.Center);
        B.CreateText("ApplauseHeader", p, B.title, "박수", 26f, T.Wine, 615f, 256f, 160f, 40f, TextAlignmentOptions.Right);

        SerializedProperty rows = view.FindProperty("dayRows");
        rows.arraySize = GameFlow.LastDay;
        for (int i = 0; i < GameFlow.LastDay; i++)
        {
            float y = 304f + 50f * i;
            SerializedProperty row = rows.GetArrayElementAtIndex(i);
            row.FindPropertyRelative("dayText").objectReferenceValue = B.CreateText($"Day{i + 1}", p, B.title, $"제{i + 1}일", 32f, Ink, 225f, y, 160f, 46f, TextAlignmentOptions.Left);
            row.FindPropertyRelative("performerText").objectReferenceValue = B.CreateText($"Performer{i + 1}", p, B.title, "이름", 32f, Ink, 375f, y, 250f, 46f, TextAlignmentOptions.Center);
            row.FindPropertyRelative("applauseText").objectReferenceValue = B.CreateText($"Applause{i + 1}", p, B.title, "0", 32f, Ink, 615f, y, 160f, 46f, TextAlignmentOptions.Right);
        }
        B.CreateImage("MiddleLine", p, T.Wine, 215f, 466f, 570f, 2f);

        AddRow(p, view, "capturedText", "포획한 괴물", 482f);
        AddRow(p, view, "wrongCaptureText", "잘못 포획한 손님", 534f);
        AddRow(p, view, "wrongAdmitText", "잘못 입장시킨 괴물", 586f);
        AddRow(p, view, "wrongRejectText", "잘못 입장을 거부한 손님", 638f);
        AddRow(p, view, "leftText", "떠난 손님", 690f);
        B.CreateImage("BottomLine", p, T.Wine, 215f, 756f, 570f, 3f);

        B.CreateText("TotalLabel", p, B.title, "총 점수", 46f, T.Wine, 225f, 778f, 260f, 90f, TextAlignmentOptions.Left);
        view.FindProperty("totalText").objectReferenceValue = B.CreateText("TotalText", p, B.title, "0", 72f, T.Wine, 485f, 778f, 290f, 90f, TextAlignmentOptions.Right);
    }

    private static void AddRow(Transform p, SerializedObject view, string field, string label, float y)
    {
        B.CreateText(field + "Label", p, B.title, label, 30f, Ink, 225f, y, 350f, 46f, TextAlignmentOptions.Left);
        view.FindProperty(field).objectReferenceValue = B.CreateText(field, p, B.title, "0", 30f, Ink, 575f, y, 200f, 46f, TextAlignmentOptions.Right);
    }

    // 오른쪽 클립보드. 등급, 마스터의 한마디, 버튼
    private static void BuildGrade(Transform p, SerializedObject view)
    {
        view.FindProperty("gradeLabel").objectReferenceValue = B.CreateText("GradeLabel", p, B.title, "최종 등급", 40f, T.Wine, 1196f, 222f, 500f, 60f, TextAlignmentOptions.Center);
        view.FindProperty("gradeText").objectReferenceValue = B.CreateText("GradeText", p, B.title, "S", 260f, T.Wine, 1196f, 272f, 500f, 300f, TextAlignmentOptions.Center);
        view.FindProperty("commentText").objectReferenceValue = B.CreateText("CommentText", p, B.title, "마스터의 한마디", 30f, Ink, 1210f, 576f, 472f, 110f, TextAlignmentOptions.Center);
        B.CreateText("CommentName", p, B.title, "- 마스터 -", 26f, T.Wine, 1210f, 688f, 472f, 40f, TextAlignmentOptions.Center);

        var group = new GameObject("Buttons", typeof(RectTransform));
        group.transform.SetParent(p, false);
        B.Stretch((RectTransform)group.transform);
        Button save = T.CreateArtButton("SaveButton", group.transform, "결과 이미지 저장", "button_red", 60f, B.Cream, 1246f, 752f, 400f, 82f, 32f);
        Button restart = T.CreateArtButton("RestartButton", group.transform, "처음부터 다시", "button_red", 60f, B.Cream, 1246f, 752f, 400f, 82f, 32f); // 저장 버튼과 같은 자리
        Button title = T.CreateArtButton("TitleButton", group.transform, "타이틀로", "button_cream", 75f, T.Wine, 1246f, 848f, 400f, 82f, 32f);

        view.FindProperty("buttonGroup").objectReferenceValue = group;
        view.FindProperty("saveButton").objectReferenceValue = save;
        view.FindProperty("restartButton").objectReferenceValue = restart;
        view.FindProperty("titleButton").objectReferenceValue = title;
    }
}
