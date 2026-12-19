using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// 확인용: 시작 화면과 심사를 건너뛰고 백스테이지부터 공연까지 바로 봄. 빌드에는 들어가지 않음
[InitializeOnLoad]
public static class BackstageTestMenu
{
    private const string Key = "BackstageTest";
    private const string Day1Path = "Assets/Scenes/Day1.unity";

    // Play를 누르면 스크립트가 다시 읽히므로 이어서 할 일을 SessionState에 적어 둠
    static BackstageTestMenu()
    {
        EditorApplication.playModeStateChanged += OnPlayModeChanged;
    }

    [MenuItem("ADMIT ONE/테스트: 백스테이지부터 바로 보기")]
    private static void Run()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogWarning("Play를 끄고 다시 눌러 주세요");
            return;
        }
        SessionState.SetBool(Key, true);
        EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(Day1Path);
        EditorApplication.isPlaying = true;
    }

    // 아침 신문이 펼쳐지면 닫고 백스테이지를 띄움
    private static void OpenWhenReady()
    {
        if (!EditorApplication.isPlaying) return;
        Newspaper newspaper = Object.FindObjectOfType<Newspaper>();
        Backstage backstage = Object.FindObjectOfType<Backstage>();
        if (newspaper == null || backstage == null || !newspaper.IsMorning || GameManager.IsTransitioning) return;

        Finish();
        newspaper.Close();
        if (EditorUtility.audioMasterMute) Debug.LogWarning("Game 창의 Mute Audio가 켜져 있어서 소리가 안 남");
        Debug.Log($"소리 설정: 전체 {AudioListener.volume}, 배경음악 {PlayerPrefs.GetFloat("BGMVolume", 1f)}, 효과음 {PlayerPrefs.GetFloat("SFXVolume", 1f)}");
        backstage.Preview("M_MARGO", "M_JACK", "M_ROSALIN");
    }

    private static void OnPlayModeChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(Key, false)) EditorApplication.update += OpenWhenReady;
        if (state != PlayModeStateChange.EnteredEditMode) return;
        Finish();
        EditorSceneManager.playModeStartScene = null; // 평소 Play는 열려 있는 씬에서 시작
    }

    private static void Finish()
    {
        SessionState.SetBool(Key, false);
        EditorApplication.update -= OpenWhenReady;
    }
}
