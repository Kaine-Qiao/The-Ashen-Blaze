using UnityEngine;

/// <summary>极简粒子：一小把方块飞散，用于打击感（不依赖 ParticleSystem 资源）。</summary>
public static class BlzFx
{
    static Material shared;
    static Material SharedMat
    {
        get
        {
            if (shared == null)
            {
                var sh = Shader.Find("Unlit/Color");
                if (sh == null) sh = Shader.Find("Sprites/Default");
                shared = new Material(sh);
                shared.color = Color.white;
            }
            return shared;
        }
    }

    public static void Burst(Vector3 pos, Color color, int count = 6, float speed = 5f, float life = 0.4f, float size = 0.16f)
    {
        if (!GameSettings.Particles) return;

        for (int i = 0; i < count; i++)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            var col = go.GetComponent<Collider>();
            if (col != null) Object.Destroy(col);

            go.transform.position = pos + new Vector3(Random.Range(-0.2f, 0.2f), Random.Range(-0.2f, 0.2f), 0f);
            go.transform.localScale = Vector3.one * size;

            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = SharedMat;
            var mpb = new MaterialPropertyBlock();
            mpb.SetColor("_Color", color);
            r.SetPropertyBlock(mpb);

            var bit = go.AddComponent<FxBit>();
            Vector3 dir = new Vector3(Random.Range(-1f, 1f), Random.Range(-1f, 1f), 0f);
            if (dir.sqrMagnitude < 0.01f) dir = Vector3.right;
            bit.vel = dir.normalized * speed * Random.Range(0.5f, 1.4f);
            bit.life = life * Random.Range(0.7f, 1.2f);
            bit.size = size;
        }
    }
}

public class FxBit : MonoBehaviour
{
    public Vector3 vel;
    public float life = 0.4f;
    public float size = 0.16f;
    float t;

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        t += dt;
        transform.position += vel * dt;
        vel *= 0.9f;
        float k = 1f - Mathf.Clamp01(t / life);
        transform.localScale = Vector3.one * size * k;
        if (t >= life) Destroy(gameObject);
    }
}
