using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class GuestView : MonoBehaviour
{
    [Header("Guest data")]
    [SerializeField] private GuestData guestData;
    [SerializeField] private SpriteCatalog spriteCatalog;

    [Header("Display")]
    [SerializeField] private Image image;
    [SerializeField] private SpriteRenderer spriteRenderer;

    [Header("Walking animation")]
    [SerializeField, Min(0.01f)] private float walkDuration = 1.2f;
    [SerializeField, Min(0f)] private float bobHeight = 8f;
    [SerializeField, Min(0f)] private float bobsPerSecond = 3f;
    [SerializeField, Min(0f)] private float edgePadding = 24f;

    public GuestData Data => guestData;
    public RectTransform WindowRect => walkRect != null ? walkRect.parent as RectTransform : null;
    private RectTransform walkRect;
    private Vector2 restPosition;
    private Coroutine walkRoutine;
    private AudioSource footsteps;

    private Color originalImageColor = Color.white;
    private Color originalRendererColor = Color.white;
    private float imageVisibleAlpha = 1f;
    private float spriteRendererVisibleAlpha = 1f;
    private bool imageRaycastTarget = true;

    private void Reset()
    {
        EnsureDisplayTargets();
    }

    private void Awake()
    {
        footsteps = gameObject.AddComponent<AudioSource>();
        footsteps.playOnAwake = false;
        footsteps.spatialBlend = 0f;
        EnsureDisplayTargets();
        walkRect = image != null ? image.rectTransform : null;
        if (walkRect != null)
        {
            restPosition = walkRect.anchoredPosition;
            // Clip the moving UI image to its Guest window.
            if (walkRect.parent != null && walkRect.parent.name == "Guest"
                && walkRect.parent.GetComponent<RectMask2D>() == null
                && walkRect.parent.GetComponent<Mask>() == null)
                walkRect.parent.gameObject.AddComponent<RectMask2D>();
        }

        if (image != null)
        {
            originalImageColor = image.color;
            imageVisibleAlpha = image.color.a > 0f ? image.color.a : 1f;
            imageRaycastTarget = image.raycastTarget;
        }

        if (spriteRenderer != null)
        {
            originalRendererColor = spriteRenderer.color;
            spriteRendererVisibleAlpha = spriteRenderer.color.a > 0f ? spriteRenderer.color.a : 1f;
        }

        if (image != null && spriteRenderer != null) spriteRenderer.enabled = false;

        if (guestData != null && guestData.isMaster) guestData = null;
        SetDisplayVisible(guestData != null);
        if (guestData != null)
            ShowDisguise();
    }

    public void SetGuestData(GuestData data)
    {
        SetGuestData(data, null);
    }

    public void SetGuestData(GuestData data, SpriteCatalog catalog)
    {
        StopWalk();
        guestData = data != null && !data.isMaster ? data : null;
        if (catalog != null)
            spriteCatalog = catalog;

        if (guestData == null)
        {
            SetDisplayVisible(false);
            return;
        }

        ShowDisguise();
    }

    public void PlayEnter(Action onComplete = null)
    {
        StartWalk(true, onComplete);
    }

    public void PlayExit(Action onComplete = null)
    {
        StartWalk(false, onComplete);
    }

    public void PlayExitLeft(Action onComplete = null)
    {
        StartWalk(false, onComplete, true);
    }

    private void StartWalk(bool entering, Action onComplete, bool exitLeft = false)
    {
        StopWalk();
        if (guestData == null || walkRect == null || !(walkRect.parent is RectTransform parent))
        {
            if (!entering) SetGuestData(null);
            onComplete?.Invoke();
            return;
        }

        // Convert the visible image edges into the window's local coordinates.
        Vector3[] corners = new Vector3[4];
        walkRect.GetWorldCorners(corners);
        float left = float.MaxValue;
        float right = float.MinValue;
        foreach (Vector3 corner in corners)
        {
            float x = parent.InverseTransformPoint(corner).x;
            left = Mathf.Min(left, x);
            right = Mathf.Max(right, x);
        }
        float leftOffset = parent.rect.xMin - right - edgePadding;
        float rightOffset = parent.rect.xMax - left + edgePadding;
        Vector2 from = entering ? restPosition + Vector2.right * leftOffset : restPosition;
        Vector2 to = entering ? restPosition : restPosition + Vector2.right * (exitLeft ? leftOffset : rightOffset);
        walkRoutine = StartCoroutine(Walk(from, to, entering, onComplete));
    }

    private IEnumerator Walk(Vector2 from, Vector2 to, bool entering, Action onComplete)
    {
        float duration = Mathf.Max(0.01f, walkDuration);
        float elapsed = 0f;
        float nextStep = 0f;
        float stepInterval = 1f / Mathf.Max(1f, bobsPerSecond);
        walkRect.anchoredPosition = from;
        SetWalkTint(entering ? 0f : 1f);
        while (elapsed < duration)
        {
            yield return null;
            elapsed += Time.deltaTime;
            if (elapsed >= nextStep && elapsed < duration)
            {
                GameAudio.PlayStep(footsteps);
                nextStep = elapsed + stepInterval;
            }
            float t = Mathf.Clamp01(elapsed / duration);
            float visibility = Mathf.SmoothStep(0f, 1f, entering ? t : 1f - t);
            SetWalkTint(visibility);
            float bob = Mathf.Sin(elapsed * bobsPerSecond * Mathf.PI * 2f)
                * bobHeight * Mathf.Sin(t * Mathf.PI);
            walkRect.anchoredPosition = Vector2.Lerp(from, to, t) + Vector2.up * bob;
        }

        walkRoutine = null;
        RestoreGuestColor();
        if (footsteps != null) footsteps.Stop();
        if (entering)
            walkRect.anchoredPosition = restPosition;
        else
            SetGuestData(null);
        onComplete?.Invoke();
    }

    private void SetWalkTint(float visibility)
    {
        if (image != null)
        {
            Color color = Color.Lerp(Color.black, originalImageColor, visibility);
            color.a = imageVisibleAlpha;
            image.color = color;
        }
        if (spriteRenderer != null)
        {
            Color color = Color.Lerp(Color.black, originalRendererColor, visibility);
            color.a = spriteRendererVisibleAlpha;
            spriteRenderer.color = color;
        }
    }

    private void RestoreGuestColor()
    {
        if (image != null)
        {
            Color color = originalImageColor;
            color.a = image.color.a;
            image.color = color;
        }
        if (spriteRenderer != null) spriteRenderer.color = originalRendererColor;
    }

    private void StopWalk()
    {
        if (footsteps != null) footsteps.Stop();
        RestoreGuestColor();
        if (walkRoutine != null)
        {
            StopCoroutine(walkRoutine);
            walkRoutine = null;
        }
        if (walkRect != null) walkRect.anchoredPosition = restPosition;
    }

    public void ShowDisguise()
    {
        if (guestData == null)
        {
            SetDisplayVisible(false);
            return;
        }

        ShowSpriteById(guestData.spriteName);
    }

    public void RevealTrueForm()
    {
        if (guestData == null)
        {
            SetDisplayVisible(false);
            return;
        }

        if (string.IsNullOrWhiteSpace(guestData.trueSpriteName))
        {
            Debug.LogWarning("[GuestView] '" + guestData.id + "'에 본모습 Sprite ID가 없습니다.", this);
            return;
        }

        ShowSpriteById(guestData.trueSpriteName);
    }

    private void ShowSpriteById(string spriteId)
    {
        EnsureDisplayTargets();
        if (spriteCatalog == null) spriteCatalog = Resources.Load<SpriteCatalog>("GuestData/SpriteCatalog");
        if (spriteCatalog == null)
        {
            SetDisplayVisible(false);
            Debug.LogError("[GuestView] SpriteCatalog 에셋이 연결되지 않았습니다.", this);
            return;
        }

        if (string.IsNullOrWhiteSpace(spriteId) || !spriteCatalog.TryGet(spriteId, out Sprite sprite))
        {
            SetDisplayVisible(false);
            Debug.LogError("[GuestView] Sprite ID를 찾지 못했습니다: '" + spriteId + "'", this);
            return;
        }

        bool displayed = false;
        if (image != null)
        {
            image.sprite = sprite;
            // 그림마다 비율이 달라서 높이는 그대로 두고 너비만 맞춤
            float height = image.rectTransform.sizeDelta.y;
            image.rectTransform.sizeDelta = new Vector2(height * sprite.rect.width / sprite.rect.height, height);
            image.enabled = true;
            displayed = true;
        }

        if (spriteRenderer != null && image == null)
        {
            spriteRenderer.sprite = sprite;
            spriteRenderer.enabled = true;
            displayed = true;
        }

        if (!displayed)
        {
            Debug.LogError("[GuestView] Image 또는 SpriteRenderer를 연결해 주세요.", this);
            return;
        }

        SetDisplayVisible(true);
    }

    private void SetDisplayVisible(bool visible)
    {
        EnsureDisplayTargets();

        if (image != null)
        {
            Color color = originalImageColor;
            color.a = visible ? imageVisibleAlpha : 0f;
            image.color = color;
            image.raycastTarget = visible && imageRaycastTarget;
        }

        if (spriteRenderer != null)
        {
            Color color = spriteRenderer.color;
            color.a = visible ? spriteRendererVisibleAlpha : 0f;
            spriteRenderer.color = color;
        }
    }

    private void EnsureDisplayTargets()
    {
        if (image == null)
            image = GetComponentInChildren<Image>(true);

        if (spriteRenderer == null)
            spriteRenderer = GetComponentInChildren<SpriteRenderer>(true);
    }
}