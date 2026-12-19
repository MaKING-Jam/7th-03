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
        var entry = entries.Find(x => x != null && x.id == id);
        sprite = entry?.sprite;
        return sprite != null;
    }
}
