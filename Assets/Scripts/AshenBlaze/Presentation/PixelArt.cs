using UnityEngine;

/// <summary>
/// 像素风画面：场景先画到一张按整数倍缩小的小贴图上（点采样），再整数倍放大回屏幕。
/// 整数倍是为了让每个“美术像素”大小一致，不会出现忽大忽小的马赛克。
/// </summary>
[RequireComponent(typeof(Camera))]
public class PixelArt : MonoBehaviour
{
    public static PixelArt I { get; private set; }

    /// <summary>想要的目标纵向像素数，决定方块颗粒有多大（越大越细）</summary>
    public int targetHeight = 400;

    /// <summary>放大倍数上限，防止高分屏上颗粒过粗</summary>
    public int maxScale = 4;

    /// <summary>色阶量化档数，小于 2 表示不量化（量化容易产生色带，默认关）</summary>
    public float colorLevels = 0f;

    Material mat;

    public static PixelArt Ensure(Camera cam)
    {
        if (cam == null) return null;
        if (cam.GetComponent<PixelArt>() == null) cam.gameObject.AddComponent<PixelArt>();
        return I;
    }

    void Awake()
    {
        I = this;

        // 关掉抗锯齿：像素风要的就是硬边，抗锯齿会把方块边缘糊开
        var cam = GetComponent<Camera>();
        if (cam != null)
        {
            cam.allowMSAA = false;
            cam.allowHDR = false;
        }
        if (QualitySettings.antiAliasing != 0) QualitySettings.antiAliasing = 0;

        var sh = Shader.Find("AshenBlaze/Pixelate");
        if (sh != null) mat = new Material(sh) { name = "PixelateFx" };
    }

    int Scale
    {
        get
        {
            int s = Mathf.RoundToInt(Screen.height / (float)Mathf.Max(120, targetHeight));
            return Mathf.Clamp(s, 1, Mathf.Max(1, maxScale));
        }
    }

    void OnRenderImage(RenderTexture src, RenderTexture dst)
    {
        if (src == null || dst == null)
        {
            if (src != null) Graphics.Blit(src, dst);
            return;
        }

        int scale = Scale;
        if (!GameSettings.Pixelation || scale <= 1)
        {
            Graphics.Blit(src, dst);
            return;
        }

        int w = Mathf.Max(64, Screen.width / scale);
        int h = Mathf.Max(64, Screen.height / scale);

        RenderTexture low = RenderTexture.GetTemporary(w, h, 0, src.format);
        if (low == null)
        {
            Graphics.Blit(src, dst);
            return;
        }

        low.filterMode = FilterMode.Point;
        low.wrapMode = TextureWrapMode.Clamp;
        Graphics.Blit(src, low);

        if (mat != null && colorLevels >= 2f)
        {
            mat.SetFloat("_Levels", colorLevels);
            Graphics.Blit(low, dst, mat);
        }
        else
        {
            Graphics.Blit(low, dst);
        }

        RenderTexture.ReleaseTemporary(low);
    }

    /// <summary>设置里开关像素风后调用</summary>
    public void Refresh()
    {
        enabled = GameSettings.Pixelation;
    }
}
