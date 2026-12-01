using UnityEngine;

public class WorldBar : MonoBehaviour
{
    SpriteRenderer bg;
    SpriteRenderer fill;
    float width;
    float height;
    bool visible;

    public static WorldBar Create(Transform parent, float width, float yOffset, Color color, float parentScale)
    {
        var go = new GameObject("Bar");
        go.transform.SetParent(parent, false);
        float inv = parentScale > 0.001f ? 1f / parentScale : 1f;
        go.transform.localScale = Vector3.one * inv;
        go.transform.localPosition = new Vector3(0f, yOffset * inv, 0f);
        var bar = go.AddComponent<WorldBar>();
        bar.width = width;
        bar.height = 0.055f;

        bar.bg = MakePart(go.transform, "bg", new Color(0f, 0f, 0f, 0.72f), 6000);
        bar.bg.transform.localScale = new Vector3(width + 0.035f, bar.height + 0.028f, 1f);

        bar.fill = MakePart(go.transform, "fill", color, 6001);
        bar.Set(1f);
        go.SetActive(false);
        return bar;
    }

    static SpriteRenderer MakePart(Transform parent, string name, Color color, int order)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = ShapeFactory.Pixel;
        sr.color = color;
        sr.sortingOrder = order;
        return sr;
    }

    public void Set(float pct)
    {
        pct = Mathf.Clamp01(pct);
        fill.transform.localScale = new Vector3(Mathf.Max(0.0001f, width * pct), height, 1f);
        fill.transform.localPosition = new Vector3(-width * 0.5f + width * pct * 0.5f, 0f, 0f);
    }

    public void SetVisible(bool v)
    {
        if (visible == v) return;
        visible = v;
        gameObject.SetActive(v);
    }
}
