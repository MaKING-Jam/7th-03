using UnityEngine;

// 백스테이지가 열릴 때부터 공연이 끝날 때까지 이어지는 음악과, 공연 중 관객 박수
// 씬에 놓지 않아도 게임이 켜질 때 저절로 생김
public class StageSound : MonoBehaviour
{
    private const string MusicPath = "Audio/stage_music";
    private const string ClapPath = "Audio/stage_applause";

    // 설정이 최대일 때의 크기
    private const float MusicVolume = 0.5f;
    private const float ClapVolume = 1f;
    private const float FadeSeconds = 0.8f;

    private static StageSound instance;

    private AudioSource music;
    private AudioSource claps;
    private float musicLevel;
    private float clapLevel;
    private float musicTarget;
    private float clapTarget;

    // 백스테이지와 공연 중이면 true. 이때 다른 배경음악은 멈춰야 겹치지 않음
    public static bool IsPlaying => instance != null && instance.musicTarget > 0f;

    private static float BgmSetting => AudioManager.Instance != null ? AudioManager.Instance.BGMVolume : PlayerPrefs.GetFloat("BGMVolume", 1f);
    public static float SfxSetting => AudioManager.Instance != null ? AudioManager.Instance.SFXVolume : PlayerPrefs.GetFloat("SFXVolume", 1f);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Create()
    {
        if (instance != null) return;
        var sound = new GameObject("StageSound");
        DontDestroyOnLoad(sound);
        instance = sound.AddComponent<StageSound>();
    }

    private void Awake()
    {
        music = AddSource(MusicPath, true);
        claps = AddSource(ClapPath, false);
    }

    private AudioSource AddSource(string path, bool loop)
    {
        AudioSource source = gameObject.AddComponent<AudioSource>();
        source.clip = Resources.Load<AudioClip>(path);
        source.loop = loop;
        source.playOnAwake = false;
        source.volume = 0f;
        if (source.clip == null) Debug.LogError($"소리 파일을 찾을 수 없음: Resources/{path}");
        return source;
    }

    private void Update()
    {
        float step = Time.unscaledDeltaTime / FadeSeconds;
        musicLevel = Fade(music, musicLevel, musicTarget, step, BgmSetting);
        clapLevel = Fade(claps, clapLevel, clapTarget, step, SfxSetting);
    }

    private static float Fade(AudioSource source, float level, float target, float step, float setting)
    {
        level = Mathf.MoveTowards(level, target, step);
        source.volume = level * setting;
        if (source.isPlaying && level <= 0f && target <= 0f) source.Stop();
        return level;
    }

    // 백스테이지가 열릴 때. 이미 나오는 중이면 그대로 이어짐
    public static void PlayMusic()
    {
        if (instance == null) return;
        instance.musicTarget = MusicVolume;
        if (!instance.music.isPlaying) instance.music.Play();
    }

    // amount는 박수 치는 관객의 비율. 0이면 아직 없음, 1이면 모두 침
    public static void SetClaps(float amount)
    {
        if (instance == null) return;
        if (amount > 0f && instance.clapTarget <= 0f)
        {
            instance.claps.Stop();
            instance.claps.Play();
        }
        instance.clapTarget = amount > 0f ? ClapVolume * Mathf.Lerp(0.25f, 1f, amount) : 0f;
    }

    // 공연이 끝나면 둘 다 서서히 작아짐
    public static void End()
    {
        if (instance == null) return;
        instance.musicTarget = 0f;
        instance.clapTarget = 0f;
    }
}
