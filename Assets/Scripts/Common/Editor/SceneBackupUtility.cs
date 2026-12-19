using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class SceneBackupUtility
{
    [InitializeOnLoadMethod]
    private static void CheckRequest()
    {
        EditorApplication.delayCall += () =>
        {
            const string marker = "SceneBackup.request";
            if (!File.Exists(marker) || EditorApplication.isPlayingOrWillChangePlaymode) return;
            File.Delete(marker);
            Backup();
        };
    }

    [MenuItem("ADMIT ONE/씬 프리팹 백업")]
    public static void Backup()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play mode first.");
        string folder = "Assets/SceneBackups/" + DateTime.Now.ToString("yyyyMMdd_HHmmss");
        if (AssetDatabase.IsValidFolder(folder)) folder += "_" + Guid.NewGuid().ToString("N").Substring(0, 6);
        Directory.CreateDirectory(folder);
        AssetDatabase.Refresh();
        string[] names = { "TitleScene", "Main", "Day1", "ticket scenes" };
        foreach (string name in names)
        {
            string source = "Assets/Scenes/" + name + ".unity";
            if (!File.Exists(source)) { Debug.LogWarning("Missing scene: " + source); continue; }
            string copy = folder + "/" + name + "_Backup.unity";
            if (!AssetDatabase.CopyAsset(source, copy)) throw new IOException("Could not copy " + source);
            var previous = SceneManager.GetActiveScene();
            var scene = EditorSceneManager.OpenScene(copy, OpenSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            var roots = scene.GetRootGameObjects();
            // Unpack scene instances in the temporary copy to preserve their current overrides.
            foreach (var root in roots)
            {
                foreach (var child in root.GetComponentsInChildren<Transform>(true))
                {
                    if (child != null && PrefabUtility.IsOutermostPrefabInstanceRoot(child.gameObject))
                        PrefabUtility.UnpackPrefabInstance(child.gameObject, PrefabUnpackMode.Completely,
                            InteractionMode.AutomatedAction);
                }
            }
            var holder = new GameObject(name + "_Scene");
            foreach (var root in roots)
                if (root != null && root != holder) root.transform.SetParent(holder.transform, true);
            var prefab = PrefabUtility.SaveAsPrefabAsset(holder, folder + "/" + name + ".prefab");
            if (prefab == null) throw new IOException("Could not save prefab for " + name);
            // Discard the temporary hierarchy changes; the copied scene remains intact.
            if (previous.IsValid() && previous.isLoaded) SceneManager.SetActiveScene(previous);
            EditorSceneManager.CloseScene(scene, true);
        }
        AssetDatabase.SaveAssets();
        Debug.Log("Scene backups saved: " + folder);
    }
}
