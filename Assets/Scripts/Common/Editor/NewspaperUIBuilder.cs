using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 메뉴 ADMIT ONE > 신문 화면 만들기
// 신문 화면 프리팹을 만들고 Main 씬에 올림. 위치와 크기는 1920x1080 화면 기준
public static class NewspaperUIBuilder
{
    private const string PrefabPath = "Assets/Prefabs/NewspaperUI.prefab";
    internal const string PaperPath = "Assets/Sprites/newspaper.png";
    private const string FoldedPath = "Assets/Sprites/newspaper_folded.png";
    private const string BodyFontPath = "Assets/Fonts/GowunBatang-Regular"; // 본문: 고운바탕
    private const string TitleFontPath = "Assets/Fonts/SongMyung-Regular";  // 제목: 송명

    // 신문 그림의 원래 크기와 화면에 보여 줄 배율
    private const float PaperWidth = 1352f;
    private const float PaperHeight = 1103f;
    private const float PaperScale = 0.852f;

    private static readonly Color Wine = new Color32(60, 9, 10, 255);
    internal static readonly Color Cream = new Color32(248, 209, 165, 255);
    internal static readonly Color Gold = new Color32(217, 164, 65, 255);
    private static readonly Color Muted = new Color32(176, 148, 124, 255);
    internal static readonly Color Back = new Color32(29, 17, 21, 255);
    private static readonly Color Bar = new Color32(18, 9, 11, 255);

    internal static TMP_FontAsset body;
    internal static TMP_FontAsset title;

    [MenuItem("ADMIT ONE/신문 화면 만들기")]
    private static void Build()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (EditorApplication.isPlaying || scene.name != "Main")
        {
            EditorUtility.DisplayDialog("신문 화면", "Play를 끄고 Scenes/Main 씬을 연 다음 다시 눌러 주세요.", "확인");
            return;
        }

        Sprite paperSprite = LoadSprite(PaperPath);
        if (!LoadFonts() || paperSprite == null)
        {
            EditorUtility.DisplayDialog("신문 화면", "Fonts의 송명, 고운바탕 또는 Sprites/newspaper.png를 찾을 수 없어요.", "확인");
            return;
        }

