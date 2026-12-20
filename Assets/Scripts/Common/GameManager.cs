using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Shared scene and chapter transitions. The overlay survives scene loads.
public sealed class GameManager : MonoBehaviour
{
    private static GameManager instance;
    private CanvasGroup curtain;
    private Image blackout;
    private Button chapterButton;
    private TextMeshProUGUI chapterLabel;
    private Action chapterAction;
    private TextMeshProUGUI dayLabel;
    private string dayCard; // 까만 화면에 잠깐 보여 줄 글. 없으면 null
    private bool busy;
    private const float FadeSeconds = 0.7f;
    private const float DayCardSeconds = 1.3f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap()
    {
        if (instance != null) return;
        var root = new GameObject("GameManager");
        instance = root.AddComponent<GameManager>();
        DontDestroyOnLoad(root);
        instance.BuildOverlay();
        SceneManager.sceneLoaded += instance.OnSceneLoaded;
    }

    private static GameManager Manager
    {
        get
        {
            if (instance == null) Bootstrap();
            return instance;
        }
    }

    // 완전히 어두워진 뒤 기존 화면을 내리기 전까지 연출을 재생할 수 있다.
    public static bool LoadScene(string scene, Action whenBlack = null,
        float fadeSeconds = FadeSeconds, Func<Image, IEnumerator> whileBlack = null)
    {
        var manager = Manager;
        if (manager.busy) return false;
        var screens = ScenePrefabManager.Instance;
        if (screens != null && scene == "Main") scene = "Tutorial";
        if (screens != null && !screens.CanLoad(scene))
        {
            Debug.LogError("Unknown screen prefab: " + scene);
            return false;
        }
        if (screens == null && !Application.CanStreamedLevelBeLoaded(scene))
        {
            Debug.LogError("Scene is not in Build Settings: " + scene);
            return false;
        }
        manager.busy = true;
        manager.StartCoroutine(manager.LoadRoutine(scene, whenBlack, fadeSeconds, whileBlack));
        return true;
    }

    public static bool FadeAction(Action whenBlack)
    {
        var manager = Manager;
        if (manager.busy) return false;
        manager.busy = true;
        manager.StartCoroutine(manager.ActionRoutine(whenBlack));
        return true;
    }

    public static bool IsTransitioning => Manager.busy;

    // 화면이 완전히 까만 동안 true. DAY 1이 보이는 시간도 포함
    public static bool IsBlack => Manager.curtain.alpha >= 1f;

    // 화면 전환 중에 부르면, 다시 밝아지기 전에 까만 화면에 DAY 1처럼 보여 줌
    public static void ShowDayCard(int day)
    {
        if (Manager.busy) Manager.dayCard = $"DAY {day}";
    }

    public static bool ShowChapterContinue(Action whenBlack)
    {
        var manager = Manager;
        if (manager.busy) return false;
        manager.busy = true;
        manager.chapterAction = whenBlack;
        manager.StartCoroutine(manager.ChapterRoutine());
        return true;
    }

    private IEnumerator LoadRoutine(string scene, Action whenBlack, float fadeSeconds,
        Func<Image, IEnumerator> whileBlack)
    {
        yield return Fade(1f, fadeSeconds);
        yield return new WaitForEndOfFrame();
        yield return null;
        if (whileBlack != null) yield return whileBlack(blackout);
        whenBlack?.Invoke();
        Time.timeScale = 1f;
        if (ScenePrefabManager.Instance != null)
        {
            ScenePrefabManager.Instance.SwitchImmediate(scene);
        }
        else
        {
            AsyncOperation operation = SceneManager.LoadSceneAsync(scene);
            if (operation != null)
                while (!operation.isDone) yield return null;
        }
        yield return null;
        SetChapterFont();
        yield return PlayDayCard();
        yield return Fade(0f, fadeSeconds);
        busy = false;
    }

    private IEnumerator ActionRoutine(Action whenBlack)
    {
        yield return Fade(1f);
        yield return new WaitForEndOfFrame();
        yield return null;
        whenBlack?.Invoke();
        yield return null;
        yield return PlayDayCard();
        yield return Fade(0f);
        busy = false;
    }

    private IEnumerator ChapterRoutine()
    {
        yield return Fade(1f);
        yield return new WaitForEndOfFrame();
        yield return null;
        chapterButton.gameObject.SetActive(true);
        chapterButton.interactable = true;
    }

    private void ContinueChapter()
    {
        chapterButton.interactable = false;
        chapterButton.gameObject.SetActive(false);
        Action action = chapterAction;
        chapterAction = null;
        StartCoroutine(ContinueRoutine(action));
    }

