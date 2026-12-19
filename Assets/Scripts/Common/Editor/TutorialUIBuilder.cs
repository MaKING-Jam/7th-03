using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using B = NewspaperUIBuilder;

// 메뉴 ADMIT ONE > 튜토리얼 화면 만들기
// 튜토리얼 화면 프리팹을 만들고 Main 씬에 올림. 칸 위치는 창구 그림(TicketScene_Window)에 맞춤
// 마스터 그림은 TutorialUI의 Human Sprite, Monster Sprite만 바꾸면 됨
public static class TutorialUIBuilder
{
    private const string PrefabPath = "Assets/Prefabs/TutorialUI.prefab";
    private const string BoxPath = "Assets/Sprites/question_panel.png";
    private const string TicketPath = "Assets/Sprites/ticket.png";
    private const string HumanPath = "Assets/Sprites/Master_Human.png";
    private const string MonsterPath = "Assets/Sprites/Master_Monster.png";

    private const string BackgroundPath = "Assets/Sprites/TicketScene_Background_Dark.png";
    private const string WindowPath = "Assets/Sprites/TicketScene_Window.png";

    internal static readonly Color Wine = new Color32(60, 9, 10, 255);

    [MenuItem("ADMIT ONE/튜토리얼 화면 만들기")]
    private static void Build()
    {
        Scene scene = SceneManager.GetActiveScene();
        GameSession session = Object.FindObjectOfType<GameSession>();
        if (EditorApplication.isPlaying || scene.name != "Main" || session == null)
        {
            EditorUtility.DisplayDialog("튜토리얼 화면", "Play를 끄고 GameSession이 있는 Scenes/Main 씬을 연 다음 다시 눌러 주세요.", "확인");
            return;
        }

        Sprite box = LoadBox();
        Sprite ticket = B.LoadSprite(TicketPath);
        Sprite human = B.LoadSprite(HumanPath);
        Sprite monster = B.LoadSprite(MonsterPath);
        Sprite background = B.LoadSprite(BackgroundPath);
        Sprite window = B.LoadSprite(WindowPath);
        if (!B.LoadFonts() || box == null || ticket == null || human == null || monster == null || background == null || window == null)
        {
            EditorUtility.DisplayDialog("튜토리얼 화면", "송명, 고운바탕 폰트 또는 Sprites의 question_panel, ticket, Master, TicketScene 그림을 찾을 수 없어요.", "확인");
            return;
        }

        TutorialView[] oldViews = Object.FindObjectsOfType<TutorialView>(true);
        bool hasOldPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) != null;
        if (oldViews.Length > 0 || hasOldPrefab)
        {
            if (!EditorUtility.DisplayDialog("튜토리얼 화면", "이미 만든 화면이 있어요. 지우고 새로 만들까요? 직접 고친 내용은 사라져요.", "새로 만들기", "취소")) return;
            foreach (TutorialView oldView in oldViews) Object.DestroyImmediate(oldView.gameObject);
            if (hasOldPrefab) AssetDatabase.DeleteAsset(PrefabPath);
        }

        GameObject root = B.CreateCanvas("TutorialUI", 5); // 심사 화면보다 위, 신문보다 아래
        var view = new SerializedObject(root.AddComponent<TutorialView>());
        Image back = B.CreateImage("Panel", root.transform, B.Back, 0f, 0f, 1920f, 1080f);
        B.Stretch(back.rectTransform);
        Transform p = back.transform;

        // 뒤에서부터 야외 배경, 마스터, 창구 순서. 창구의 투명한 창으로 뒤가 보임
        B.CreateImage("Background", p, Color.white, -69f, 110f, 1440f, 810f).sprite = background;
        Image portrait = B.CreateImage("Master", p, Color.white, 319f, 230f, 573f, 860f);
        portrait.sprite = human;
        portrait.preserveAspect = true;
        Image windowImage = B.CreateImage("Window", p, Color.white, 0f, 0f, 1920f, 1080f);
        windowImage.sprite = window;
        windowImage.color = new Color(0.85f, 0.85f, 0.85f); // 마스터가 돋보이게 살짝 어둡게
        B.Stretch(windowImage.rectTransform);

        Image desk = B.CreateImage("TicketOnDesk", p, Color.white, 66f, 802f, 309f, 94f);
        desk.sprite = B.LoadUI("ticket_flat");
        desk.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        desk.rectTransform.anchoredPosition = new Vector2(220.5f, -849f);
        Set(view, "ticketOnDesk", desk.rectTransform);

        BuildPatience(p, view);
        BuildDialogue(p, view);
        BuildQuestion(p, view);
        BuildDecision(p, view);

