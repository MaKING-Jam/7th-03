using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 게임 중 오른쪽 위 메뉴 버튼. 누르면 타이틀과 같은 소리 설정 창이 열리고, 닫을 때까지 게임이 멈춤
// 씬에 놓지 않아도 게임이 켜질 때 저절로 생기고, 타이틀에서는 숨김
public sealed class GameMenu : MonoBehaviour
{
    private const string TitlePrefabPath = "SceneScreens/TitleScene"; // 소리 설정 창을 여기서 복제함
    private const string ButtonSpritePath = "Art/UI/menu_button";
    private const int SortingOrder = 31000; // 모든 화면보다 앞, 화면 전환용 검은 막(32000)보다 뒤
    private static readonly Vector2 ButtonPosition = new Vector2(-6f, -6f);
    private static readonly Vector2 ButtonSize = new Vector2(68f, 48f);

    private static GameMenu instance;

    private GameObject menuButton;
    private GameObject panel;

    public static bool IsOpen => instance != null && instance.panel != null && instance.panel.activeSelf;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Create()
    {
        if (instance != null) return;
        var menu = new GameObject("GameMenu");
        DontDestroyOnLoad(menu);
        instance = menu.AddComponent<GameMenu>();
        instance.Build();
        ShowForScreen(SceneManager.GetActiveScene().name);
    }

    // 화면이 바뀔 때마다 부름
    public static void ShowForScreen(string screen)
    {
        if (instance == null) return;
        instance.Close();
        SetButtonVisible(screen == "Tutorial" || screen == "Main" || screen == "Day1");
    }

    public static void SetButtonVisible(bool visible)
    {
        if (instance != null) instance.menuButton.SetActive(visible);
    }

    private void Update()
    {
        if (IsOpen && Input.GetKeyDown(KeyCode.Escape)) Close();
    }

    private void Open()
    {
        if (panel == null || GameManager.IsTransitioning) return;
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        panel.SetActive(true);
        Time.timeScale = 0f;
    }

    private void Close()
    {
        if (!IsOpen) return;
        panel.SetActive(false);
        Time.timeScale = 1f;
    }

    private void Build()
    {
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = SortingOrder;
        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        gameObject.AddComponent<GraphicRaycaster>();

        menuButton = new GameObject("MenuButton", typeof(RectTransform), typeof(Image), typeof(Button));
        menuButton.transform.SetParent(transform, false);
        var rect = (RectTransform)menuButton.transform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1f, 1f);
        rect.anchoredPosition = ButtonPosition;
        rect.sizeDelta = ButtonSize;
        var image = menuButton.GetComponent<Image>();
        image.sprite = Resources.Load<Sprite>(ButtonSpritePath);
        if (image.sprite == null) Debug.LogError($"메뉴 버튼 그림을 찾을 수 없음: Resources/{ButtonSpritePath}");
        menuButton.GetComponent<Button>().onClick.AddListener(Open);

        BuildPanel();
    }

    private void BuildPanel()
    {
        var title = Resources.Load<GameObject>(TitlePrefabPath);
        SettingsUI settings = title != null ? title.GetComponentInChildren<SettingsUI>(true) : null;
        if (settings == null)
        {
            Debug.LogError($"소리 설정 창을 찾을 수 없음: Resources/{TitlePrefabPath}");
            return;
        }

        panel = Instantiate(settings.gameObject, transform, false);
        panel.name = "SoundSettings";
        panel.SetActive(false);

        // 원래 닫기 버튼은 타이틀 메뉴로 돌아가게 연결돼 있어서 새로 연결함
        foreach (Button button in panel.GetComponentsInChildren<Button>(true))
        {
            if (button.name != "CloseButton") continue;
            button.onClick = new Button.ButtonClickedEvent();
            button.onClick.AddListener(Close);
        }
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }
}
