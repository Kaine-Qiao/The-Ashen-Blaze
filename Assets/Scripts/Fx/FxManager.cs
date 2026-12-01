using System.Collections;
using UnityEngine;

public class FxManager : MonoBehaviour
{
    public static FxManager Instance;

    Camera cam;
    Coroutine shakeRoutine;
    Vector3 shakeBase;

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        cam = Camera.main;
    }

    public void DamageText(Vector3 pos, string text, Color color, int size = 24)
    {
        var go = new GameObject("dmg");
        go.transform.SetParent(transform, false);
        go.transform.position = pos + new Vector3(Random.Range(-0.18f, 0.18f), Random.Range(0f, 0.18f), 0f);
        var tm = go.AddComponent<TextMesh>();
        tm.text = text;
        tm.font = UIFactory.UiFont;
        tm.fontSize = size * 2;
        tm.characterSize = 0.06f;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.alignment = TextAlignment.Center;
        tm.color = color;
        var mr = go.GetComponent<MeshRenderer>();
        mr.sharedMaterial = UIFactory.UiFont.material;
        mr.sortingOrder = 30;
        StartCoroutine(AnimateText(go, tm));
    }

    IEnumerator AnimateText(GameObject go, TextMesh tm)
    {
        float t = 0f;
        Color c0 = tm.color;
        Vector3 p0 = go.transform.position;
        while (t < 0.75f)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / 0.75f);
            go.transform.position = p0 + new Vector3(0f, 0.9f * k, 0f);
            tm.color = new Color(c0.r, c0.g, c0.b, 1f - k * k);
            yield return null;
        }
        Destroy(go);
    }

    public void Burst(Vector3 pos, Color color, int count = 8, float speed = 3f, float size = 0.13f)
    {
        for (int i = 0; i < count; i++)
        {
            var go = new GameObject("spark");
            go.transform.SetParent(transform, false);
            go.transform.position = pos;
            go.transform.localScale = Vector3.one * size;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = ShapeFactory.Circle;
            sr.color = color;
            sr.sortingOrder = 12;
            float ang = Random.Range(0f, Mathf.PI * 2f);
            Vector3 vel = new Vector3(Mathf.Cos(ang), Mathf.Sin(ang), 0f) * Random.Range(speed * 0.4f, speed);
            StartCoroutine(AnimateSpark(go, sr, vel, color));
        }
    }

    IEnumerator AnimateSpark(GameObject go, SpriteRenderer sr, Vector3 vel, Color color)
    {
        float t = 0f;
        while (t < 0.36f)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / 0.36f);
            go.transform.position += vel * Time.deltaTime;
            vel *= (1f - 5f * Time.deltaTime);
            go.transform.localScale = Vector3.one * Mathf.Lerp(0.15f, 0.02f, k);
            sr.color = new Color(color.r, color.g, color.b, 1f - k);
            yield return null;
        }
        Destroy(go);
    }

    public void Muzzle(Vector3 pos, Color color, float size = 0.55f)
    {
        var go = new GameObject("muzzle");
        go.transform.SetParent(transform, false);
        go.transform.position = pos;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = ShapeFactory.Glow;
        sr.color = new Color(color.r, color.g, color.b, 0.85f);
        sr.sortingOrder = 11;
        StartCoroutine(AnimateFlash(go, sr, size, 0.16f));
    }

    IEnumerator AnimateFlash(GameObject go, SpriteRenderer sr, float size, float dur)
    {
        float t = 0f;
        Color c0 = sr.color;
        while (t < dur)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / dur);
            go.transform.localScale = Vector3.one * Mathf.Lerp(size, size * 1.7f, k);
            sr.color = new Color(c0.r, c0.g, c0.b, c0.a * (1f - k));
            yield return null;
        }
        Destroy(go);
    }

    public void Explosion(Vector3 pos, Color color, float radius)
    {
        var go = new GameObject("explosion");
        go.transform.SetParent(transform, false);
        go.transform.position = pos;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = ShapeFactory.Glow;
        sr.color = new Color(color.r, color.g, color.b, 0.8f);
        sr.sortingOrder = 11;
        StartCoroutine(AnimateExplosion(go, sr, radius));
        Burst(pos, color, 10, 4.5f, 0.16f);
        AudioManager.Play("boom", 0.8f);
    }

    IEnumerator AnimateExplosion(GameObject go, SpriteRenderer sr, float radius)
    {
        float t = 0f;
        while (t < 0.3f)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / 0.3f);
            go.transform.localScale = Vector3.one * Mathf.Lerp(radius * 0.4f, radius * 2.1f, k);
            sr.color = new Color(sr.color.r, sr.color.g, sr.color.b, 0.8f * (1f - k));
            yield return null;
        }
        Destroy(go);
    }

    public void Lightning(Vector3 a, Vector3 b, Color color)
    {
        var go = new GameObject("arc");
        go.transform.SetParent(transform, false);
        var lr = go.AddComponent<LineRenderer>();
        lr.material = new Material(Shader.Find("Sprites/Default"));
        lr.startColor = color;
        lr.endColor = new Color(color.r, color.g, color.b, 0.3f);
        lr.startWidth = 0.09f;
        lr.endWidth = 0.03f;
        lr.positionCount = 7;
        lr.useWorldSpace = true;
        lr.sortingOrder = 15;
        Vector3 dir = b - a;
        Vector3 normal = new Vector3(-dir.y, dir.x, 0f).normalized;
        for (int i = 0; i < 7; i++)
        {
            float k = i / 6f;
            Vector3 p = Vector3.Lerp(a, b, k);
            if (i > 0 && i < 6) p += normal * Random.Range(-0.22f, 0.22f);
            lr.SetPosition(i, p);
        }
        StartCoroutine(FadeLine(go, lr, 0.16f));
    }

    IEnumerator FadeLine(GameObject go, LineRenderer lr, float dur)
    {
        float t = 0f;
        Color c0 = lr.startColor;
        Color c1 = lr.endColor;
        while (t < dur)
        {
            t += Time.deltaTime;
            float k = 1f - Mathf.Clamp01(t / dur);
            lr.startColor = new Color(c0.r, c0.g, c0.b, c0.a * k);
            lr.endColor = new Color(c1.r, c1.g, c1.b, c1.a * k);
            yield return null;
        }
        Destroy(go);
    }

    public void Shake(float strength, float duration)
    {
        if (cam == null) cam = Camera.main;
        if (cam == null) return;
        if (shakeRoutine != null)
        {
            StopCoroutine(shakeRoutine);
            cam.transform.position = shakeBase;
        }
        shakeBase = cam.transform.position;
        shakeRoutine = StartCoroutine(ShakeRoutine(strength, duration));
    }

    IEnumerator ShakeRoutine(float strength, float duration)
    {
        float t = 0f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            float k = 1f - Mathf.Clamp01(t / duration);
            Vector2 off = Random.insideUnitCircle * strength * k;
            cam.transform.position = shakeBase + new Vector3(off.x, off.y, 0f);
            yield return null;
        }
        cam.transform.position = shakeBase;
        shakeRoutine = null;
    }
}
