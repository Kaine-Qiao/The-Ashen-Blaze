using System.Collections.Generic;
using UnityEngine;

public static class ShapeFactory
{
    static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();

    public static Sprite Square { get { return Get("square", () => MakeRoundedSquare(64, 12, false, 0f)); } }
    public static Sprite SquareLeft { get { return Get("square_left", () => MakeRoundedSquare(64, 12, true, 0f)); } }
    public static Sprite Frame { get { return Get("frame", () => MakeRoundedSquare(64, 12, false, 4f)); } }
    public static Sprite Circle { get { return Get("circle", () => MakeCircle(64)); } }
    public static Sprite Glow { get { return Get("glow", () => MakeGlow(128)); } }
    public static Sprite Ring { get { return Get("ring", () => MakeRing(128)); } }
    public static Sprite Triangle { get { return Get("triangle", () => MakePolygon(64, 3, 0f)); } }
    public static Sprite Diamond { get { return Get("diamond", () => MakePolygon(64, 4, 0f)); } }
    public static Sprite Hexagon { get { return Get("hex", () => MakePolygon(64, 6, 90f)); } }
    public static Sprite Pixel { get { return Get("pixel", () => MakePixel()); } }

    static Sprite Get(string key, System.Func<Sprite> maker)
    {
        Sprite s;
        if (!Cache.TryGetValue(key, out s))
        {
            s = maker();
            Cache[key] = s;
        }
        return s;
    }

    static Texture2D NewTex(int w, int h)
    {
        var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
        t.filterMode = FilterMode.Bilinear;
        t.wrapMode = TextureWrapMode.Clamp;
        var px = new Color32[w * h];
        t.SetPixels32(px);
        return t;
    }

    static Sprite ToSprite(Texture2D t, Vector2 pivot)
    {
        t.Apply();
        return Sprite.Create(t, new Rect(0, 0, t.width, t.height), pivot, t.width, 0, SpriteMeshType.FullRect);
    }

    static float SdfBox(float px, float py, float bx, float by)
    {
        float dx = Mathf.Abs(px) - bx;
        float dy = Mathf.Abs(py) - by;
        float ox = Mathf.Max(dx, 0f);
        float oy = Mathf.Max(dy, 0f);
        return Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(dx, dy), 0f);
    }

    static Sprite MakeRoundedSquare(int size, int radius, bool leftPivot, float stroke)
    {
        var t = NewTex(size, size);
        float half = size * 0.5f;
        float r = radius;
        float bx = half - r - 1f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float px = x - half + 0.5f;
                float py = y - half + 0.5f;
                float d = SdfBox(px, py, bx, bx) - r;
                float a;
                if (stroke > 0f)
                {
                    a = Mathf.Clamp01(0.5f - (Mathf.Abs(d) - stroke * 0.5f));
                }
                else
                {
                    a = Mathf.Clamp01(0.5f - d);
                }
                t.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        return ToSprite(t, leftPivot ? new Vector2(0f, 0.5f) : new Vector2(0.5f, 0.5f));
    }

    static Sprite MakeCircle(int size)
    {
        var t = NewTex(size, size);
        float half = size * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float px = x - half + 0.5f;
                float py = y - half + 0.5f;
                float d = Mathf.Sqrt(px * px + py * py) - (half - 1f);
                float a = Mathf.Clamp01(0.5f - d);
                t.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        return ToSprite(t, new Vector2(0.5f, 0.5f));
    }

    static Sprite MakeGlow(int size)
    {
        var t = NewTex(size, size);
        float half = size * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float px = x - half + 0.5f;
                float py = y - half + 0.5f;
                float r = Mathf.Sqrt(px * px + py * py) / half;
                float a = Mathf.Clamp01(1f - r);
                a = a * a;
                t.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        return ToSprite(t, new Vector2(0.5f, 0.5f));
    }

    static Sprite MakeRing(int size)
    {
        var t = NewTex(size, size);
        float half = size * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float px = x - half + 0.5f;
                float py = y - half + 0.5f;
                float r = Mathf.Sqrt(px * px + py * py);
                float d = Mathf.Abs(r - (half - 2.5f));
                float a = Mathf.Clamp01(1.2f - d);
                t.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        return ToSprite(t, new Vector2(0.5f, 0.5f));
    }

    static Sprite MakePolygon(int size, int sides, float rotationDeg)
    {
        var t = NewTex(size, size);
        float half = size * 0.5f;
        var verts = new Vector2[sides];
        float radius = half - 2f;
        for (int i = 0; i < sides; i++)
        {
            float ang = (rotationDeg + i * 360f / sides) * Mathf.Deg2Rad;
            verts[i] = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * radius;
        }
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                var p = new Vector2(x - half + 0.5f, y - half + 0.5f);
                float d = PolygonSdf(p, verts);
                float a = Mathf.Clamp01(0.5f - d);
                t.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        return ToSprite(t, new Vector2(0.5f, 0.5f));
    }

    static float PolygonSdf(Vector2 p, Vector2[] v)
    {
        float d = Vector2.Dot(p - v[0], p - v[0]);
        float s = 1f;
        for (int i = 0, j = v.Length - 1; i < v.Length; j = i, i++)
        {
            Vector2 e = v[j] - v[i];
            Vector2 w = p - v[i];
            float dotEe = Vector2.Dot(e, e);
            float t = dotEe > 0.00001f ? Mathf.Clamp01(Vector2.Dot(w, e) / dotEe) : 0f;
            Vector2 b = w - e * t;
            d = Mathf.Min(d, Vector2.Dot(b, b));
            bool c1 = p.y >= v[i].y;
            bool c2 = p.y < v[j].y;
            bool c3 = e.x * w.y > e.y * w.x;
            if ((c1 && c2 && c3) || (!c1 && !c2 && !c3)) s = -s;
        }
        return s * Mathf.Sqrt(d);
    }

    static Sprite MakePixel()
    {
        var t = NewTex(4, 4);
        for (int y = 0; y < 4; y++)
            for (int x = 0; x < 4; x++)
                t.SetPixel(x, y, Color.white);
        t.Apply();
        return Sprite.Create(t, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f, 0, SpriteMeshType.FullRect);
    }

    public static Sprite MakeGrid(int cols, int rows, int ppu)
    {
        int w = cols * ppu;
        int h = rows * ppu;
        var t = NewTex(w, h);
        Color line = new Color(0.30f, 0.72f, 1f, 0.055f);
        Color border = new Color(0.30f, 0.86f, 1f, 0.22f);
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                Color c = new Color(0.06f, 0.10f, 0.18f, 0.20f);
                bool isLine = (x % ppu == 0) || (y % ppu == 0);
                if (isLine) c = line;
                bool isBorder = x == 0 || y == 0 || x == w - 1 || y == h - 1;
                if (isBorder) c = border;
                t.SetPixel(x, y, c);
            }
        }
        t.Apply();
        return Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), ppu, 0, SpriteMeshType.FullRect);
    }

    public static Sprite MakeSoftLine()
    {
        var t = NewTex(8, 8);
        for (int y = 0; y < 8; y++)
            for (int x = 0; x < 8; x++)
                t.SetPixel(x, y, Color.white);
        t.Apply();
        return Sprite.Create(t, new Rect(0, 0, 8, 8), new Vector2(0.5f, 0.5f), 8f, 0, SpriteMeshType.FullRect);
    }
}
