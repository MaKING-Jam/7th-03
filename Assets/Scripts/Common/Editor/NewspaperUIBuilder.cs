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
    private const string PaperPath = "Assets/Sprites/newspaper_wide.png";
    internal const string BackgroundPath = "Assets/Sprites/TicketScene_Background_Dark.png"; // 신문 뒤 배경
    private const string FoldedPath = "Assets/Sprites/newspaper_folded.png";
    private const string BodyFontPath = "Assets/Fonts/GowunBatang-Regular"; // 본문: 고운바탕
    private const string TitleFontPath = "Assets/Resources/Fonts/SongMyung-Regular";  // 제목: 송명

    private static readonly Color Wine = new Color32(60, 9, 10, 255);
    internal static readonly Color Cream = new Color32(248, 209, 165, 255);
    internal static readonly Color Gold = new Color32(217, 164, 65, 255);
    internal static readonly Color Back = new Color32(29, 17, 21, 255);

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
            EditorUtility.DisplayDialog("신문 화면", "Fonts의 송명, 고운바탕 또는 Sprites/newspaper_wide.png를 찾을 수 없어요.", "확인");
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

        Transform paper = BuildPaper(panel, paperSprite, view);
        Button paperButton = paper.gameObject.AddComponent<Button>();
        paperButton.transition = Selectable.Transition.None;
        Button reopenButton = CreateButton("ReopenButton", root.transform, "신문 보기", 0f, 0f, 180f, 48f, 26f);

        Set(view, "panel", panel.gameObject);
        Set(view, "background", background);
        Set(view, "morningBackground", LoadSprite(BackgroundPath));
        Set(view, "paper", paper);
        Set(view, "paperButton", paperButton);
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
        AddHoverOutline(button.transform);
    }

    // 마우스를 올리면 보이는 흰 테두리. 신문보다 사방으로 8씩 큼
    private static void AddHoverOutline(Transform button)
    {
        Sprite sprite = LoadSprite("Assets/Sprites/newspaper_folded_outline.png");
        if (sprite == null || button.Find("Outline") != null) return;
        Image image = CreateImage("Outline", button, Color.white, 0f, 0f, 0f, 0f);
        image.sprite = sprite;
        image.preserveAspect = true;
        image.raycastTarget = false;
        Stretch(image.rectTransform);
        image.rectTransform.sizeDelta = new Vector2(16f, 16f);
        image.gameObject.SetActive(false);

        var view = new SerializedObject(button.gameObject.AddComponent<HoverOutline>());
        Set(view, "outline", image.gameObject);
        view.ApplyModifiedPropertiesWithoutUndo();
    }

    // 버튼 그림을 넣고, 영업 중에 쓰는 X 버튼을 추가
    private static void PutArt(GameObject root, SerializedObject view)
    {
        Transform reopen = root.transform.Find("ReopenButton");
        if (reopen != null) PutFoldedNewspaper(reopen.gameObject);

        // 신문 오른쪽 위에 붙여서 신문과 같이 움직이게 함
        Transform paper = root.transform.Find("Panel/Paper");
        Sprite x = LoadUI("button_close");
        if (paper == null || x == null || paper.Find("XButton") != null) return;
        Image image = CreateImage("XButton", paper, Color.white, 1714f, 30f, 120f, 81f);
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

    // 가로로 넓은 신문(1920x1080). 화면에 보이는 크기는 NewspaperView의 PaperScale로 정함
    private static Transform BuildPaper(Transform panel, Sprite sprite, SerializedObject view)
    {
        Image paper = CreateImage("Paper", panel, Color.white, 0f, 0f, 1920f, 1080f);
        paper.sprite = sprite;
        RectTransform rect = paper.rectTransform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.localScale = Vector3.one * NewspaperView.PaperScale;
        var shadow = paper.gameObject.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.5f);
        shadow.effectDistance = new Vector2(14f, -16f);

        Transform p = paper.transform;
        CreateText("Title", p, title, "한밤의 전령", 104f, Wine, 60f, 28f, 1800f, 124f, TextAlignmentOptions.Center);
        Set(view, "dayText", CreateText("DayText", p, title, "18XX년 10월 13일", 32f, Wine, 64f, 164f, 500f, 46f, TextAlignmentOptions.Left));
        Set(view, "headlineText", CreateText("HeadlineText", p, title, "기사 제목", 62f, Wine, 60f, 230f, 1160f, 98f, TextAlignmentOptions.Left));
        Set(view, "articleText", CreateText("ArticleText", p, body, "기사 내용", 36f, Wine, 64f, 868f, 1156f, 165f, TextAlignmentOptions.TopLeft));
        Set(view, "photo", BuildPhoto(p, 60f, 342f, 1158f, 504f));
        CreateText("GuideTitle", p, title, "오늘의 판별 지침", 46f, Wine, 1300f, 258f, 530f, 64f, TextAlignmentOptions.Left);
        Set(view, "guideText", CreateText("GuideText", p, body, "판별 지침", 32f, Wine, 1300f, 334f, 530f, 205f, TextAlignmentOptions.TopLeft));
        Set(view, "sideTitleText", CreateText("SideTitleText", p, title, "작은 기사 제목", 44f, Wine, 1290f, 618f, 552f, 70f, TextAlignmentOptions.Center));
        Set(view, "sideText", CreateText("SideText", p, body, "작은 기사 내용", 33f, Wine, 1300f, 712f, 532f, 310f, TextAlignmentOptions.Top));
        return p;
    }

    // 사진 칸. 칸보다 큰 사진은 잘려서 보임
    internal static Image BuildPhoto(Transform paper, float x, float y, float width, float height)
    {
        Image frame = CreateImage("PhotoFrame", paper, Color.white, x, y, width, height);
        frame.raycastTarget = false;
        frame.gameObject.AddComponent<Mask>().showMaskGraphic = false;
        Image photo = CreateImage("Photo", frame.transform, Color.white, 0f, 0f, 100f, 100f);
        photo.raycastTarget = false;
        photo.rectTransform.anchorMin = photo.rectTransform.anchorMax = photo.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        photo.rectTransform.anchoredPosition = Vector2.zero;
        return photo;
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
