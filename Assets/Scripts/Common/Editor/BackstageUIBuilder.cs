using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using B = NewspaperUIBuilder;
using T = TutorialUIBuilder;

// 메뉴 ADMIT ONE > 백스테이지 화면 만들기
// 백스테이지 화면 프리팹을 만들고 Main 씬에 올림. 괴물과 마스터 그림은 SpriteCatalog에 등록함
// 스탠딩 그림이 새로 나오면 Resources/GuestData/SpriteCatalog에서 그림만 바꾸면 됨
public static class BackstageUIBuilder
{
    private const string PrefabPath = "Assets/Prefabs/BackstageUI.prefab";
    private const string CatalogPath = "Assets/Resources/GuestData/SpriteCatalog.asset";
    private const string BackgroundPath = "Assets/Sprites/BackStageScene_Background.png";
    private const int CardCount = 3;
    private const float CardWidth = 456f;
    private const float CardHeight = 760f;

    [MenuItem("ADMIT ONE/백스테이지 화면 만들기")]
    private static void Build()
    {
        Scene scene = SceneManager.GetActiveScene();
        GameSession session = Object.FindObjectOfType<GameSession>();
        if (EditorApplication.isPlaying || scene.name != "Main" || session == null)
        {
            EditorUtility.DisplayDialog("백스테이지 화면", "Play를 끄고 GameSession이 있는 Scenes/Main 씬을 연 다음 다시 눌러 주세요.", "확인");
            return;
        }

        Sprite background = B.LoadSprite(BackgroundPath);
        if (!B.LoadFonts() || background == null || B.LoadUI("card_frame") == null || B.LoadUI("card_window") == null || B.LoadUI("card_glow") == null)
        {
            EditorUtility.DisplayDialog("백스테이지 화면", "송명, 고운바탕 폰트 또는 BackStageScene_Background, UI/card 그림을 찾을 수 없어요.", "확인");
            return;
        }

        BackstageView[] oldViews = Object.FindObjectsOfType<BackstageView>(true);
        bool hasOldPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) != null;
        if (oldViews.Length > 0 || hasOldPrefab)
        {
            if (!EditorUtility.DisplayDialog("백스테이지 화면", "이미 만든 화면이 있어요. 지우고 새로 만들까요? 직접 고친 내용은 사라져요.", "새로 만들기", "취소")) return;
            foreach (BackstageView oldView in oldViews) Object.DestroyImmediate(oldView.gameObject);
            if (hasOldPrefab) AssetDatabase.DeleteAsset(PrefabPath);
        }

        GameObject root = B.CreateCanvas("BackstageUI", 6); // 심사 화면보다 위, 신문보다 아래
        var view = new SerializedObject(root.AddComponent<BackstageView>());
        Image back = B.CreateImage("Panel", root.transform, new Color(0.5f, 0.5f, 0.5f), 0f, 0f, 1920f, 1080f); // 카드가 돋보이게 어둡게
        back.sprite = background;
        B.Stretch(back.rectTransform);
        Transform p = back.transform;

        SerializedProperty cards = view.FindProperty("cards");
        cards.arraySize = CardCount;
        for (int i = 0; i < CardCount; i++) BuildCard(p, i, cards.GetArrayElementAtIndex(i));

        Image banner = B.CreateImage("MessagePlate", p, Color.white, 560f, 30f, 800f, 64f);
        B.SetArt(banner, B.LoadUI("question_bar", 100f));
        banner.raycastTarget = false;
        TMP_Text message = B.CreateText("MessageText", banner.transform, B.title, "안내", 30f, T.Wine, 70f, 0f, 660f, 64f, TextAlignmentOptions.Center);
        Button confirm = T.CreateArtButton("ConfirmButton", p, "공연 올리기", "button_purple", 60f, B.Cream, 740f, 950f, 440f, 92f, 38f);
        Button news = T.CreateArtButton("NewsButton", p, "신문 보기", "button_cream", 75f, T.Wine, 1690f, 18f, 206f, 62f, 27f);

        view.FindProperty("panel").objectReferenceValue = back.gameObject;
        view.FindProperty("newsButton").objectReferenceValue = news;
        view.FindProperty("confirmButton").objectReferenceValue = confirm;
        view.FindProperty("messageText").objectReferenceValue = message;
        view.ApplyModifiedPropertiesWithoutUndo();
        back.gameObject.SetActive(false);

        PrefabUtility.SaveAsPrefabAssetAndConnect(root, PrefabPath, InteractionMode.AutomatedAction);
        RegisterSprites();

