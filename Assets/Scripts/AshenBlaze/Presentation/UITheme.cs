using UnityEngine;

/// <summary>
/// 界面皮肤：像素风——纯色块、硬边、点采样，不用任何图片资源。
/// 深灰底 + 灰烬橙点缀。
/// </summary>
public static class UITheme
{
    public static readonly Color Accent = new Color(0.98f, 0.74f, 0.32f);
    public static readonly Color AccentSoft = new Color(1f, 0.87f, 0.60f);
    public static readonly Color Text = new Color(0.93f, 0.91f, 0.87f);
    public static readonly Color TextDim = new Color(0.66f, 0.63f, 0.58f);
    public static readonly Color Good = new Color(0.56f, 0.85f, 0.52f);
    public static readonly Color Bad = new Color(0.95f, 0.45f, 0.38f);
    public static readonly Color Border = new Color(0.03f, 0.03f, 0.03f, 0.92f);

    public static Texture2D PanelTex, BtnTex, BtnHoverTex, BtnDownTex, BtnOffTex, AccentTex;

    static bool ready;

    public static void Init()
    {
        if (ready) return;

        PanelTex = Flat(new Color(0.105f, 0.098f, 0.090f, 0.97f));
        BtnTex = Flat(new Color(0.205f, 0.192f, 0.174f, 0.99f));
        BtnHoverTex = Flat(new Color(0.305f, 0.278f, 0.232f, 1f));
        BtnDownTex = Flat(new Color(0.380f, 0.300f, 0.175f, 1f));
        BtnOffTex = Flat(new Color(0.130f, 0.124f, 0.116f, 0.85f));
        AccentTex = Flat(new Color(0.960f, 0.710f, 0.310f, 0.96f));

        ready = true;
    }

    static Texture2D Flat(Color c)
    {
        var t = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        t.wrapMode = TextureWrapMode.Clamp;
        t.filterMode = FilterMode.Point;   // 像素风：不要线性过滤
        t.SetPixel(0, 0, c);
        t.Apply();
        return t;
    }
}
