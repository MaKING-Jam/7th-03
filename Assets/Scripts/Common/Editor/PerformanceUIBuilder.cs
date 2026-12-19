using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using B = NewspaperUIBuilder;

// 메뉴 ADMIT ONE > 공연 화면 만들기
// 괴물마다 Assets/Sprites에 Act_이름_1, Act_이름_2 그림이 둘 다 있으면 공연에 등록함
// 메뉴 ADMIT ONE > 공연에 박수와 조명 넣기: 프리팹만 고치므로 씬을 저장하지 않아도 됨
public static class PerformanceUIBuilder
{
    private const string PrefabPath = "Assets/Prefabs/PerformanceUI.prefab";
    private const string BackgroundPath = "Assets/Sprites/StageScene_Background.png";
    private static readonly string[] MonsterNames = { "Penesia", "Flint", "Harry", "Margo", "Jack", "Rosalin" };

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
        BuildApplauseAndLight(view, back.transform);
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

    [MenuItem("ADMIT ONE/공연에 박수와 조명 넣기")]
    private static void AddApplauseAndLight()
    {
        if (EditorApplication.isPlaying || AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) == null)
        {
            EditorUtility.DisplayDialog("공연 박수와 조명", "Play를 끄고, 공연 화면(Prefabs/PerformanceUI)이 있는지 확인해 주세요.", "확인");
            return;
        }

        GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath);
        Transform panel = root.transform.Find("Panel");
        foreach (string oldName in new[] { "Applause", "Spotlight" })
        {
            Transform old = panel.Find(oldName);
            if (old != null) Object.DestroyImmediate(old.gameObject);
        }

        var view = new SerializedObject(root.GetComponent<PerformanceView>());
        if (BuildApplauseAndLight(view, panel))
        {
            view.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Debug.Log("공연에 박수와 조명을 넣었어요. 씬은 저장하지 않아도 돼요.");
        }
        PrefabUtility.UnloadPrefabContents(root);
    }

    private static bool BuildApplauseAndLight(SerializedObject view, Transform panel)
    {
        Applause applause = CreateApplause(panel, panel.Find("Blackout"));
        Image spotlight = CreateSpotlight(panel);
        if (applause == null || spotlight == null) return false;

        view.FindProperty("applause").objectReferenceValue = applause;
        view.FindProperty("spotlight").objectReferenceValue = spotlight;
        SerializedProperty spots = view.FindProperty("spots");
        spots.arraySize = 0;
        AddSpot(spots, "Act_Penesia_1", 700f);
        AddSpot(spots, "Act_Penesia_2", 1385f);
        AddSpot(spots, "Act_Flint_1", 1290f);
        AddSpot(spots, "Act_Flint_2", 1290f);
        AddSpot(spots, "Act_Harry_1", 950f);
        AddSpot(spots, "Act_Harry_2", 955f);
        AddSpot(spots, "Act_Margo_1", 1140f);
        AddSpot(spots, "Act_Margo_2", 850f);
        AddSpot(spots, "Act_Jack_1", 1080f);
        AddSpot(spots, "Act_Jack_2", 990f);
        AddSpot(spots, "Act_Rosalin_1", 960f);
        AddSpot(spots, "Act_Rosalin_2", 960f);
        return true;
    }

    // 무대 배경만 어둡게 덮고 공연 그림은 그대로 둠. 화면 너비의 두 배라 좌우로 움직여도 화면을 다 덮음
    private static Image CreateSpotlight(Transform panel)
    {
        Sprite sprite = B.LoadSprite("Assets/Sprites/StageSpotlight.png");
        if (sprite == null)
        {
            Debug.LogError("조명 그림을 찾을 수 없음: Assets/Sprites/StageSpotlight.png");
            return null;
        }

        Image image = B.CreateImage("Spotlight", panel, Color.white, 0f, 0f, 3840f, 1080f);
        image.sprite = sprite;
        image.raycastTarget = false;
        RectTransform rect = image.rectTransform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.SetAsFirstSibling(); // 공연 그림보다 뒤
        return image;
    }

    private static void AddSpot(SerializedProperty spots, string actName, float x)
    {
        Sprite act = B.LoadSprite($"Assets/Sprites/{actName}.png");
        if (act == null) return;

        spots.arraySize++;
        SerializedProperty entry = spots.GetArrayElementAtIndex(spots.arraySize - 1);
        entry.FindPropertyRelative("act").objectReferenceValue = act;
        entry.FindPropertyRelative("x").floatValue = x;
    }

    // 손은 화면 아래에 붙이고 소매 끝은 화면 밖으로 내림. 무대 가운데가 보이게 안쪽일수록 작게 놓음
    private static Applause CreateApplause(Transform panel, Transform blackout)
    {
        var go = new GameObject("Applause", typeof(RectTransform));
        go.transform.SetParent(panel, false);
        B.Stretch((RectTransform)go.transform);
        go.transform.SetSiblingIndex(blackout.GetSiblingIndex()); // 검은 막보다 뒤, 공연 그림보다 앞

        var applause = new SerializedObject(go.AddComponent<Applause>());
        SerializedProperty hands = applause.FindProperty("hands");
        // 가로 위치, 크기, 나오는 때(초), 좌우 뒤집기
        bool isComplete = AddHands(hands, go.transform, -760f, 400f, 1.5f, false)
            && AddHands(hands, go.transform, 760f, 400f, 2.1f, true)
            && AddHands(hands, go.transform, 470f, 320f, 3.3f, false)
            && AddHands(hands, go.transform, -470f, 320f, 3.8f, false)
            && AddHands(hands, go.transform, -195f, 260f, 4.9f, true)
            && AddHands(hands, go.transform, 195f, 260f, 5.4f, true);
        if (!isComplete)
        {
            Debug.LogError("박수 그림을 찾을 수 없음: Assets/Sprites/Clap_White_1, 3, 4");
            Object.DestroyImmediate(go);
            return null;
        }
        applause.ApplyModifiedPropertiesWithoutUndo();
        return (Applause)applause.targetObject;
    }

    private static bool AddHands(SerializedProperty hands, Transform parent, float x, float width, float appearSeconds, bool isFlipped)
    {
        Sprite open = B.LoadSprite("Assets/Sprites/Clap_White_1.png");
        Sprite closed = B.LoadSprite("Assets/Sprites/Clap_White_3.png");
        Sprite near = B.LoadSprite("Assets/Sprites/Clap_White_4.png");
        if (open == null || closed == null || near == null) return false;

        float height = width * open.rect.height / open.rect.width;
        Image image = B.CreateImage($"Hands{hands.arraySize + 1}", parent, Color.white, 0f, 0f, width, height);
        image.sprite = open;
        image.raycastTarget = false;
        RectTransform rect = image.rectTransform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0f);
        rect.anchoredPosition = new Vector2(x, height * -0.22f);
        rect.localScale = new Vector3(isFlipped ? -1f : 1f, 1f, 1f);

        hands.arraySize++;
        SerializedProperty entry = hands.GetArrayElementAtIndex(hands.arraySize - 1);
        entry.FindPropertyRelative("image").objectReferenceValue = image;
        entry.FindPropertyRelative("open").objectReferenceValue = open;
        entry.FindPropertyRelative("near").objectReferenceValue = near;
        entry.FindPropertyRelative("closed").objectReferenceValue = closed;
        entry.FindPropertyRelative("appearSeconds").floatValue = appearSeconds;
        return true;
    }

    private static Image CreateFullImage(string name, Transform parent, Color color)
    {
        Image image = B.CreateImage(name, parent, color, 0f, 0f, 1920f, 1080f);
        B.Stretch(image.rectTransform);
        return image;
    }
}
