using UnityEngine;
using UnityEngine.Audio;

[CreateAssetMenu(menuName = "ADMIT ONE/Music Library")]
public sealed class MusicLibrary:ScriptableObject
{
    public AudioClip title;
    public AudioClip scoringTutorial;
    public AudioClip circusMusic;
    public AudioClip badEnding;
    public AudioClip scoreResult;
    public AudioMixer mixer;
}