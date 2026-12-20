using UnityEngine;

// 측정한 활성 구간 RMS를 기준으로 음악 음량을 맞춘다. 원본 오디오는 유지한다.
public static class AudioLevels
{
    private const float MusicTargetDb = -19f;
    public static float BadEndingGain => DbToGain(-23f - (-16.29f));

    public static float MusicGain(AudioClip clip)
    {
        if (clip == null) return 1f;
        float measured;
        switch (clip.name.ToLowerInvariant())
        {
            case "title": measured = -16.22f; break;
            case "scoring_tutorial": measured = -17f; break;
            case "circusmusic": measured = -13.68f; break;
            case "stage_music": measured = -17.06f; break;
            case "scoreresult": measured = -14.69f; break;
            default: return 1f;
        }
        return DbToGain(Mathf.Min(0f, MusicTargetDb - measured));
    }

    private static float DbToGain(float db) => Mathf.Pow(10f, db / 20f);
}