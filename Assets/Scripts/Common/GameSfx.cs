using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 버튼, 타자기, 수갑 효과음. 씬에 놓지 않아도 게임이 켜질 때 저절로 생김
// 버튼 소리는 버튼마다 연결하지 않고, 누른 곳에 있는 버튼을 찾아서 냄
public class GameSfx : MonoBehaviour
{
    private const float ButtonVolume = 1f;
    private const float TypingVolume = 0.65f; // 배경음악과 같이 나와도 시끄럽지 않게
    private const float HandcuffVolume = 1f;
    private const float TypingFadeSeconds = 0.08f;

    private static GameSfx instance;

    private AudioSource effects;
    private AudioSource typing;
    private AudioClip buttonClip;
    private AudioClip handcuffClip;
    private int lastTypingFrame = -10;
    private readonly List<RaycastResult> hits = new List<RaycastResult>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Create()
    {
        if (instance != null) return;
        var sound = new GameObject("GameSfx");
        DontDestroyOnLoad(sound);
        instance = sound.AddComponent<GameSfx>();
    }

    private void Awake()
    {
        effects = gameObject.AddComponent<AudioSource>();
        effects.playOnAwake = false;
        typing = gameObject.AddComponent<AudioSource>();
        typing.playOnAwake = false;
        typing.loop = true;
        typing.volume = 0f;

        buttonClip = Load("button_click");
        handcuffClip = Load("handcuffs");
        typing.clip = Load("typewriter");
    }

    private static AudioClip Load(string fileName)
    {
        AudioClip clip = Resources.Load<AudioClip>("Audio/Leveled/" + fileName);
        if (clip == null) Debug.LogError($"소리 파일을 찾을 수 없음: Resources/Audio/Leveled/{fileName}");
        return clip;
    }

    // 대사 글자가 나오는 동안 매 프레임 부름. 부르지 않으면 저절로 멈춤
    public static void KeepTyping()
    {
        if (instance != null) instance.lastTypingFrame = Time.frameCount;
    }

    public static void PlayHandcuffs()
    {
        if (instance != null) instance.Play(instance.handcuffClip, HandcuffVolume);
    }

    private void Play(AudioClip clip, float volume)
    {
        if (clip != null) effects.PlayOneShot(clip, volume * StageSound.SfxSetting);
    }

    private void Update()
    {
        if (Input.GetMouseButtonDown(0) && IsOverButton()) Play(buttonClip, ButtonVolume);
        UpdateTyping();
    }

    private void UpdateTyping()
    {
        if (typing.clip == null) return;
        bool isTyping = Time.frameCount - lastTypingFrame <= 1;
        float full = TypingVolume * StageSound.SfxSetting;
        if (isTyping)
        {
            if (!typing.isPlaying)
            {
                typing.time = Random.Range(0f, typing.clip.length * 0.8f); // 대사마다 똑같이 들리지 않게 함
                typing.Play();
            }
            typing.volume = full;
        }
        else if (typing.isPlaying)
        {
            typing.volume = Mathf.MoveTowards(typing.volume, 0f, full * Time.unscaledDeltaTime / TypingFadeSeconds);
            if (typing.volume <= 0f) typing.Stop();
        }
    }

    // 맨 앞에 있는 것이 누를 수 있는 버튼인지. 화면을 덮는 큰 버튼(대사 넘기기, 펼친 신문)은 뺌
    private bool IsOverButton()
    {
        if (EventSystem.current == null) return false;
        var pointer = new PointerEventData(EventSystem.current) { position = Input.mousePosition };
        hits.Clear();
        EventSystem.current.RaycastAll(pointer, hits);
        if (hits.Count == 0) return false;

        Button button = hits[0].gameObject.GetComponentInParent<Button>();
        if (button == null || !button.IsInteractable()) return false;
        if (button.GetComponentInParent<Applause>() != null) return false; // 연습 장갑은 박수만 재생

        var corners = new Vector3[4];
        ((RectTransform)button.transform).GetWorldCorners(corners); // 화면에 바로 그리는 캔버스라 픽셀 좌표와 같음
        return corners[2].x - corners[0].x < Screen.width * 0.75f || corners[2].y - corners[0].y < Screen.height * 0.75f;
    }
}
