using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;
using System.Collections;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    private static MusicLibrary tracks;
    public static AudioClip CircusMusic => tracks != null ? tracks.circusMusic : null;
    private AudioSource firstMusic;
    private AudioSource secondMusic;
    private AudioSource currentMusic;
    private AudioSource endingEffect;
    private bool effectUsesMixer;
    private Coroutine musicFade;
    private bool musicUsesMixer;
    private const float MusicFadeSeconds = 0.2f;
    private float quietLevel = 1f; // 0이면 배경음악을 잠깐 숨김

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap()
    {
        if (Instance != null) return;
        tracks = Resources.Load<MusicLibrary>("Audio/MusicLibrary");
        var root = new GameObject("Persistent AudioManager");
        root.AddComponent<AudioManager>();
    }

    [SerializeField] private AudioMixer audioMixer;

    public float MasterVolume { get; private set; }
    public float BGMVolume { get; private set; }
    public float SFXVolume { get; private set; }

    private float previousMaster = 1f;
    private float previousBGM = 1f;
    private float previousSFX = 1f;

    public bool IsMuted => MasterVolume <= 0f;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        // Keep this object alive even when opened directly from a scene hierarchy.
        transform.SetParent(null);
        DontDestroyOnLoad(gameObject);
        if (tracks == null) tracks = Resources.Load<MusicLibrary>("Audio/MusicLibrary");
        if (audioMixer == null && tracks != null) audioMixer = tracks.mixer;
        SetupMusicSources();
        SceneManager.sceneLoaded += OnSceneLoaded;

        MasterVolume = PlayerPrefs.GetFloat("MasterVolume", 1f);
        BGMVolume = PlayerPrefs.GetFloat("BGMVolume", 1f);
        SFXVolume = PlayerPrefs.GetFloat("SFXVolume", 1f);

        previousMaster = PlayerPrefs.GetFloat("PreviousMaster", 1f);
        previousBGM = PlayerPrefs.GetFloat("PreviousBGM", 1f);
        previousSFX = PlayerPrefs.GetFloat("PreviousSFX", 1f);
    }

    private void SetupMusicSources()
    {
        firstMusic = gameObject.AddComponent<AudioSource>();
        secondMusic = gameObject.AddComponent<AudioSource>();
        AudioMixerGroup group = null;
        if (audioMixer != null)
        {
            var groups = audioMixer.FindMatchingGroups("BGM");
            if (groups.Length > 0) group = groups[0];
        }
        musicUsesMixer = group != null;
        foreach (AudioSource source in new[] { firstMusic, secondMusic })
        {
            source.playOnAwake = false;
            source.loop = true;
            source.spatialBlend = 0f;
            source.outputAudioMixerGroup = group;
            source.volume = 0f;
        }
        endingEffect = gameObject.AddComponent<AudioSource>();
        endingEffect.playOnAwake = false;
        endingEffect.loop = false;
        endingEffect.spatialBlend = 0f;
        AudioMixerGroup sfxGroup = null;
        if (audioMixer != null)
        {
            var groups = audioMixer.FindMatchingGroups("SFX");
            if (groups.Length > 0) sfxGroup = groups[0];
        }
        endingEffect.outputAudioMixerGroup = sfxGroup;
        effectUsesMixer = sfxGroup != null;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode) => PlayForScreen(scene.name);

    public static void PlayForScreen(string screen)
    {
        if (Instance == null) Bootstrap();
        if (tracks == null || Instance == null) return;
        AudioClip clip;
        switch (screen)
        {
            case "TitleScene": clip = tracks.title; break;
            case "Main":
            case "Tutorial":
            case "Day1": clip = tracks.scoringTutorial; break;
            default: return;
        }
        if (Instance.endingEffect != null) Instance.endingEffect.Stop();
        if (clip != null) Instance.SwitchMusic(clip);
    }

    public static void PlayBadEnding()
    {
        if (Instance == null) Bootstrap();
        if (Instance == null) return;
        Instance.StopMusic();
        if (tracks == null || tracks.badEnding == null || Instance.endingEffect == null) return;
        Instance.endingEffect.Stop();
        Instance.endingEffect.volume = (Instance.effectUsesMixer ? 1f : Instance.SFXVolume) * AudioLevels.BadEndingGain;
        Instance.endingEffect.clip = tracks.badEnding;
        Instance.endingEffect.Play();
    }

    public static void PlayScoreResult()
    {
        if (Instance == null) Bootstrap();
        if (Instance == null || tracks == null || tracks.scoreResult == null) return;
        if (Instance.endingEffect != null) Instance.endingEffect.Stop();
        Instance.SwitchMusic(tracks.scoreResult);
    }

    private void StopMusic()
    {
        if (musicFade != null) StopCoroutine(musicFade);
        musicFade = null;
        if (firstMusic != null) firstMusic.Stop();
        if (secondMusic != null) secondMusic.Stop();
        currentMusic = null;
    }

    private void SwitchMusic(AudioClip clip)
    {
        if (currentMusic != null && currentMusic.clip == clip && currentMusic.isPlaying) return;
        if (musicFade != null) StopCoroutine(musicFade);
        AudioSource previous = currentMusic;
        AudioSource next = previous == firstMusic ? secondMusic : firstMusic;
        next.Stop();
        next.clip = clip;
        next.volume = 0f;
        next.Play();
        currentMusic = next;
        musicFade = StartCoroutine(FadeMusic(previous, next));
    }

    private IEnumerator FadeMusic(AudioSource previous, AudioSource next)
    {
        float startVolume = previous != null ? previous.volume : 0f;
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / MusicFadeSeconds)
        {
            float blend = Mathf.SmoothStep(0f, 1f, t);
            float level = (musicUsesMixer ? 1f : BGMVolume) * quietLevel;
            if (previous != null) previous.volume = Mathf.Lerp(startVolume, 0f, blend);
            next.volume = blend * level * AudioLevels.MusicGain(next.clip);
            yield return null;
        }
        if (previous != null) { previous.Stop(); previous.volume = 0f; }
        next.volume = (musicUsesMixer ? 1f : BGMVolume) * quietLevel * AudioLevels.MusicGain(next.clip);
        musicFade = null;
    }

    // 백스테이지와 공연은 StageSound 음악이 대신 나오고, 화면이 까만 동안(DAY 1)은 조용하게 함
    private void Update()
    {
        float target = StageSound.IsPlaying || GameManager.IsBlack ? 0f : 1f;
        quietLevel = Mathf.MoveTowards(quietLevel, target, Time.unscaledDeltaTime / MusicFadeSeconds);
        if (musicFade == null && currentMusic != null)
            currentMusic.volume = (musicUsesMixer ? 1f : BGMVolume) * quietLevel * AudioLevels.MusicGain(currentMusic.clip);
    }

    private void OnDestroy()
    {
        if (Instance != this) return;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        Instance = null;
    }

    private void Start()
    {
        ApplyVolume();
    }

    public void SetMasterVolume(float value)
    {
        MasterVolume = Mathf.Clamp01(value);

        if (MasterVolume > 0f)
            previousMaster = MasterVolume;

        ApplyVolume();
        SaveSettings();
    }

    public void SetBGMVolume(float value)
    {
        BGMVolume = Mathf.Clamp01(value);

        if (BGMVolume > 0f)
            previousBGM = BGMVolume;

        ApplyVolume();
        SaveSettings();
    }

    public void SetSFXVolume(float value)
    {
        SFXVolume = Mathf.Clamp01(value);

        if (SFXVolume > 0f)
            previousSFX = SFXVolume;

        ApplyVolume();
        SaveSettings();
    }

    public void ToggleMasterMute()
    {
        SetMasterVolume(
            MasterVolume > 0f ? 0f : previousMaster
        );
    }

    public void ToggleBGMMute()
    {
        SetBGMVolume(
            BGMVolume > 0f ? 0f : previousBGM
        );
    }

    public void ToggleSFXMute()
    {
        SetSFXVolume(
            SFXVolume > 0f ? 0f : previousSFX
        );
    }

    // ���� �ڵ���� ȣȯ�� ����
    public void ToggleMute()
    {
        ToggleMasterMute();
    }

    private void ApplyVolume()
    {
        AudioListener.volume = MasterVolume;

        if (!musicUsesMixer && currentMusic != null && musicFade == null)
            currentMusic.volume = BGMVolume * quietLevel * AudioLevels.MusicGain(currentMusic.clip);

        if (audioMixer == null)
            return;

        audioMixer.SetFloat("MasterVolume", 0f);
        audioMixer.SetFloat("BGMVolume", ToDecibel(BGMVolume));
        audioMixer.SetFloat("SFXVolume", ToDecibel(SFXVolume));
    }

    private float ToDecibel(float volume)
    {
        if (volume <= 0.0001f)
            return -80f;

        return Mathf.Log10(volume) * 20f;
    }

    private void SaveSettings()
    {
        PlayerPrefs.SetFloat("MasterVolume", MasterVolume);
        PlayerPrefs.SetFloat("BGMVolume", BGMVolume);
        PlayerPrefs.SetFloat("SFXVolume", SFXVolume);

        PlayerPrefs.SetFloat("PreviousMaster", previousMaster);
        PlayerPrefs.SetFloat("PreviousBGM", previousBGM);
        PlayerPrefs.SetFloat("PreviousSFX", previousSFX);

        PlayerPrefs.SetInt("IsMuted", IsMuted ? 1 : 0);

        PlayerPrefs.Save();
    }
}