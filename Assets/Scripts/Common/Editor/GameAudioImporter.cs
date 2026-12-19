using UnityEditor;
using UnityEngine;

public class GameAudioImporter : AssetPostprocessor
{
    [InitializeOnLoadMethod]
    private static void CheckExisting()
    {
        EditorApplication.delayCall += () =>
        {
            foreach (string path in new[] { "Assets/Resources/Audio/shutter.mp3", "Assets/Resources/Audio/footstep.mp3" })
            {
                var importer = AssetImporter.GetAtPath(path) as AudioImporter;
                if (importer == null) continue;
                var settings = importer.defaultSampleSettings;
                if (settings.loadType == UnityEngine.AudioClipLoadType.DecompressOnLoad &&
                    settings.compressionFormat == UnityEngine.AudioCompressionFormat.PCM) continue;
                settings.loadType = UnityEngine.AudioClipLoadType.DecompressOnLoad;
                settings.compressionFormat = UnityEngine.AudioCompressionFormat.PCM;
                importer.defaultSampleSettings = settings;
                importer.SaveAndReimport();
            }
        };
    }
    private void OnPreprocessAudio()
    {
        if (assetPath != "Assets/Resources/Audio/shutter.mp3" &&
            assetPath != "Assets/Resources/Audio/footstep.mp3") return;
        var importer = (AudioImporter)assetImporter;
        var settings = importer.defaultSampleSettings;
        settings.loadType = AudioClipLoadType.DecompressOnLoad;
        settings.compressionFormat = AudioCompressionFormat.PCM;
        importer.defaultSampleSettings = settings;
    }
}