        // 티켓은 창구 구멍 앞에 나타났다가 왼쪽에 눕혀짐
        Image ticketImage = B.CreateImage("Ticket", p, Color.white, 0f, 0f, 224f, 83f);
        ticketImage.sprite = ticket;
        ticketImage.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        ticketImage.rectTransform.anchoredPosition = new Vector2(605f, -824f);
        B.CreateText("Label", ticketImage.transform, B.title, "ADMIT ONE", 23f, Wine, 10f, 0f, 158f, 83f, TextAlignmentOptions.Center);

        Image flash = B.CreateImage("Flash", p, Color.white, 0f, 0f, 1920f, 1080f);
        B.Stretch(flash.rectTransform);
        flash.raycastTarget = false;

        Image area = B.CreateImage("ClickArea", p, Color.clear, 0f, 0f, 1920f, 1080f);
        B.Stretch(area.rectTransform);
        Button clickArea = AddButton(area);
        Button skipButton = CreateArtButton("SkipButton", p, "건너뛰기", "button_cream", 75f, Wine, 1722f, 3f, 176f, 53f, 25f);

        Set(view, "panel", back.gameObject);
        Set(view, "clickArea", clickArea);
        Set(view, "skipButton", skipButton);
        Set(view, "master", portrait);
        Set(view, "humanSprite", human);
        Set(view, "monsterSprite", monster);
        Set(view, "ticketButton", AddButton(ticketImage));
        Set(view, "flash", flash);
        BuildNewsNote(root.transform, view);
        view.ApplyModifiedPropertiesWithoutUndo();
        back.gameObject.SetActive(false);

        PrefabUtility.SaveAsPrefabAssetAndConnect(root, PrefabPath, InteractionMode.AutomatedAction);

        B.UpdatePrefab();
        if (session.GetComponent<Tutorial>() == null) session.gameObject.AddComponent<Tutorial>();
        if (Object.FindObjectOfType<EventSystem>() == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        Selection.activeGameObject = root;
        Debug.Log("튜토리얼 화면을 만들었어요. Command + S로 씬을 저장해 주세요.");
    }

    // 창구 밑 칸을 덮는 대화창
    private static void BuildDialogue(Transform p, SerializedObject view)
    {
        Transform d = CreatePanel("DialoguePanel", p, 12f, 880f, 1298f, 192f);
        B.CreateText("NameText", d, B.title, "마스터", 32f, B.Gold, 54f, 18f, 400f, 44f, TextAlignmentOptions.Left);
        Set(view, "lineText", B.CreateText("LineText", d, B.title, "대사", 34f, B.Cream, 54f, 64f, 1190f, 84f, TextAlignmentOptions.TopLeft));
        Set(view, "hintText", B.CreateText("HintText", d, B.title, "클릭해서 계속", 26f, B.Gold, 746f, 140f, 500f, 36f, TextAlignmentOptions.Right));
    }

    // 전구 바로 아래. 이름표, 게이지, 숫자
    private static void BuildPatience(Transform p, SerializedObject view)
    {
        Image group = B.CreateImage("PatiencePanel", p, Color.clear, 60f, 58f, 1180f, 50f);
        // 커졌다 작아질 때 가운데를 기준으로 함
        group.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        group.rectTransform.anchoredPosition = new Vector2(650f, -83f);
        Transform b = group.transform;

        Image label = B.CreateImage("LabelPlate", b, Color.white, 0f, 0f, 130f, 50f);
        B.SetArt(label, B.LoadUI("plate_cream", 45f));
        B.CreateText("Label", label.transform, B.title, "인내심", 26f, Wine, 0f, 0f, 130f, 50f, TextAlignmentOptions.Center);

        Image frame = B.CreateImage("GaugeFrame", b, Color.white, 138f, 0f, 904f, 50f);
        B.SetArt(frame, B.LoadUI("gauge_frame", 59f));
        Image track = B.CreateImage("Track", frame.transform, Color.clear, 14f, 10f, 876f, 30f);
        Image fill = B.CreateImage("Fill", track.transform, Color.white, 0f, 0f, 876f, 30f);
        B.SetArt(fill, B.LoadUI("gauge_fill", 37f));
        B.Stretch(fill.rectTransform);
        Image handle = B.CreateImage("Handle", fill.transform, Color.white, 0f, 0f, 50f, 51f);
        B.SetArt(handle, B.LoadUI("gauge_handle"));
        handle.rectTransform.anchorMin = handle.rectTransform.anchorMax = new Vector2(1f, 0.5f);
        handle.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        handle.rectTransform.anchoredPosition = new Vector2(-12f, 0f);

        Image value = B.CreateImage("ValuePlate", b, Color.white, 1050f, 0f, 130f, 50f);
        B.SetArt(value, B.LoadUI("plate_red", 45f));
        Set(view, "patiencePanel", group.gameObject);
        Set(view, "patienceFill", fill.rectTransform);
        Set(view, "patienceText", B.CreateText("Value", value.transform, B.title, "100%", 26f, B.Cream, 0f, 0f, 130f, 50f, TextAlignmentOptions.Center));
    }

