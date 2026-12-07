using UnityEngine;

/// <summary>
/// 全部声音都由代码合成，不依赖任何音频资源文件。
/// 风格：沙漠/灰烬题材——低沉的建造闷响、弓弦、炮击、爆裂，
/// 短促的界面提示音，外加一层很轻的低频风声当环境音。
/// </summary>
public class GameAudio : MonoBehaviour
{
    public static GameAudio I { get; private set; }

    const int Rate = 44100;

    AudioSource sfx;
    AudioSource ambient;

    AudioClip clipClick, clipBuild, clipUpgrade, clipSpawn, clipArrow, clipCannon,
              clipBoom, clipHit, clipDeath, clipError, clipVictory, clipDefeat, clipWind;

    float nextHit, nextArrow, nextCannon, nextDeath;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        if (I != null) return;
        var go = new GameObject("GameAudio");
        Object.DontDestroyOnLoad(go);
        go.AddComponent<GameAudio>();
    }

    void Awake()
    {
        if (I != null && I != this) { Destroy(gameObject); return; }
        I = this;

        // 场景里没有 AudioListener 时补一个，否则什么都听不见
        if (Object.FindObjectOfType<AudioListener>() == null)
            gameObject.AddComponent<AudioListener>();

        sfx = gameObject.AddComponent<AudioSource>();
        sfx.playOnAwake = false;
        sfx.loop = false;
        sfx.spatialBlend = 0f;
        sfx.volume = 0.85f;

        ambient = gameObject.AddComponent<AudioSource>();
        ambient.playOnAwake = false;
        ambient.loop = true;
        ambient.spatialBlend = 0f;
        ambient.volume = 0.13f;

        BuildClips();
        ambient.clip = clipWind;
        Refresh();
    }

    void Start()
    {
        Refresh();
        if (ambient.clip != null && !ambient.isPlaying) ambient.Play();
    }

    /// <summary>设置里切换音效 / 环境音后调用</summary>
    public void Refresh()
    {
        if (sfx != null) sfx.volume = GameSettings.Sfx ? 0.85f : 0f;
        if (ambient == null) return;

        ambient.volume = GameSettings.Ambient ? 0.13f : 0f;
        if (GameSettings.Ambient)
        {
            if (ambient.clip != null && !ambient.isPlaying) ambient.Play();
        }
        else if (ambient.isPlaying)
        {
            ambient.Pause();
        }
    }

    // ------------------------------------------------------------------ 对外接口

    public static void Click() { var a = I; if (a != null) a.Play(a.clipClick, 0.55f); }
    public static void Build() { var a = I; if (a != null) a.Play(a.clipBuild, 0.60f); }
    public static void Upgrade() { var a = I; if (a != null) a.Play(a.clipUpgrade, 0.55f); }
    public static void Spawn() { var a = I; if (a != null) a.Play(a.clipSpawn, 0.32f); }
    public static void Error() { var a = I; if (a != null) a.Play(a.clipError, 0.45f); }
    public static void Victory() { var a = I; if (a != null) a.Play(a.clipVictory, 0.70f); }
    public static void Defeat() { var a = I; if (a != null) a.Play(a.clipDefeat, 0.70f); }

    public static void Arrow()
    {
        var a = I; if (a == null) return;
        if (Time.unscaledTime < a.nextArrow) return;
        a.nextArrow = Time.unscaledTime + 0.045f;
        a.Play(a.clipArrow, 0.34f);
    }

    public static void Cannon()
    {
        var a = I; if (a == null) return;
        if (Time.unscaledTime < a.nextCannon) return;
        a.nextCannon = Time.unscaledTime + 0.06f;
        a.Play(a.clipCannon, 0.50f);
    }

    public static void Hit()
    {
        var a = I; if (a == null) return;
        if (Time.unscaledTime < a.nextHit) return;
        a.nextHit = Time.unscaledTime + 0.10f;
        a.Play(a.clipHit, 0.20f);
    }

    public static void Explosion() { var a = I; if (a != null) a.Play(a.clipBoom, 0.65f); }

    public static void Death()
    {
        var a = I; if (a == null) return;
        if (Time.unscaledTime < a.nextDeath) return;
        a.nextDeath = Time.unscaledTime + 0.06f;
        a.Play(a.clipDeath, 0.30f);
    }

    void Play(AudioClip c, float vol)
    {
        if (c == null || sfx == null || !GameSettings.Sfx) return;
        sfx.PlayOneShot(c, Mathf.Clamp01(vol));
    }

    // ------------------------------------------------------------------ 合成

    void BuildClips()
    {
        clipClick = Sweep("ui_click", 0.045f, 1500f, 900f, 0.20f, 1);
        clipBuild = Boom("build", 0.24f, 0.30f);
        clipUpgrade = Chord("upgrade", new[] { 660f, 880f, 1174f }, 0.085f, 0.16f);
        clipSpawn = Sweep("spawn", 0.10f, 520f, 820f, 0.15f, 2);
        clipArrow = Sweep("arrow", 0.07f, 1600f, 700f, 0.14f, 3);
        clipCannon = Boom("cannon", 0.34f, 0.30f);
        clipBoom = Boom("boom", 0.60f, 0.40f);
        clipHit = Sweep("hit", 0.05f, 2000f, 1200f, 0.10f, 3);
        clipDeath = Sweep("death", 0.16f, 380f, 120f, 0.16f, 2);
        clipError = Sweep("error", 0.13f, 170f, 150f, 0.13f, 1);
        clipVictory = Chord("victory", new[] { 523f, 659f, 784f, 1047f }, 0.13f, 0.18f);
        clipDefeat = Chord("defeat", new[] { 392f, 311f, 262f }, 0.20f, 0.18f);
        clipWind = Wind(8f);
    }

    static AudioClip Make(string name, float[] data)
    {
        var clip = AudioClip.Create(name, data.Length, 1, Rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    /// <summary>单音扫频：0 正弦 1 方波 2 三角 3 噪声</summary>
    static AudioClip Sweep(string name, float dur, float f0, float f1, float vol, int wave)
    {
        int n = Mathf.Max(32, Mathf.CeilToInt(Rate * dur));
        var d = new float[n];
        var rnd = new System.Random(name.GetHashCode());
        float phase = 0f;
        float amp = Rate * 0.004f;

        for (int i = 0; i < n; i++)
        {
            float t = (float)i / n;
            float f = Mathf.Lerp(f0, f1, t);
            phase += f / Rate;
            phase -= Mathf.Floor(phase);

            float s;
            if (wave == 1) s = phase < 0.5f ? 1f : -1f;
            else if (wave == 2) s = 4f * Mathf.Abs(phase - 0.5f) - 1f;
            else if (wave == 3) s = (float)(rnd.NextDouble() * 2.0 - 1.0);
            else s = Mathf.Sin(phase * Mathf.PI * 2f);

            float env = Mathf.Min(1f, i / amp) * Mathf.Pow(1f - t, 1.5f);
            d[i] = s * vol * env;
        }
        return Make(name, d);
    }

    /// <summary>低频爆炸/闷响：噪声低通 + 下滑的低音</summary>
    static AudioClip Boom(string name, float dur, float vol)
    {
        int n = Mathf.Max(32, Mathf.CeilToInt(Rate * dur));
        var d = new float[n];
        var rnd = new System.Random(name.GetHashCode());
        float lp = 0f, phase = 0f;

        for (int i = 0; i < n; i++)
        {
            float t = (float)i / n;
            float noise = (float)(rnd.NextDouble() * 2.0 - 1.0);
            lp += (noise - lp) * 0.09f;

            phase += Mathf.Lerp(130f, 42f, t) / Rate;
            float body = Mathf.Sin(phase * Mathf.PI * 2f) * 0.7f;

            float env = Mathf.Pow(1f - t, 2.2f) * Mathf.Min(1f, i / (Rate * 0.004f));
            d[i] = (lp * 1.5f + body) * env * vol;
        }
        return Make(name, d);
    }

    /// <summary>一串音符，最后一个拉长一点当收尾</summary>
    static AudioClip Chord(string name, float[] notes, float step, float vol)
    {
        int stepN = Mathf.CeilToInt(Rate * step);
        int tail = Mathf.CeilToInt(Rate * 0.3f);
        int total = stepN * notes.Length + tail;
        var d = new float[total];

        for (int k = 0; k < notes.Length; k++)
        {
            int off = k * stepN;
            float dur = (k == notes.Length - 1) ? 0.3f : step * 0.92f;
            int n = Mathf.CeilToInt(Rate * dur);
            float phase = 0f;

            for (int i = 0; i < n && off + i < total; i++)
            {
                float t = (float)i / n;
                phase += notes[k] / Rate;
                phase -= Mathf.Floor(phase);

                float s = Mathf.Sin(phase * Mathf.PI * 2f) + (phase < 0.5f ? 0.18f : -0.18f);
                float env = Mathf.Min(1f, i / (Rate * 0.006f)) * Mathf.Pow(1f - t, 1.2f);
                d[off + i] += s * vol * env;
            }
        }
        return Make(name, d);
    }

    /// <summary>环境风声：双层低通噪声 + 缓慢起伏，首尾交叉淡化保证循环无缝</summary>
    static AudioClip Wind(float seconds)
    {
        int n = Mathf.CeilToInt(Rate * seconds);
        var d = new float[n];
        var rnd = new System.Random(2024);
        float lp = 0f, lp2 = 0f;

        for (int i = 0; i < n; i++)
        {
            float noise = (float)(rnd.NextDouble() * 2.0 - 1.0);
            lp += (noise - lp) * 0.020f;
            lp2 += (lp - lp2) * 0.060f;

            float lfo = 0.55f + 0.45f * Mathf.Sin(2f * Mathf.PI * 3f * i / n);
            d[i] = lp2 * 2.8f * lfo;
        }

        // 循环接缝交叉淡化
        int cf = Mathf.Min(Rate / 2, n / 4);
        for (int i = 0; i < cf; i++)
        {
            float k = (float)i / cf;
            d[i] = d[i] * k + d[n - cf + i] * (1f - k);
        }

        var trimmed = new float[n - cf];
        System.Array.Copy(d, trimmed, trimmed.Length);
        return Make("wind", trimmed);
    }
}
