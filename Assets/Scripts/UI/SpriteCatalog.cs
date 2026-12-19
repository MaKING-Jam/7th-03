using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class SpriteEntry
{
    public string id;
    public Sprite sprite;
}

[CreateAssetMenu(menuName = "ADMIT ONE/Sprite Catalog")]
public class SpriteCatalog : ScriptableObject
{
    [SerializeField] private List<SpriteEntry> entries = new();

    public bool TryGet(string id, out Sprite sprite)
    {
        sprite = null;
        if (string.IsNullOrEmpty(id) || entries == null) return false;
        SpriteEntry match = null;
        foreach (var entry in entries)
        {
            if (entry == null || !string.Equals(entry.id, id, StringComparison.Ordinal)) continue;
            if (match != null)
            {
                Debug.LogError("Duplicate SpriteCatalog ID: " + id, this);
                return false;
            }
            match = entry;
        }
        sprite = match != null ? match.sprite : null;
        return sprite != null;
    }
}
