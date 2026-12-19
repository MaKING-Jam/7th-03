using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using B = NewspaperUIBuilder;

// 메뉴 ADMIT ONE > 공연 화면 만들기
// 괴물마다 Assets/Sprites에 Act_이름_1, Act_이름_2 그림이 둘 다 있으면 공연에 등록함
public static class PerformanceUIBuilder
{
    private const string PrefabPath = "Assets/Prefabs/PerformanceUI.prefab";
    private const string BackgroundPath = "Assets/Sprites/StageScene_Background.png";
    private static readonly string[] MonsterNames = { "Penesia", "Flint", "Harry" };

    [MenuItem("ADMIT ONE/공연 화면 만들기")]
    private static void Build()
    {
        Scene scene = SceneManager.GetActiveScene();
        GameSession session = Object.FindObjectOfType<GameSession>();
        if (EditorApplication.isPlaying || scene.name != "Main" || session == null)
        {
            EditorUtility.DisplayDialog("공연 화면", "Play를 끄고 GameSession이 있는 Scenes/Main 씬을 연 다음 다시 눌러 주세요.", "확인");
            return;
        }

        Sprite background = B.LoadSprite(BackgroundPath);
        if (background == null)
        {
            EditorUtility.DisplayDialog("공연 화면", "Sprites/StageScene_Background.png를 찾을 수 없어요.", "확인");
            return;
        }

        PerformanceView[] oldViews = Object.FindObjectsOfType<PerformanceView>(true);
        bool hasOldPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) != null;
        if (oldViews.Length > 0 || hasOldPrefab)
        {
            if (!EditorUtility.DisplayDialog("공연 화면", "이미 만든 화면이 있어요. 지우고 새로 만들까요? 직접 고친 내용은 사라져요.", "새로 만들기", "취소")) return;
            foreach (PerformanceView oldView in oldViews) Object.DestroyImmediate(oldView.gameObject);
            if (hasOldPrefab) AssetDatabase.DeleteAsset(PrefabPath);
        }

        GameObject root = B.CreateCanvas("PerformanceUI", 7); // 백스테이지보다 위, 신문보다 아래
        var view = new SerializedObject(root.AddComponent<PerformanceView>());
        Image back = CreateFullImage("Panel", root.transform, Color.white);
        back.sprite = background;

        // 공연 그림은 화면 전체 크기로 그려져 있어서 위치를 따로 맞추지 않음
        Image act = CreateFullImage("Act", back.transform, Color.white);
        act.raycastTarget = false;
        Image blackout = CreateFullImage("Blackout", back.transform, Color.clear);

        SerializedProperty acts = view.FindProperty("acts");
        acts.arraySize = 0;
        foreach (string monsterName in MonsterNames)
        {
            Sprite first = B.LoadSprite($"Assets/Sprites/Act_{monsterName}_1.png");
            Sprite second = B.LoadSprite($"Assets/Sprites/Act_{monsterName}_2.png");
            if (first == null || second == null) continue;

            acts.arraySize++;
            SerializedProperty entry = acts.GetArrayElementAtIndex(acts.arraySize - 1);
            entry.FindPropertyRelative("monsterId").stringValue = "M_" + monsterName.ToUpperInvariant();
            entry.FindPropertyRelative("first").objectReferenceValue = first;
            entry.FindPropertyRelative("second").objectReferenceValue = second;
            act.sprite = act.sprite == null ? first : act.sprite;
        }

        view.FindProperty("panel").objectReferenceValue = back.gameObject;
        view.FindProperty("actImage").objectReferenceValue = act;
        view.FindProperty("blackout").objectReferenceValue = blackout;
        view.ApplyModifiedPropertiesWithoutUndo();
        back.gameObject.SetActive(false);
        PrefabUtility.SaveAsPrefabAssetAndConnect(root, PrefabPath, InteractionMode.AutomatedAction);

        // 이제 공연 화면이 있으므로 건너뛰지 않음
        var serializedSession = new SerializedObject(session);
        serializedSession.FindProperty("skipPerformance").boolValue = false;
        serializedSession.ApplyModifiedProperties();

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        Selection.activeGameObject = root;
        Debug.Log($"공연 화면을 만들었어요. 등록된 공연 {acts.arraySize}개. Command + S로 씬을 저장해 주세요.");
    }

    private static Image CreateFullImage(string name, Transform parent, Color color)
    {
        Image image = B.CreateImage(name, parent, color, 0f, 0f, 1920f, 1080f);
        B.Stretch(image.rectTransform);
        return image;
    }
}
