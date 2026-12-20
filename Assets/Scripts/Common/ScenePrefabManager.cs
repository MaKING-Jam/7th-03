using UnityEngine;

// Owns the active screen inside the bootstrap scene.
public sealed class ScenePrefabManager : MonoBehaviour
{
    public static ScenePrefabManager Instance { get; private set; }
    private GameObject current;
    private GameObject staging;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        staging = new GameObject("Inactive screen staging");
        staging.transform.SetParent(transform, false);
        staging.SetActive(false);
    }

    private void Start()
    {
        SwitchImmediate("TitleScene");
    }

    public bool CanLoad(string id)
    {
        return (id == "TitleScene" || id == "Tutorial" || id == "Day1")
            && Resources.Load<GameObject>("SceneScreens/" + id) != null;
    }

    // Called by GameManager once the screen is fully black.
    public void SwitchImmediate(string id)
    {
        var prefab = Resources.Load<GameObject>("SceneScreens/" + id);
        if (prefab == null) { Debug.LogError("Missing screen prefab: " + id); return; }
        var next = Instantiate(prefab, staging.transform, false);
        next.SetActive(false);
        next.transform.SetParent(transform, false);
        if (current != null)
        {
            current.SetActive(false);
            Destroy(current);
        }
        current = next;
        current.SetActive(true);
        KoreanTextSupport.ApplyAll();
        AudioManager.PlayForScreen(id);
        GameMenu.ShowForScreen(id);
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }
}
