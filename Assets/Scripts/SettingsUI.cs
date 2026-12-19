using UnityEngine;
using UnityEngine.UI;

public class SettingsUI : MonoBehaviour
{
    [Header("Volume Sliders")]
    [SerializeField] private Slider masterSlider;
    [SerializeField] private Slider bgmSlider;
    [SerializeField] private Slider sfxSlider;

    [Header("Mute Buttons")]
    [SerializeField] private Button masterMuteButton;
    [SerializeField] private Button bgmMuteButton;
    [SerializeField] private Button sfxMuteButton;

    [Header("Mute Sprites")]
    [SerializeField] private Sprite soundOnSprite;
    [SerializeField] private Sprite soundOffSprite;

    private bool initialized;

    private void Start()
    {
        Initialize();
    }

    private void OnEnable()
    {
        if (initialized)
            RefreshUI();
    }

    private void Initialize()
    {
        if (initialized)
            return;

        if (AudioManager.Instance == null)
        {
            Debug.LogError("AudioManager가 없습니다.");
            return;
        }

        if (masterSlider == null ||
            bgmSlider == null ||
            sfxSlider == null ||
            masterMuteButton == null ||
            bgmMuteButton == null ||
            sfxMuteButton == null ||
            soundOnSprite == null ||
            soundOffSprite == null)
        {
            Debug.LogError("SettingsUI Inspector 연결을 확인하세요.");
            return;
        }

        masterSlider.onValueChanged.AddListener(ChangeMaster);
        bgmSlider.onValueChanged.AddListener(ChangeBGM);
        sfxSlider.onValueChanged.AddListener(ChangeSFX);

        masterMuteButton.onClick.AddListener(ToggleMaster);
        bgmMuteButton.onClick.AddListener(ToggleBGM);
        sfxMuteButton.onClick.AddListener(ToggleSFX);

        initialized = true;

        RefreshUI();
    }

    private void ChangeMaster(float value)
    {
        AudioManager.Instance.SetMasterVolume(value);
        RefreshUI();
    }

    private void ChangeBGM(float value)
    {
        AudioManager.Instance.SetBGMVolume(value);
        RefreshUI();
    }

    private void ChangeSFX(float value)
    {
        AudioManager.Instance.SetSFXVolume(value);
        RefreshUI();
    }

    private void ToggleMaster()
    {
        AudioManager.Instance.ToggleMasterMute();
        RefreshUI();
    }

    private void ToggleBGM()
    {
        AudioManager.Instance.ToggleBGMMute();
        RefreshUI();
    }

    private void ToggleSFX()
    {
        AudioManager.Instance.ToggleSFXMute();
        RefreshUI();
    }

    private void RefreshUI()
    {
        AudioManager audio = AudioManager.Instance;

        if (audio == null)
            return;

        masterSlider.SetValueWithoutNotify(audio.MasterVolume);
        bgmSlider.SetValueWithoutNotify(audio.BGMVolume);
        sfxSlider.SetValueWithoutNotify(audio.SFXVolume);

        UpdateIcon(masterMuteButton, audio.MasterVolume);
        UpdateIcon(bgmMuteButton, audio.BGMVolume);
        UpdateIcon(sfxMuteButton, audio.SFXVolume);
    }

    private void UpdateIcon(Button button, float volume)
    {
        if (button.image == null)
            return;

        button.image.sprite = volume <= 0f
            ? soundOffSprite
            : soundOnSprite;
    }

    private void OnDestroy()
    {
        if (!initialized)
            return;

        masterSlider.onValueChanged.RemoveListener(ChangeMaster);
        bgmSlider.onValueChanged.RemoveListener(ChangeBGM);
        sfxSlider.onValueChanged.RemoveListener(ChangeSFX);

        masterMuteButton.onClick.RemoveListener(ToggleMaster);
        bgmMuteButton.onClick.RemoveListener(ToggleBGM);
        sfxMuteButton.onClick.RemoveListener(ToggleSFX);
    }
}