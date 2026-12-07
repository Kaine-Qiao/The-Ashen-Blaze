using UnityEngine;

/// <summary>
/// 设置项：分辨率、全屏、镜头速度、网格、血条、粒子。
/// 存在 PlayerPrefs 里，下次启动自动读回。
/// </summary>
public static class GameSettings
{
    public static readonly Vector2Int[] Resolutions =
    {
        new Vector2Int(1280, 720),
        new Vector2Int(1600, 900),
        new Vector2Int(1920, 1080),
        new Vector2Int(2560, 1440)
    };

    public static int ResolutionIndex = 2;   // 1920×1080
    public static bool Fullscreen = true;
    public static float CameraSpeed = 1f;    // 0.7 慢 / 1 标准 / 1.5 快
    public static bool ShowGrid = true;
    public static bool ShowHealthBars = true;
    public static bool Particles = true;
    public static bool Sfx = true;          // 音效
    public static bool Ambient = true;      // 环境风声
    public static bool Pixelation = true;   // 像素风画面

    const string P = "blz_";

    public static void Load()
    {
        ResolutionIndex = Mathf.Clamp(PlayerPrefs.GetInt(P + "res", 2), 0, Resolutions.Length - 1);
        Fullscreen = PlayerPrefs.GetInt(P + "full", 1) == 1;
        CameraSpeed = PlayerPrefs.GetFloat(P + "cam", 1f);
        ShowGrid = PlayerPrefs.GetInt(P + "grid", 1) == 1;
        ShowHealthBars = PlayerPrefs.GetInt(P + "hp", 1) == 1;
        Particles = PlayerPrefs.GetInt(P + "fx", 1) == 1;
        Sfx = PlayerPrefs.GetInt(P + "sfx", 1) == 1;
        Ambient = PlayerPrefs.GetInt(P + "amb", 1) == 1;
        Pixelation = PlayerPrefs.GetInt(P + "px", 1) == 1;

        ApplyExtras();
    }

    public static void Save()
    {
        PlayerPrefs.SetInt(P + "res", ResolutionIndex);
        PlayerPrefs.SetInt(P + "full", Fullscreen ? 1 : 0);
        PlayerPrefs.SetFloat(P + "cam", CameraSpeed);
        PlayerPrefs.SetInt(P + "grid", ShowGrid ? 1 : 0);
        PlayerPrefs.SetInt(P + "hp", ShowHealthBars ? 1 : 0);
        PlayerPrefs.SetInt(P + "fx", Particles ? 1 : 0);
        PlayerPrefs.SetInt(P + "sfx", Sfx ? 1 : 0);
        PlayerPrefs.SetInt(P + "amb", Ambient ? 1 : 0);
        PlayerPrefs.SetInt(P + "px", Pixelation ? 1 : 0);
        PlayerPrefs.Save();
    }

    /// <summary>改分辨率 / 全屏（只在用户点的时候调用，避免启动就被改窗口）</summary>
    public static void ApplyResolution()
    {
        var r = Resolutions[Mathf.Clamp(ResolutionIndex, 0, Resolutions.Length - 1)];
        Screen.SetResolution(r.x, r.y, Fullscreen);
    }

    static GridRenderer cachedGrid;

    /// <summary>网格、像素风这类不需要重建画面的开关</summary>
    public static void ApplyExtras()
    {
        if (cachedGrid == null)
        {
            var grids = Object.FindObjectsOfType<GridRenderer>(true);
            if (grids != null && grids.Length > 0) cachedGrid = grids[0];
        }
        if (cachedGrid != null) cachedGrid.gameObject.SetActive(ShowGrid);

        var cam = Camera.main;
        if (cam != null)
        {
            var px = cam.GetComponent<PixelArt>();
            if (px == null) px = PixelArt.Ensure(cam);
            if (px != null) px.Refresh();
        }
    }

    /// <summary>音效开关变化后让声音系统重新应用音量</summary>
    public static void ApplyAudio()
    {
        if (GameAudio.I != null) GameAudio.I.Refresh();
    }

    public static void ResetToDefault()
    {
        ResolutionIndex = 2;
        Fullscreen = true;
        CameraSpeed = 1f;
        ShowGrid = true;
        ShowHealthBars = true;
        Particles = true;
        Sfx = true;
        Ambient = true;
        Pixelation = true;
        Save();
        ApplyExtras();
        ApplyAudio();
        ApplyResolution();
    }
}
