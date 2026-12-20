using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

// 한글이 없는 TMP 폰트에만 런타임 한글 폰트를 적용한다.
public static class KoreanTextSupport
{
    private static TMP_FontAsset fallback;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Register()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => ApplyAll();

    public static void ApplyAll()
    {
        foreach (TMP_Text text in Object.FindObjectsOfType<TMP_Text>(true))
        {
            if (text.font != null && text.font.HasCharacter('가', true, true)) continue;
            if (fallback == null)
            {
                // 제목에 쓰는 동적 한글 폰트와 글자 아틀라스를 공유한다.
                fallback = Resources.Load<TMP_FontAsset>("Fonts/SongMyung-Regular SDF");
                if (fallback == null)
                {
                    Debug.LogError("한글 폰트를 찾을 수 없습니다. Resources/Fonts/SongMyung-Regular SDF");
                    return;
                }
            }
            text.font = fallback;
        }
    }
}