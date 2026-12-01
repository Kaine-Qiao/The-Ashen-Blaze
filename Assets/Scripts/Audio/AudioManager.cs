using System.Collections.Generic;
using UnityEngine;

public static class AudioManager
{
    static AudioSource source;
    static float masterVolume = 0.7f;
    static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();

    public static void Init(GameObject host)
    {
        if (source != null) return;
        var go = new GameObject("Audio");
        go.transform.SetParent(host.transform, false);
        source = go.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;
        source.volume = masterVolume;
    }

    public static void SetMasterVolume(float v)
    {
        masterVolume = Mathf.Clamp01(v);
        if (source != null) source.volume = masterVolume;
    }

    public static void Play(string id, float volume = 1f)
    {
        if (source == null) return;
        AudioClip clip;
        if (!clips.TryGetValue(id, out clip))
        {
            clip = Build(id);
            clips[id] = clip;
        }
        if (clip != null) source.PlayOneShot(clip, volume);
    }

    static AudioClip Build(string id)
    {
        switch (id)
        {
            case "shoot":
                return Make("shoot", 0.07f, t => Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(1400f, 700f, t / 0.07f) * t) * Mathf.Exp(-t * 45f) * 0.35f);
            case "hit":
                return Make("hit", 0.06f, t => (Random.value * 2f - 1f) * Mathf.Exp(-t * 70f) * 0.25f);
            case "boom":
                return Make("boom", 0.32f, t => ((Random.value * 2f - 1f) * 0.7f + Mathf.Sin(t * 90f) * 0.3f) * Mathf.Exp(-t * 9f) * 0.5f);
            case "build":
                return Make("build", 0.18f, t =>
                {
                    float f = t < 0.09f ? 520f : 780f;
                    return Mathf.Sin(2f * Mathf.PI * f * t) * Mathf.Exp(-t * 12f) * 0.3f;
                });
            case "upgrade":
                return Make("upgrade", 0.26f, t => Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(620f, 1300f, t / 0.26f) * t) * Mathf.Exp(-t * 7f) * 0.3f);
            case "leak":
                return Make("leak", 0.4f, t => Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(420f, 140f, t / 0.4f) * t) * Mathf.Exp(-t * 5f) * 0.4f);
            case "wave":
                return Make("wave", 0.55f, t =>
                {
                    float f = (Mathf.Floor(t / 0.14f) % 2f) < 1f ? 660f : 880f;
                    return Mathf.Sin(2f * Mathf.PI * f * t) * Mathf.Exp(-t * 4.5f) * 0.25f;
                });
            case "win":
                return Make("win", 0.8f, t =>
                {
                    float[] notes = { 523f, 659f, 784f, 1046f };
                    int i = Mathf.Clamp((int)(t / 0.2f), 0, 3);
                    return Mathf.Sin(2f * Mathf.PI * notes[i] * t) * Mathf.Exp(-t * 2.5f) * 0.28f;
                });
            case "lose":
                return Make("lose", 0.9f, t =>
                {
                    float[] notes = { 400f, 320f, 240f };
                    int i = Mathf.Clamp((int)(t / 0.3f), 0, 2);
                    return Mathf.Sin(2f * Mathf.PI * notes[i] * t) * Mathf.Exp(-t * 2f) * 0.3f;
                });
            case "click":
                return Make("click", 0.05f, t => Mathf.Sin(2f * Mathf.PI * 900f * t) * Mathf.Exp(-t * 60f) * 0.2f);
            case "spawn":
                return Make("spawn", 0.12f, t => Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(300f, 220f, t / 0.12f) * t) * Mathf.Exp(-t * 22f) * 0.22f);
            case "demolish":
                return Make("demolish", 0.28f, t => Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(500f, 160f, t / 0.28f) * t) * Mathf.Exp(-t * 10f) * 0.28f);
            case "error":
                return Make("error", 0.14f, t => Mathf.Sin(2f * Mathf.PI * 180f * t) * Mathf.Exp(-t * 18f) * 0.24f);
            case "tech":
                return Make("tech", 0.34f, t => Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(520f, 1040f, t / 0.34f) * t) * Mathf.Exp(-t * 6f) * 0.24f);
            default:
                return null;
        }
    }

    static AudioClip Make(string name, float duration, System.Func<float, float> sample)
    {
        const int rate = 44100;
        int count = Mathf.Max(1, Mathf.RoundToInt(duration * rate));
        var data = new float[count];
        for (int i = 0; i < count; i++)
        {
            float t = (float)i / rate;
            data[i] = Mathf.Clamp(sample(t), -1f, 1f);
        }
        var clip = AudioClip.Create(name, count, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
