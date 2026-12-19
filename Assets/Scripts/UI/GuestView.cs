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

    public GuestData Data => guestData;

    private float imageVisibleAlpha = 1f;
    private float spriteRendererVisibleAlpha = 1f;
    private bool imageRaycastTarget = true;

    private void Reset()
    {
        EnsureDisplayTargets();
    }

    private void Awake()
    {
        EnsureDisplayTargets();

        if (image != null)
        {
            imageVisibleAlpha = image.color.a > 0f ? image.color.a : 1f;
            imageRaycastTarget = image.raycastTarget;
        }

        if (spriteRenderer != null)
            spriteRendererVisibleAlpha = spriteRenderer.color.a > 0f ? spriteRenderer.color.a : 1f;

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
        guestData = data;
        if (catalog != null)
            spriteCatalog = catalog;

        if (guestData == null)
        {
            SetDisplayVisible(false);
            return;
        }

        SetDisplayVisible(true);
        ShowDisguise();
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
        if (spriteCatalog == null)
        {
            Debug.LogError("[GuestView] SpriteCatalog 에셋이 연결되지 않았습니다.", this);
            return;
        }

        if (string.IsNullOrWhiteSpace(spriteId) || !spriteCatalog.TryGet(spriteId, out Sprite sprite))
        {
            Debug.LogError("[GuestView] Sprite ID를 찾지 못했습니다: '" + spriteId + "'", this);
            return;
        }

        bool displayed = false;
        if (image != null)
        {
            image.sprite = sprite;
            image.enabled = true;
            displayed = true;
        }

        if (spriteRenderer != null)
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
            Color color = image.color;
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