    // 오른쪽 액자. 질문
    private static void BuildQuestion(Transform p, SerializedObject view)
    {
        Image area = B.CreateImage("QuestionPanel", p, Color.clear, 1465f, 138f, 405f, 574f);
        Transform q = area.transform;
        Image titlePlate = B.CreateImage("TitlePlate", q, Color.white, 132f, 12f, 141f, 54f);
        B.SetArt(titlePlate, B.LoadUI("plate_cream", 45f));
        B.CreateText("Title", titlePlate.transform, B.title, "질문", 30f, Wine, 0f, 0f, 141f, 54f, TextAlignmentOptions.Center);
        Button button = CenterPivot(CreateArtButton("QuestionButton", q, "평소 식사는 어떻게 하시나요?", "question_bar", 100f, Wine, 12f, 76f, 381f, 54f, 24f));
        KeepColorWhenDisabled(button);

        Set(view, "questionPanel", area.gameObject);
        Set(view, "questionButton", button);
        Set(view, "questionGroup", button.gameObject.AddComponent<CanvasGroup>());
    }

    // 오른쪽 아래 나무 벽
    private static void BuildDecision(Transform p, SerializedObject view)
    {
        Image area = B.CreateImage("DecisionPanel", p, Color.clear, 1430f, 840f, 460f, 190f);
        Transform d = area.transform;
        Button admit = CreateArtButton("AdmitButton", d, "입장 허용", "button_green", 60f, B.Cream, 0f, 0f, 222f, 76f, 32f);
        Button reject = CreateArtButton("RejectButton", d, "입장 거부", "button_red", 60f, B.Cream, 238f, 0f, 222f, 76f, 32f);
        Button capture = CenterPivot(CreateArtButton("CaptureButton", d, "포획", "button_purple", 60f, B.Cream, 0f, 94f, 460f, 80f, 36f));
        admit.interactable = false; // 튜토리얼에서는 포획만 누를 수 있음
        reject.interactable = false;
        KeepColorWhenDisabled(admit);
        KeepColorWhenDisabled(reject);
        KeepColorWhenDisabled(capture);
        Set(view, "decisionPanel", area.gameObject);
        Set(view, "captureButton", capture);
    }

    // 신문이 열려 있는 동안 신문 오른쪽에 보이는 대사. 신문(10)보다 위에 그림
    private static void BuildNewsNote(Transform root, SerializedObject view)
    {
        Transform n = CreatePanel("NewsNote", root, 1270f, 560f, 610f, 310f);
        var canvas = n.gameObject.AddComponent<Canvas>();
        canvas.overrideSorting = true;
        canvas.sortingOrder = 11;
        B.CreateText("NameText", n, B.title, "마스터", 32f, B.Gold, 70f, 48f, 400f, 45f, TextAlignmentOptions.Left);
        Set(view, "newsNoteText", B.CreateText("Text", n, B.title, "대사", 34f, B.Cream, 70f, 102f, 470f, 155f, TextAlignmentOptions.TopLeft));
        Set(view, "newsNote", n.gameObject);
    }

    private static Sprite LoadBox()
    {
        return B.LoadSprite(BoxPath, new Vector4(170f, 170f, 170f, 170f));
    }

    internal static Transform CreatePanel(string name, Transform parent, float x, float y, float width, float height)
    {
        Image image = B.CreateImage(name, parent, Color.white, x, y, width, height);
        image.sprite = LoadBox();
        image.type = Image.Type.Sliced;
        image.pixelsPerUnitMultiplier = 4.2f;
        return image.transform;
    }

    // Sprites/UI의 그림을 쓰는 버튼
    internal static Button CreateArtButton(string name, Transform parent, string text, string art, float side, Color textColor, float x, float y, float width, float height, float fontSize)
    {
        Button button = B.CreateButton(name, parent, text, x, y, width, height, fontSize);
        B.SetArt(button.GetComponent<Image>(), B.LoadUI(art, side));
        button.GetComponentInChildren<TMP_Text>().color = textColor;
        return button;
    }

    internal static Button AddButton(Image image)
    {
        var button = image.gameObject.AddComponent<Button>();
        button.transition = Selectable.Transition.None;
        return button;
    }

    // 아직 누를 수 없어도 흐려지지 않게 함
    private static void KeepColorWhenDisabled(Button button)
    {
        ColorBlock colors = button.colors;
        colors.disabledColor = colors.normalColor;
        button.colors = colors;
    }

    // 위치는 그대로 두고 가운데를 기준으로 커지게 함
    private static Button CenterPivot(Button button)
    {
        var rect = (RectTransform)button.transform;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition += new Vector2(rect.sizeDelta.x / 2f, -rect.sizeDelta.y / 2f);
        return button;
    }

    private static void Set(SerializedObject view, string field, Object value)
    {
        view.FindProperty(field).objectReferenceValue = value;
    }
}
