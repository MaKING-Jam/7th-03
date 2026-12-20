using UnityEngine;

// Short clips are cached so footsteps follow the walk and the shutter can open in reverse.
public static class GameAudio
{
    private static AudioClip shutterClose;
    private static AudioClip shutterOpen;
    private static AudioClip footstep;
    private static bool shutterLoaded;
    private static bool stepsLoaded;

    public static void PlayShutter(AudioSource source, bool closing, float duration)
    {
        if (source == null) return;
        if (!shutterLoaded)
        {
            shutterLoaded = true;
            shutterClose = Extract(Resources.Load<AudioClip>("Audio/shutter"), duration, false, true);
            shutterOpen = Extract(Resources.Load<AudioClip>("Audio/shutter"), duration, true, true);
        }
        AudioClip clip = closing ? shutterClose : shutterOpen;
        if (clip == null) return;
        source.Stop();
        source.clip = clip;
        source.pitch = Mathf.Clamp(clip.length / Mathf.Max(0.01f, duration), 0.5f, 2f);
        source.volume = StageSound.SfxSetting;
        source.Play();
    }

    public static void PlayNewspaper(AudioSource source)
    {
        AudioClip clip = Resources.Load<AudioClip>("Audio/Leveled/newspaper_rustle");
        if (source != null && clip != null) source.PlayOneShot(clip, StageSound.SfxSetting);
    }

    public static void PlayStep(AudioSource source)
    {
        if (source == null) return;
        if (!stepsLoaded)
        {
            stepsLoaded = true;
            footstep = Extract(Resources.Load<AudioClip>("Audio/footstep"), 0.22f, false, true);
        }
        if (footstep == null) return;
        source.pitch = 1f;
        source.PlayOneShot(footstep, 0.85f * StageSound.SfxSetting);
    }

    private static AudioClip Extract(AudioClip original, float seconds, bool reverse, bool normalize = false)
    {
        if (original == null) return null;
        if (original.loadState == AudioDataLoadState.Unloaded) original.LoadAudioData();
        int channels = original.channels;
        int frames = original.samples;
        if (frames <= 0 || channels <= 0) return original;
        var data = new float[frames * channels];
        if (!original.GetData(data, 0)) return original;
        int length = Mathf.Clamp(Mathf.RoundToInt(seconds * original.frequency), 1, frames);
        // Select the most energetic window using a running sum.
        double energy = 0, best = -1;
        int start = 0;
        for (int frame = 0; frame < frames; frame++)
        {
            for (int c = 0; c < channels; c++)
            {
                float sample = data[frame * channels + c];
                energy += sample * sample;
                if (frame >= length)
                {
                    float old = data[(frame - length) * channels + c];
                    energy -= old * old;
                }
            }
            if (frame >= length - 1 && energy > best)
            {
                best = energy;
                start = frame - length + 1;
            }
        }
        var samples = new float[length * channels];
        int fade = Mathf.Min(length / 2, Mathf.Max(1, original.frequency / 200));
        for (int frame = 0; frame < length; frame++)
        {
            int input = start + (reverse ? length - 1 - frame : frame);
            float gain = Mathf.Min(1f, Mathf.Min(frame, length - 1 - frame) / (float)fade);
            for (int c = 0; c < channels; c++)
                samples[frame * channels + c] = data[input * channels + c] * gain;
        }
        if (normalize)
        {
            double sampleEnergy = 0;
            foreach (float sample in samples) sampleEnergy += sample * sample;
            float rms = Mathf.Sqrt((float)(sampleEnergy / Mathf.Max(1, samples.Length)));
            float gain = Mathf.Min(4f, 0.0708f / Mathf.Max(0.000001f, rms));
            for (int i = 0; i < samples.Length; i++)
            {
                float value = samples[i] * gain;
                float magnitude = Mathf.Abs(value);
                if (magnitude > 0.6f)
                    value = Mathf.Sign(value) * (0.6f + 0.15f * (float)System.Math.Tanh((magnitude - 0.6f) / 0.15f));
                samples[i] = value;
            }
        }
        var clip = AudioClip.Create(original.name + (reverse ? " reverse" : " excerpt"),
            length, channels, original.frequency, false);
        clip.SetData(samples, 0);
        return clip;
    }
}
