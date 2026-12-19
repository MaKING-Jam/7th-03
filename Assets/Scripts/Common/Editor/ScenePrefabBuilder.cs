using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class ScenePrefabBuilder
{
    [InitializeOnLoadMethod]
    private static void CheckRequest()
    {
        EditorApplication.delayCall += () =>
        {
            const string request = "ScenePrefabBuild.request";
            if (!File.Exists(request) || EditorApplication.isPlayingOrWillChangePlaymode) return;
            File.Delete(request);
            Build();
        };
    }

    [MenuItem("ADMIT ONE/화면 프리팹 연결 만들기")]
    public static void Build()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Exit Play mode first.");
        const string output = "Assets/Resources/SceneScreens";
        const string bootstrap = "Assets/Scenes/Bootstrap.unity";
        string temp = "Assets/__ScreenBuild_" + Guid.NewGuid().ToString("N");
        var previous = SceneManager.GetActiveScene();
        Directory.CreateDirectory(output);
        Directory.CreateDirectory(temp);
        AssetDatabase.Refresh();
        try
        {
            foreach (string id in new[] { "TitleScene", "Main", "Day1" })
            {
                string copy = temp + "/" + id + ".unity";
                if (!AssetDatabase.CopyAsset("Assets/Scenes/" + id + ".unity", copy))
                    throw new IOException("Cannot copy " + id);
                var scene = EditorSceneManager.OpenScene(copy, OpenSceneMode.Additive);
                try
                {
                    SceneManager.SetActiveScene(scene);
                    var roots = scene.GetRootGameObjects();
                    foreach (var root in roots)
                        foreach (var child in root.GetComponentsInChildren<Transform>(true))
                            if (child != null && PrefabUtility.IsOutermostPrefabInstanceRoot(child.gameObject))
                                PrefabUtility.UnpackPrefabInstance(child.gameObject, PrefabUnpackMode.Completely,
                                    InteractionMode.AutomatedAction);
                    var holder = new GameObject(id + "_Screen");
                    foreach (var root in roots) root.transform.SetParent(holder.transform, true);
                    if (PrefabUtility.SaveAsPrefabAsset(holder, output + "/" + (id == "Main" ? "Tutorial" : id) + ".prefab") == null)
                        throw new IOException("Cannot save " + id);
                }
                finally
                {
                    if (previous.IsValid() && previous.isLoaded) SceneManager.SetActiveScene(previous);
                    EditorSceneManager.CloseScene(scene, true);
                }
            }

            if (!File.Exists(bootstrap))
            {
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                SceneManager.SetActiveScene(scene);
                new GameObject("ScenePrefabManager").AddComponent<ScenePrefabManager>();
                EditorSceneManager.SaveScene(scene, bootstrap);
                if (previous.IsValid() && previous.isLoaded) SceneManager.SetActiveScene(previous);
                EditorSceneManager.CloseScene(scene, true);
            }
            var scenes = EditorBuildSettings.scenes.Where(s => s.path != bootstrap).ToList();
            scenes.Insert(0, new EditorBuildSettingsScene(bootstrap, true));
            EditorBuildSettings.scenes = scenes.ToArray();
            AssetDatabase.SaveAssets();
            Debug.Log("Screen prefabs and Bootstrap scene ready.");
        }
        finally
        {
            AssetDatabase.DeleteAsset(temp);
        }
    }
}