        NewspaperView[] oldViews = Object.FindObjectsOfType<NewspaperView>(true);
        bool hasOldPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) != null;
        if (oldViews.Length > 0 || hasOldPrefab)
        {
            if (!EditorUtility.DisplayDialog("신문 화면", "이미 만든 신문 화면이 있어요. 지우고 새로 만들까요? 직접 고친 내용은 사라져요.", "새로 만들기", "취소")) return;
            foreach (NewspaperView oldView in oldViews) Object.DestroyImmediate(oldView.gameObject);
            if (hasOldPrefab) AssetDatabase.DeleteAsset(PrefabPath);
        }

        GameObject root = CreateCanvas("NewspaperUI", 10); // 심사 화면보다 위
        var view = new SerializedObject(root.AddComponent<NewspaperView>());

        // 뒤 배경. 클릭이 뒤로 넘어가지 않게 막음
        Image background = CreateImage("Panel", root.transform, Back, 0f, 0f, 1920f, 1080f);
        Transform panel = background.transform;
        var panelRect = (RectTransform)panel;
        panelRect.anchorMin = Vector2.zero;
        panelRect.anchorMax = Vector2.one;
        panelRect.offsetMin = Vector2.zero;
        panelRect.offsetMax = Vector2.zero;

        BuildPaper(panel, paperSprite, view, 50f + PaperWidth * PaperScale / 2f);
        GameObject morningGroup = BuildJournal(panel, view);

        Button closeButton = CreateButton("CloseButton", panel, "매표소 열기", 1290f, 905f, 570f, 105f, 40f);
        Button reopenButton = CreateButton("ReopenButton", root.transform, "신문 보기", 0f, 0f, 180f, 48f, 26f);

        Set(view, "panel", panel.gameObject);
        Set(view, "background", background);
        Set(view, "morningGroup", morningGroup);
        Set(view, "closeButton", closeButton);
        Set(view, "closeLabel", closeButton.GetComponentInChildren<TMP_Text>());
        Set(view, "reopenButton", reopenButton);
        PutArt(root, view);
        view.ApplyModifiedPropertiesWithoutUndo();
        panel.gameObject.SetActive(false);

        PrefabUtility.SaveAsPrefabAssetAndConnect(root, PrefabPath, InteractionMode.AutomatedAction);

        // 버튼 클릭에 필요한 EventSystem이 없으면 추가
        if (Object.FindObjectOfType<EventSystem>() == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        Selection.activeGameObject = root;
        Debug.Log("신문 화면을 만들었어요. Command + S로 씬을 저장해 주세요.");
    }

    internal static bool LoadFonts()
    {
        body = LoadFont(BodyFontPath);
        title = LoadFont(TitleFontPath);
        if (body == null || title == null) return false;
        AddFallback(title, body);
        KeepKoreanWords();
        return true;
    }

    // 신문 보기 버튼을 창구 위에 눕혀 둔 신문으로 바꿈
    private static void PutFoldedNewspaper(GameObject button)
    {
        Sprite folded = LoadSprite(FoldedPath);
        if (folded == null) return;
        Place((RectTransform)button.transform, 892f, 796f, 312f, 102f);
        var image = button.GetComponent<Image>();
        image.sprite = folded;
        image.color = Color.white;
        image.preserveAspect = true;
        Transform label = button.transform.Find("Label");
        if (label != null) Object.DestroyImmediate(label.gameObject);
    }

    // 버튼 그림을 넣고, 영업 중에 쓰는 X 버튼을 추가
    private static void PutArt(GameObject root, SerializedObject view)
    {
        Transform reopen = root.transform.Find("ReopenButton");
        if (reopen != null) PutFoldedNewspaper(reopen.gameObject);

        Transform close = root.transform.Find("Panel/CloseButton");
        if (close != null) SetArt(close.GetComponent<Image>(), LoadUI("button_cream", 75f));

        Transform panel = root.transform.Find("Panel");
        Sprite x = LoadUI("button_close");
        if (panel == null || x == null || panel.Find("XButton") != null) return;
        Image image = CreateImage("XButton", panel, Color.white, 1216f, 104f, 120f, 81f);
        SetArt(image, x);
        Set(view, "xButton", image.gameObject.AddComponent<Button>());
    }

    // Assets/Sprites/UI의 그림. side는 늘어나지 않는 양쪽 끝의 너비
    internal static Sprite LoadUI(string name, float side = 0f)
    {
        Sprite sprite = LoadSprite($"Assets/Sprites/UI/{name}.png", new Vector4(side, 0f, side, 0f));
        if (sprite == null) Debug.LogError($"그림을 찾을 수 없음: Assets/Sprites/UI/{name}.png");
        return sprite;
    }

    // 칸 높이에 맞춰 양쪽 끝 모양은 유지하고 가운데만 늘어남
    internal static void SetArt(Image image, Sprite sprite)
    {
        if (sprite == null) return;
        image.sprite = sprite;
        image.color = Color.white;
        if (sprite.border == Vector4.zero) return;
        image.type = Image.Type.Sliced;
        image.pixelsPerUnitMultiplier = sprite.rect.height / image.rectTransform.sizeDelta.y;
    }

    // 이미 만든 신문 화면 프리팹의 버튼만 바꿈. 나머지는 그대로 둠
    internal static void UpdatePrefab()
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) == null) return;
        GameObject contents = PrefabUtility.LoadPrefabContents(PrefabPath);
        var view = new SerializedObject(contents.GetComponent<NewspaperView>());
        PutArt(contents, view);
        view.ApplyModifiedPropertiesWithoutUndo();
        PrefabUtility.SaveAsPrefabAsset(contents, PrefabPath);
        PrefabUtility.UnloadPrefabContents(contents);
    }

    // 부모를 꽉 채움
    internal static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    // 신문 한 장. 글자 위치는 신문 그림의 픽셀 위치로 적음
    internal static Transform BuildPaper(Transform panel, Sprite sprite, SerializedObject view, float centerX)
    {
        float width = PaperWidth * PaperScale;
        float height = PaperHeight * PaperScale;
        Image paper = CreateImage("Paper", panel, Color.white, 0f, 0f, width, height);
        paper.sprite = sprite;

        RectTransform rect = paper.rectTransform;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(centerX, -571f);
        rect.localEulerAngles = new Vector3(0f, 0f, 1.5f);

        Transform p = paper.transform;
        PaperText("Title", p, title, "한밤의 전령", 96f, 60f, 34f, 1232f, 104f, TextAlignmentOptions.Center);
        Set(view, "dayText", PaperText("DayText", p, body, "제1일", 26f, 40f, 128f, 400f, 40f, TextAlignmentOptions.Left));
        PaperText("ExtraText", p, body, "호외", 26f, 912f, 128f, 400f, 40f, TextAlignmentOptions.Right);
        Set(view, "headlineText", PaperText("HeadlineText", p, title, "기사 제목", 58f, 38f, 198f, 800f, 145f, TextAlignmentOptions.Left));
        Set(view, "articleText", PaperText("ArticleText", p, body, "기사 내용", 36f, 40f, 748f, 796f, 325f, TextAlignmentOptions.TopLeft));
        PaperText("GuideTitle", p, title, "오늘의 판별 지침", 44f, 908f, 238f, 390f, 60f, TextAlignmentOptions.Left);
        Set(view, "guideText", PaperText("GuideText", p, body, "판별 지침", 30f, 908f, 312f, 390f, 355f, TextAlignmentOptions.TopLeft));
        Set(view, "sideTitleText", PaperText("SideTitleText", p, title, "작은 기사 제목", 38f, 905f, 728f, 396f, 60f, TextAlignmentOptions.Center));
        Set(view, "sideText", PaperText("SideText", p, body, "작은 기사 내용", 26f, 908f, 800f, 390f, 222f, TextAlignmentOptions.Top));
        return p;
    }

    // 신문 그림의 픽셀 위치로 놓는 그림 칸
    internal static Image CreatePaperImage(string name, Transform paper, float x, float y, float width, float height)
    {
        return CreateImage(name, paper, Color.white, x * PaperScale, y * PaperScale, width * PaperScale, height * PaperScale);
    }

    // 위쪽 줄과 오른쪽 업무 일지
    private static GameObject BuildJournal(Transform panel, SerializedObject view)
    {
        var group = new GameObject("MorningGroup", typeof(RectTransform));
        group.transform.SetParent(panel, false);
        var groupRect = (RectTransform)group.transform;
        groupRect.anchorMin = Vector2.zero;
        groupRect.anchorMax = Vector2.one;
        groupRect.offsetMin = Vector2.zero;
        groupRect.offsetMax = Vector2.zero;
        Transform g = group.transform;

        CreateImage("TopBar", g, Bar, 0f, 0f, 1920f, 62f);
        CreateImage("TopBarLine", g, Gold, 0f, 60f, 1920f, 2f);
        CreateText("GameTitle", g, title, "ADMIT ONE", 30f, Gold, 50f, 0f, 400f, 60f, TextAlignmentOptions.Left);
        Set(view, "morningTitleText", CreateText("MorningTitleText", g, body, "제1일, 개장 전 업무 준비", 26f, Cream, 660f, 0f, 600f, 60f, TextAlignmentOptions.Center));
        Set(view, "summaryText", CreateText("SummaryText", g, body, "오늘의 손님 5명, 질문 4종", 24f, Muted, 1370f, 0f, 500f, 60f, TextAlignmentOptions.Right));

        CreateText("JournalTitle", g, title, "업무 일지", 46f, Gold, 1290f, 100f, 570f, 70f, TextAlignmentOptions.Left);

        CreateBox("QuestionBox", g, 1280f, 180f, 590f, 482f);
        CreateText("QuestionHeader", g, body, "오늘 사용할 수 있는 질문", 24f, Gold, 1324f, 212f, 510f, 36f, TextAlignmentOptions.Left);
        TMP_Text questionText = CreateText("QuestionText", g, body, "질문 목록", 28f, Cream, 1324f, 260f, 510f, 375f, TextAlignmentOptions.TopLeft);
        questionText.paragraphSpacing = 25f;
        Set(view, "questionText", questionText);

        CreateBox("PatienceBox", g, 1280f, 674f, 590f, 206f);
        CreateText("PatienceHeader", g, body, "인내심 규칙", 24f, Gold, 1324f, 704f, 510f, 36f, TextAlignmentOptions.Left);
        CreateText("PatienceText", g, body, "시간이 지나면 조금씩, 질문하면 크게 줄어듭니다.\n0%가 되면 손님이 떠납니다.", 24f, Cream, 1324f, 748f, 510f, 115f, TextAlignmentOptions.TopLeft);
        return group;
    }

    private static void Set(SerializedObject view, string field, Object value)
    {
        view.FindProperty(field).objectReferenceValue = value;
    }

    // 한글 줄바꿈을 글자 단위가 아니라 띄어쓰기 단위로 바꿈. 모든 TextMeshPro 글자에 적용됨
    private static void KeepKoreanWords()
    {
        if (TMP_Settings.instance == null) return;
        var settings = new SerializedObject(TMP_Settings.instance);
        SerializedProperty modern = settings.FindProperty("m_UseModernHangulLineBreakingRules");
        if (modern == null || modern.boolValue) return;
        modern.boolValue = true;
        settings.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(TMP_Settings.instance);
    }

    // 한글은 글자 수가 많아서 글자판을 여러 장 쓰도록 켬. 꺼져 있으면 일부 글자가 네모로 나옴
    // TextMeshPro용 폰트(SDF)가 아직 없으면 ttf로 만듦
    private static TMP_FontAsset LoadFont(string path)
    {
        string assetPath = path + " SDF.asset";
        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
        if (font == null)
        {
            var source = AssetDatabase.LoadAssetAtPath<Font>(path + ".ttf");
            if (source == null) return null;
            Selection.activeObject = source;
            TMP_FontAsset_CreationMenu.CreateFontAsset();
            font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
        }
        if (font == null) return null;

        var serialized = new SerializedObject(font);
        SerializedProperty multiAtlas = serialized.FindProperty("m_IsMultiAtlasTexturesEnabled");
        if (multiAtlas != null && !multiAtlas.boolValue)
        {
            multiAtlas.boolValue = true;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(font);
        }
        return font;
    }

    // 제목 폰트에 없는 글자는 본문 폰트로 대신 보여 줌
    private static void AddFallback(TMP_FontAsset font, TMP_FontAsset fallback)
    {
        if (font.fallbackFontAssetTable == null) font.fallbackFontAssetTable = new List<TMP_FontAsset>();
        if (font.fallbackFontAssetTable.Contains(fallback)) return;
        font.fallbackFontAssetTable.Add(fallback);
        EditorUtility.SetDirty(font);
    }

    // 그림을 UI에 쓸 수 있는 Sprite로 설정하고 불러옴
    // border가 있으면 모서리는 그대로 두고 가운데만 늘어나게 함
    internal static Sprite LoadSprite(string path, Vector4 border = default)
    {
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null) return null;
        if (importer.textureType != TextureImporterType.Sprite || importer.spriteImportMode != SpriteImportMode.Single
            || (border != Vector4.zero && importer.spriteBorder != border))
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            if (border != Vector4.zero) importer.spriteBorder = border;
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    internal static GameObject CreateCanvas(string name, int sortingOrder)
    {
        var root = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = sortingOrder;

        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        return root;
    }

    // 왼쪽 위를 (0, 0)으로 보고 위치를 정함
    private static void Place(RectTransform rect, float x, float y, float width, float height)
    {
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(width, height);
    }

    internal static Image CreateImage(string name, Transform parent, Color color, float x, float y, float width, float height)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        Place((RectTransform)go.transform, x, y, width, height);
        var image = go.GetComponent<Image>();
        image.color = color;
        return image;
    }

    private static void CreateBox(string name, Transform parent, float x, float y, float width, float height)
    {
        Image box = CreateImage(name, parent, Color.white, x, y, width, height);
        box.sprite = LoadSprite("Assets/Sprites/UI/journal_panel.png", new Vector4(170f, 170f, 170f, 170f));
        box.type = Image.Type.Sliced;
        box.pixelsPerUnitMultiplier = 4.2f;
    }

    private static TMP_Text PaperText(string name, Transform parent, TMP_FontAsset font, string text, float size, float x, float y, float width, float height, TextAlignmentOptions alignment)
    {
        return CreateText(name, parent, font, text, size * PaperScale, Wine, x * PaperScale, y * PaperScale, width * PaperScale, height * PaperScale, alignment);
    }

    // 글이 칸보다 길면 원래 크기의 60%까지 자동으로 작아짐
    internal static TMP_Text CreateText(string name, Transform parent, TMP_FontAsset font, string text, float size, Color color, float x, float y, float width, float height, TextAlignmentOptions alignment)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        Place((RectTransform)go.transform, x, y, width, height);

        var label = go.AddComponent<TextMeshProUGUI>();
        label.font = font;
        label.text = text;
        label.fontSize = size;
        label.enableAutoSizing = true;
        label.fontSizeMin = size * 0.6f;
        label.fontSizeMax = size;
        label.color = color;
        label.alignment = alignment;
        label.raycastTarget = false;
        return label;
    }

    internal static Button CreateButton(string name, Transform parent, string text, float x, float y, float width, float height, float fontSize)
    {
        Image image = CreateImage(name, parent, Cream, x, y, width, height);
        var button = image.gameObject.AddComponent<Button>();
        CreateText("Label", image.transform, title, text, fontSize, Wine, 0f, 0f, width, height, TextAlignmentOptions.Center);
        return button;
    }
}