        if (session.GetComponent<Backstage>() == null) session.gameObject.AddComponent<Backstage>();
        if (Object.FindObjectOfType<EventSystem>() == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        Selection.activeGameObject = session.gameObject;
        Debug.Log("백스테이지 화면을 만들었어요. Command + S로 씬을 저장해 주세요.");
    }

    // 괴물 한 명의 카드. 좌우 위치와 그림 크기는 화면이 열릴 때 정해짐
    private static void BuildCard(Transform p, int index, SerializedProperty card)
    {
        var root = new GameObject($"Card{index + 1}", typeof(RectTransform));
        root.transform.SetParent(p, false);
        var rect = (RectTransform)root.transform;
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
        rect.sizeDelta = new Vector2(CardWidth, CardHeight);
        rect.anchoredPosition = new Vector2(560f * (index - 1), -510f);

        // 빛 그림은 카드보다 조금 큼
        Image glow = B.CreateImage("Glow", rect, Color.white, 0f, 0f, 590f, 894f);
        glow.sprite = B.LoadUI("card_glow");
        glow.raycastTarget = false;
        glow.rectTransform.anchorMin = glow.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        glow.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        glow.rectTransform.anchoredPosition = Vector2.zero;

        Image frame = B.CreateImage("Frame", rect, Color.white, 0f, 0f, CardWidth, CardHeight);
        frame.sprite = B.LoadUI("card_frame");

        // 카드의 아치 창 모양대로 괴물 그림을 자름
        Image window = B.CreateImage("Window", rect, Color.white, 0f, 0f, CardWidth, CardHeight);
        window.sprite = B.LoadUI("card_window");
        window.raycastTarget = false;
        window.gameObject.AddComponent<Mask>().showMaskGraphic = false;
        Image portrait = B.CreateImage("Portrait", window.transform, Color.white, 0f, 0f, 313f, 470f);
        portrait.raycastTarget = false;
        // 그림 아래쪽을 창 바닥에 붙임
        portrait.rectTransform.anchorMin = portrait.rectTransform.anchorMax = new Vector2(0.5f, 0f);
        portrait.rectTransform.pivot = new Vector2(0.5f, 0f);
        portrait.rectTransform.anchoredPosition = new Vector2(0f, 196f);

        TMP_Text nameText = B.CreateText("NameText", rect, B.title, "이름", 38f, T.Wine, 60f, 581f, 336f, 50f, TextAlignmentOptions.Center);
        TMP_Text lineText = B.CreateText("LineText", rect, B.title, "대사", 24f, T.Wine, 58f, 630f, 340f, 68f, TextAlignmentOptions.Center);

        card.FindPropertyRelative("root").objectReferenceValue = rect;
        card.FindPropertyRelative("button").objectReferenceValue = T.AddButton(frame);
        card.FindPropertyRelative("glow").objectReferenceValue = glow;
        card.FindPropertyRelative("frame").objectReferenceValue = frame;
        card.FindPropertyRelative("portrait").objectReferenceValue = portrait;
        card.FindPropertyRelative("nameText").objectReferenceValue = nameText;
        card.FindPropertyRelative("lineText").objectReferenceValue = lineText;
    }

    // 이미 등록된 그림은 바꾸지 않음
    private static void RegisterSprites()
    {
        var catalog = AssetDatabase.LoadAssetAtPath<SpriteCatalog>(CatalogPath);
        if (catalog == null)
        {
            Debug.LogError($"SpriteCatalog를 찾을 수 없음: {CatalogPath}");
            return;
        }

        var serialized = new SerializedObject(catalog);
        SerializedProperty entries = serialized.FindProperty("entries");
        Register(entries, "TRUE_HARRY", "Monster_Harry");
        Register(entries, "TRUE_PENESIA", "Monster_Penesia");
        Register(entries, "TRUE_FLINT", "Monster_Flint");
        Register(entries, "MASTER_HUMAN", "Master_Human");
        Register(entries, "MASTER_MONSTER", "Master_Monster");
        serialized.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(catalog);
    }

    private static void Register(SerializedProperty entries, string id, string fileName)
    {
        SerializedProperty entry = null;
        for (int i = 0; i < entries.arraySize; i++)
            if (entries.GetArrayElementAtIndex(i).FindPropertyRelative("id").stringValue == id) entry = entries.GetArrayElementAtIndex(i);

        if (entry == null)
        {
            entries.arraySize++;
            entry = entries.GetArrayElementAtIndex(entries.arraySize - 1);
            entry.FindPropertyRelative("id").stringValue = id;
            entry.FindPropertyRelative("sprite").objectReferenceValue = null;
        }

        SerializedProperty sprite = entry.FindPropertyRelative("sprite");
        if (sprite.objectReferenceValue == null) sprite.objectReferenceValue = B.LoadSprite($"Assets/Sprites/{fileName}.png");
    }
}