    private IEnumerator ContinueRoutine(Action action)
    {
        action?.Invoke();
        yield return null;
        yield return PlayDayCard();
        yield return Fade(0f);
        busy = false;
    }

    private IEnumerator PlayDayCard()
    {
        if (string.IsNullOrEmpty(dayCard)) yield break;
        dayLabel.font = chapterLabel.font;
        dayLabel.text = dayCard;
        dayCard = null;
        dayLabel.gameObject.SetActive(true);
        yield return FadeDayLabel(0f, 1f);
        yield return new WaitForSecondsRealtime(DayCardSeconds);
        yield return FadeDayLabel(1f, 0f);
        dayLabel.gameObject.SetActive(false);
    }

    private IEnumerator FadeDayLabel(float from, float to)
    {
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / FadeSeconds)
        {
            dayLabel.alpha = Mathf.Lerp(from, to, t);
            yield return null;
        }
        dayLabel.alpha = to;
    }

    private IEnumerator Fade(float target, float seconds = FadeSeconds)
    {
        curtain.blocksRaycasts = true;
        float from = curtain.alpha;
        for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
        {
            curtain.alpha = Mathf.SmoothStep(from, target, t / seconds);
            yield return null;
        }
        curtain.alpha = target;
        curtain.blocksRaycasts = target > 0f;
        curtain.interactable = target > 0f;
    }

    private void BuildOverlay()
    {
        var canvasObject = new GameObject("Screen fade", typeof(RectTransform), typeof(Canvas),
            typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(CanvasGroup));
        canvasObject.transform.SetParent(transform, false);
        var canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 32000;
        var scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        curtain = canvasObject.GetComponent<CanvasGroup>();
        curtain.alpha = 0f;
        curtain.blocksRaycasts = false;
        curtain.interactable = false;

        var black = new GameObject("Black", typeof(RectTransform), typeof(Image));
        black.transform.SetParent(canvasObject.transform, false);
        var rect = (RectTransform)black.transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        blackout = black.GetComponent<Image>();
        blackout.color = Color.black;

        var buttonObject = new GameObject("Next chapter", typeof(RectTransform), typeof(Image), typeof(Button));
        buttonObject.transform.SetParent(black.transform, false);
        var buttonRect = (RectTransform)buttonObject.transform;
        buttonRect.anchorMin = buttonRect.anchorMax = new Vector2(0.5f, 0.5f);
        buttonRect.sizeDelta = new Vector2(320f, 82f);
        buttonObject.GetComponent<Image>().color = new Color(0.24f, 0.06f, 0.07f);
        chapterButton = buttonObject.GetComponent<Button>();
        chapterButton.onClick.AddListener(ContinueChapter);
        var labelObject = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        labelObject.transform.SetParent(buttonObject.transform, false);
        var labelRect = (RectTransform)labelObject.transform;
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = labelRect.offsetMax = Vector2.zero;
        var label = labelObject.GetComponent<TextMeshProUGUI>();
        chapterLabel = label;
        label.text = "다음 장으로";
        label.fontSize = 32f;
        label.alignment = TextAlignmentOptions.Center;
        label.color = new Color(1f, 0.87f, 0.65f);
        label.raycastTarget = false;
        SetChapterFont();
        buttonObject.SetActive(false);

        var dayObject = new GameObject("Day", typeof(RectTransform), typeof(TextMeshProUGUI));
        dayObject.transform.SetParent(black.transform, false);
        var dayRect = (RectTransform)dayObject.transform;
        dayRect.anchorMin = Vector2.zero;
        dayRect.anchorMax = Vector2.one;
        dayRect.offsetMin = dayRect.offsetMax = Vector2.zero;
        dayLabel = dayObject.GetComponent<TextMeshProUGUI>();
        dayLabel.fontSize = 120f;
        dayLabel.characterSpacing = 8f;
        dayLabel.alignment = TextAlignmentOptions.Center;
        dayLabel.color = label.color;
        dayLabel.raycastTarget = false;
        dayObject.SetActive(false);
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode) => SetChapterFont();

    private void SetChapterFont()
    {
        foreach (var text in FindObjectsOfType<TMP_Text>(true))
        {
            if (text == chapterLabel || text == dayLabel || text.font == null || !text.font.HasCharacter('장')) continue;
            chapterLabel.font = text.font;
            if (text.font.name.StartsWith("SongMyung")) break; // 게임 제목 글씨와 같은 글꼴을 먼저 씀
        }
    }

    private void OnDestroy()
    {
        if (instance != this) return;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        instance = null;
    }
}
