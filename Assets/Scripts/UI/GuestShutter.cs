using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public sealed class GuestShutter : MonoBehaviour
{
    private RectTransform shutter;
    private AudioSource audioSource;
    private Canvas canvas;
    private const float Duration = 2f;
    private const int SortingOrder = 11; // 접힌 신문이 있는 NewspaperUI(10)보다 앞. 셔터가 신문까지 덮음

    public void Initialize(RectTransform window)
    {
        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0f;
        var go = new GameObject("Ticket booth shutter", typeof(RectTransform), typeof(Image));
        go.transform.SetParent(window, false);
        shutter = (RectTransform)go.transform;
        shutter.anchorMin = Vector2.zero;
        shutter.anchorMax = Vector2.one;
        shutter.offsetMin = shutter.offsetMax = Vector2.zero;
        var image = go.GetComponent<Image>();
        image.sprite = Resources.Load<Sprite>("Art/UI/shutter_gray");
        image.color = image.sprite != null ? Color.white : new Color(0.36f, 0.37f, 0.39f);
        image.raycastTarget = true;
        canvas = go.AddComponent<Canvas>();
        go.AddComponent<GraphicRaycaster>(); // 셔터에 가려진 버튼이 눌리지 않게 함
        go.SetActive(false);
    }

    public IEnumerator Close()
    {
        if (shutter == null) yield break;
        shutter.gameObject.SetActive(true);
        canvas.overrideSorting = true; // 꺼져 있는 동안에는 적용되지 않아서 켠 뒤에 정함
        canvas.sortingOrder = SortingOrder;
        shutter.SetAsLastSibling();
        yield return Move(true);
    }

    public IEnumerator Open()
    {
        if (shutter == null) yield break;
        yield return Move(false);
        shutter.gameObject.SetActive(false);
    }

    private IEnumerator Move(bool closing)
    {
        GameAudio.PlayShutter(audioSource, closing, Duration);
        float height = ((RectTransform)shutter.parent).rect.height;
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / Duration)
        {
            float smooth = Mathf.SmoothStep(0f, 1f, t);
            shutter.anchoredPosition = Vector2.up * height * (closing ? 1f - smooth : smooth);
            yield return null;
        }
        shutter.anchoredPosition = Vector2.up * height * (closing ? 0f : 1f);
        if (audioSource != null) audioSource.Stop();
    }

    private void OnDestroy()
    {
        if (shutter != null) Destroy(shutter.gameObject);
    }
}
