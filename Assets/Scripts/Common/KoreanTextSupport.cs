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
                Font source = Resources.Load<Font>("Fonts/KoreanFallback");
                if (source == null) return;
                fallback = TMP_FontAsset.CreateFontAsset(source);
                if (fallback == null) return;
                fallback.name = "Korean runtime fallback";
                fallback.isMultiAtlasTexturesEnabled = true;
            }
            text.font = fallback;
        }
    }
}