using UnityEngine;
using UnityEngine.Audio;

[CreateAssetMenu(menuName = "ADMIT ONE/Music Library")]
public sealed class MusicLibrary:ScriptableObject
{
    public AudioClip title;
    public AudioClip scoringTutorial;
    public AudioMixer mixer;
}