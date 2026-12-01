using UnityEngine;
using UnityEngine.UI;

public static class UIFactory
{
    public static Font UiFont;

    public static void InitFont()
    {
        UiFont = UnityEngine.Font.CreateDynamicFontFromOSFont(
            new[] { "Microsoft YaHei UI", "Microsoft YaHei", "SimHei", "Arial" }, 20);
        if (UiFont == null) UiFont = Resources.GetBuiltinResource<Font>("Arial.ttf");
    }

    public static GameObject Node(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go;
    }

    public static Image Img(Transform parent, string name, Color color, Sprite sprite, bool raycast = false)
    {
        var go = Node(name, parent);
        go.AddComponent<CanvasRenderer>();
        var img = go.AddComponent<Image>();
        img.color = color;
        if (sprite != null)
        {
            img.sprite = sprite;
            img.type = Image.Type.Simple;
        }
        img.raycastTarget = raycast;
        return img;
    }

    public static Text Label(Transform parent, string name, string content, int size, Color color, TextAnchor anchor)
    {
        var go = Node(name, parent);
        go.AddComponent<CanvasRenderer>();
        var t = go.AddComponent<Text>();
        t.font = UiFont;
        t.text = content;
        t.fontSize = size;
        t.color = color;
        t.alignment = anchor;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        t.supportRichText = true;
        return t;
    }

    public static Button Btn(Transform parent, string name, string label, Color bg, Color fg, int fontSize)
    {
        var img = Img(parent, name, bg, ShapeFactory.Square, true);
        var btn = img.gameObject.AddComponent<Button>();
        btn.targetGraphic = img;
        var cb = btn.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = new Color(1.18f, 1.18f, 1.18f, 1f);
        cb.pressedColor = new Color(0.78f, 0.78f, 0.78f, 1f);
        cb.selectedColor = Color.white;
        cb.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.5f);
        btn.colors = cb;

        var t = Label(img.transform, "label", label, fontSize, fg, TextAnchor.MiddleCenter);
        Stretch(t.rectTransform, 4f, 2f, 4f, 2f);
        return btn;
    }

    public static RectTransform Stretch(RectTransform rt, float left, float bottom, float right, float top)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = new Vector2(left, bottom);
        rt.offsetMax = new Vector2(-right, -top);
        return rt;
    }

    public static RectTransform Fill(RectTransform rt)
    {
        return Stretch(rt, 0f, 0f, 0f, 0f);
    }

    public static RectTransform TopBar(RectTransform rt, float height)
    {
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = new Vector2(0f, height);
        return rt;
    }

    public static RectTransform Place(RectTransform rt, Vector2 anchor, Vector2 pivot, float x, float y, float w, float h)
    {
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = pivot;
        rt.anchoredPosition = new Vector2(x, y);
        rt.sizeDelta = new Vector2(w, h);
        return rt;
    }

    public static void SetTextAlpha(Text t, float a)
    {
        if (t == null) return;
        var c = t.color;
        t.color = new Color(c.r, c.g, c.b, a);
    }
}
