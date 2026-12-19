using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;

public class DayTransition : MonoBehaviour
{
    [SerializeField] private GameFlow gameFlow;
    [SerializeField] private CanvasGroup fadePanel;
    [SerializeField] private Button nextChapterButton;
    [SerializeField] private float fadeDuration = 2f;
    [SerializeField] private UnityEvent onNextChapter;

    private Coroutine fadeCoroutine;

    private void Awake()
    {
        fadePanel.alpha = 0f;
        fadePanel.blocksRaycasts = false;
        fadePanel.interactable = false;

        nextChapterButton.gameObject.SetActive(false);
        nextChapterButton.onClick.AddListener(NextChapter);
    }

    private void OnEnable()
    {
        gameFlow.DayEnded += HandleDayEnded;
    }

    private void OnDisable()
    {
        gameFlow.DayEnded -= HandleDayEnded;
    }

    private void HandleDayEnded(int day, System.Collections.Generic.List<GuestResult> results)
    {
        // 남은 손님 0명일 때 GameFlow가 DayEnded 호출
        if (fadeCoroutine != null) return;

        fadeCoroutine = StartCoroutine(FadeOut());
    }

    private IEnumerator FadeOut()
    {
        fadePanel.gameObject.SetActive(true);
        fadePanel.blocksRaycasts = true;

        float elapsed = 0f;

        while (elapsed < fadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            fadePanel.alpha = Mathf.Clamp01(elapsed / fadeDuration);
            yield return null;
        }

        fadePanel.alpha = 1f;
        fadePanel.interactable = true;

        nextChapterButton.gameObject.SetActive(true);
        fadeCoroutine = null;
    }

    private void NextChapter()
    {
        nextChapterButton.interactable = false;
        onNextChapter?.Invoke();
    }

    private void OnDestroy()
    {
        nextChapterButton.onClick.RemoveListener(NextChapter);
    }
}

// Unity 연결
// 1. 활성화된 Canvas에 ChapterTransition 추가
// 2. 화면 전체를 덮는 검은 Image에 CanvasGroup 추가
// 3. CanvasGroup 아래에 "다음 장으로" 버튼 배치
// 4. Inspector에서 GameFlow, Fade Panel, Next Chapter Button 연결
// 5. On Next Chapter에 다음 장 시작 함수 연결