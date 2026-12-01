using System.Collections.Generic;
using UnityEngine;

public class Projectile : MonoBehaviour
{
    Entity target;
    Unit owner;
    Vector3 lastPos;
    float speed;
    float damage;
    Faction from;
    bool cannon;
    float splashR;
    float splashF;
    Color color;
    SpriteRenderer sr;

    public static void Fire(Vector3 origin, Entity target, float damage, Faction from,
        bool cannon, float splashR, float splashF, Color color, float speed, Unit owner = null)
    {
        var go = new GameObject(cannon ? "shell" : "arrow");
        go.transform.position = origin;
        var p = go.AddComponent<Projectile>();
        p.target = target;
        p.owner = owner;
        p.damage = damage;
        p.from = from;
        p.cannon = cannon;
        p.splashR = splashR;
        p.splashF = splashF;
        p.color = color;
        p.speed = speed;
        p.lastPos = target != null ? target.AimPoint : origin;

        p.sr = go.AddComponent<SpriteRenderer>();
        p.sr.sprite = cannon ? ShapeFactory.Circle : ShapeFactory.Pixel;
        p.sr.color = cannon ? color : new Color(color.r, color.g, color.b, 0.95f);
        p.sr.sortingOrder = 4000;
        if (cannon)
        {
            go.transform.localScale = Vector3.one * 0.16f;
        }
        else
        {
            go.transform.localScale = new Vector3(0.26f, 0.06f, 1f);
        }
    }

    void Update()
    {
        if (target != null && target.IsAlive) lastPos = target.AimPoint;

        Vector3 d = lastPos - transform.position;
        d.z = 0f;
        float dist = d.magnitude;
        float step = speed * Time.deltaTime;
        if (step <= 0f) return;

        if (dist <= step + 0.04f)
        {
            Impact();
            return;
        }

        if (dist > 0.0001f)
        {
            Vector3 n = d / dist;
            transform.position += n * step;
            float ang = Mathf.Atan2(n.y, n.x) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(0f, 0f, ang);
        }
    }

    void Impact()
    {
        Vector3 pos = lastPos;
        bool hit = target != null && target.IsAlive && target.Faction != from;

        if (hit)
        {
            target.TakeDamage(damage, from, Vector3.up);
            if (!cannon && FxManager.Instance != null)
                FxManager.Instance.Burst(pos, color, 4, 1.8f, 0.08f);

            if (cannon)
            {
                if (FxManager.Instance != null)
                    FxManager.Instance.Explosion(pos, color, splashR);
                var list = new List<Unit>();
                BattleManager.I.UnitsInRadius(pos, splashR, from, list);
                for (int i = 0; i < list.Count; i++)
                {
                    if (list[i] == target) continue;
                    list[i].TakeDamage(damage * splashF, from, Vector3.up);
                }
            }

            if (!target.IsAlive && target is Unit victim && owner != null)
                BattleManager.I.OnUnitKilled(victim, owner);
        }
        else if (FxManager.Instance != null)
        {
            FxManager.Instance.Burst(pos, color, 3, 1.2f, 0.06f);
        }

        Destroy(gameObject);
    }
}
