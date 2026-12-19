using UnityEngine;
using UnityEngine.Audio;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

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
        DontDestroyOnLoad(gameObject);

        MasterVolume = PlayerPrefs.GetFloat("MasterVolume", 1f);
        BGMVolume = PlayerPrefs.GetFloat("BGMVolume", 1f);
        SFXVolume = PlayerPrefs.GetFloat("SFXVolume", 1f);

        previousMaster = PlayerPrefs.GetFloat("PreviousMaster", 1f);
        previousBGM = PlayerPrefs.GetFloat("PreviousBGM", 1f);
        previousSFX = PlayerPrefs.GetFloat("PreviousSFX", 1f);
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

    // 기존 코드와의 호환성 유지
    public void ToggleMute()
    {
        ToggleMasterMute();
    }

    private void ApplyVolume()
    {
        AudioListener.volume = MasterVolume;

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