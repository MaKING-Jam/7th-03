using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class GuestDataCsvImporter
{
    private const string Folder = "Assets/Resources/GuestData";

    [MenuItem("Tools/ADMIT ONE/CSV에서 GuestData 생성 및 갱신")]
    public static void Import()
    {
        List<GuestData> guests = GameDataLoader.LoadGuests();
        var existing = new Dictionary<string, GuestData>();
        foreach (string guid in AssetDatabase.FindAssets("t:GuestData", new[] { Folder }))
        {
            var asset = AssetDatabase.LoadAssetAtPath<GuestData>(AssetDatabase.GUIDToAssetPath(guid));
            if (asset != null && !string.IsNullOrEmpty(asset.id) && !existing.ContainsKey(asset.id))
                existing.Add(asset.id, asset);
        }

        int created = 0;
        int updated = 0;
        foreach (GuestData guest in guests)
        {
            if (existing.TryGetValue(guest.id, out GuestData asset))
            {
                bool isMaster = asset.isMaster;
                EditorUtility.CopySerialized(guest, asset);
                asset.isMaster = isMaster;
                asset.name = Path.GetFileNameWithoutExtension(AssetDatabase.GetAssetPath(asset));
                EditorUtility.SetDirty(asset);
                Object.DestroyImmediate(guest);
                updated++;
            }
            else
            {
                string path = AssetDatabase.GenerateUniqueAssetPath(Folder + "/" + guest.id + ".asset");
                guest.name = Path.GetFileNameWithoutExtension(path);
                AssetDatabase.CreateAsset(guest, path);
                existing.Add(guest.id, guest);
                created++;
            }
        }
        AssetDatabase.SaveAssets();
        Debug.Log($"GuestData CSV 가져오기 완료. 생성 {created}개, 갱신 {updated}개");
    }
}
