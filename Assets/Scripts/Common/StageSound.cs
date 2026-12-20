using UnityEngine;

// 백스테이지 음악, 공연 음악과 관객 박수를 부드럽게 전환한다.
public class StageSound : MonoBehaviour
{
    private const string MusicPath = "Audio/stage_music";
    private const string ClapPath = "Audio/Leveled/stage_applause";
    private const float MusicVolume = 1f;
    private const float ClapVolume = 1f;
    private const float MusicFadeSeconds = 0.2f;
    private const float ClapFadeSeconds = 0.8f;

    private static StageSound instance;
    private AudioSource music;
    private AudioSource performanceMusic;
    private AudioSource claps;
    private float musicLevel;
    private float performanceLevel;
    private float clapLevel;
    private float musicTarget;
    private float performanceTarget;
    private float clapTarget;
    private bool performanceActive;

    public static bool IsPlaying => instance != null &&
        (instance.musicTarget > 0f || instance.performanceActive);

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
        music = AddSource(Resources.Load<AudioClip>(MusicPath), true);
        performanceMusic = AddSource(AudioManager.CircusMusic, true);
        claps = AddSource(Resources.Load<AudioClip>(ClapPath), false);
        if (music.clip == null) Debug.LogError("백스테이지 음악을 찾을 수 없습니다.");
        if (performanceMusic.clip == null) Debug.LogWarning("MusicLibrary의 Circus Music이 비어 있습니다.");
        if (claps.clip == null) Debug.LogError("공연 박수 소리를 찾을 수 없습니다.");
    }

    private AudioSource AddSource(AudioClip clip, bool loop)
    {
        AudioSource source = gameObject.AddComponent<AudioSource>();
        source.clip = clip;
        source.loop = loop;
        source.playOnAwake = false;
        source.spatialBlend = 0f;
        source.volume = 0f;
        return source;
    }

    private void Update()
    {
        float step = Time.unscaledDeltaTime / MusicFadeSeconds;
        musicLevel = Fade(music, musicLevel, musicTarget, step, BgmSetting * AudioLevels.MusicGain(music.clip));
        performanceLevel = Fade(performanceMusic, performanceLevel, performanceTarget, step, BgmSetting * AudioLevels.MusicGain(performanceMusic.clip));
        clapLevel = Fade(claps, clapLevel, clapTarget, Time.unscaledDeltaTime / ClapFadeSeconds, SfxSetting);
    }

    private static float Fade(AudioSource source, float level, float target, float step, float setting)
    {
        level = Mathf.MoveTowards(level, target, step);
        source.volume = level * setting;
        if (source.isPlaying && level <= 0f && target <= 0f) source.Stop();
        return level;
    }

    public static void PlayMusic()
    {
        if (instance == null) return;
        instance.performanceActive = false;
        instance.performanceTarget = 0f;
        instance.musicTarget = MusicVolume;
        if (!instance.music.isPlaying && instance.music.clip != null) instance.music.Play();
    }

    public static void PlayPerformanceMusic()
    {
        if (instance == null) return;
        instance.performanceActive = true;
        if (instance.performanceMusic.clip == null)
        {
            instance.musicTarget = MusicVolume;
            if (!instance.music.isPlaying && instance.music.clip != null) instance.music.Play();
            return;
        }
        instance.musicTarget = 0f;
        instance.performanceTarget = MusicVolume;
        if (!instance.performanceMusic.isPlaying) instance.performanceMusic.Play();
    }

    public static void SetPerformanceFade(float amount)
    {
        if (instance == null || !instance.performanceActive) return;
        float target = MusicVolume * Mathf.Clamp01(amount);
        if (instance.performanceMusic.clip != null) instance.performanceTarget = target;
        else instance.musicTarget = target;
    }

    // 관객 박수의 첫 강한 박자부터 짧게 재생하고 기존 페이드로 줄인다.
    public static void PlayPracticeClap()
    {
        if (instance == null || instance.claps.clip == null) return;
        instance.claps.Stop();
        instance.claps.time = 0.58f;
        instance.clapTarget = 0f;
        instance.clapLevel = 0.8f;
        instance.claps.volume = instance.clapLevel * SfxSetting;
        instance.claps.Play();
    }

    public static void SetClaps(float amount)
    {
        if (instance == null) return;
        if (amount > 0f && instance.clapTarget <= 0f && instance.claps.clip != null)
        {
            instance.claps.Stop();
            instance.claps.Play();
        }
        instance.clapTarget = amount > 0f ? ClapVolume * Mathf.Lerp(0.25f, 1f, amount) : 0f;
    }

    public static void End()
    {
        if (instance == null) return;
        instance.performanceActive = false;
        instance.musicTarget = 0f;
        instance.performanceTarget = 0f;
        instance.clapTarget = 0f;
    }
}