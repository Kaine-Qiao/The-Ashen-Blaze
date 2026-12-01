using UnityEngine;

public class Unit : Entity
{
    public UnitDef Def;
    public int Level = 1;
    public Building Owner;
    public float Exp;

    Rigidbody2D rb;
    SpriteRenderer sr;
    SpriteRenderer selectRing;
    float flash;

    Entity target;
    int laneIdx;
    int wpIdx;
    int dir;
    bool laneDone;
    float retargetTimer;
    float atkTimer;
    float stuckTimer;
    int stuckCount;
    Vector3 lastCheckPos;
    float visualSize;
    Color baseColor;

    public static Unit Spawn(UnitDef def, Faction f, Vector3 pos, int startLevel, Building owner)
    {
        var go = new GameObject(def.Name);
        var u = go.AddComponent<Unit>();
        u.Init(def, f, pos, startLevel, owner);
        return u;
    }

    void Init(UnitDef def, Faction f, Vector3 pos, int startLevel, Building owner)
    {
        Def = def;
        Faction = f;
        Owner = owner;
        Level = Mathf.Max(1, startLevel);
        IsAlive = true;

        float baseSize;
        switch (def.Type)
        {
            case UnitType.Shield: baseSize = 0.62f; break;
            case UnitType.Cavalry: baseSize = 0.62f; break;
            case UnitType.Infantry: baseSize = 0.55f; break;
            default: baseSize = 0.5f; break;
        }
        visualSize = baseSize * GameDB.UnitVisualScale;
        transform.localScale = Vector3.one * visualSize;

        MaxHp = def.MaxHp * (1f + 0.1f * (Level - 1));
        Hp = MaxHp;

        transform.position = pos;
        baseColor = GameDB.FactionColor(f);

        // 阴影
        var shadow = NewSR("shadow", ShapeFactory.Circle, new Color(0f, 0f, 0f, 0.3f), GameDB.SortOrder(pos) - 1);
        shadow.transform.localPosition = new Vector3(0f, -0.25f, 0f);
        shadow.transform.localScale = new Vector3(1.05f, 0.55f, 1f);

        sr = NewSR("body", GameDB.ShapeSprite(def.Sprite), baseColor, GameDB.SortOrder(pos));
        selectRing = NewSR("select", ShapeFactory.Ring, new Color(1f, 1f, 1f, 0.9f), GameDB.SortOrder(pos) + 300);
        selectRing.transform.localScale = Vector3.one * 1.4f;
        selectRing.gameObject.SetActive(false);

        var col = gameObject.AddComponent<CircleCollider2D>();
        col.radius = 0.42f;

        rb = gameObject.AddComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Discrete;
        rb.interpolation = RigidbodyInterpolation2D.None;

        Bar = WorldBar.Create(transform, visualSize * 0.95f, visualSize * 0.75f + 0.06f, baseColor, visualSize);

        ChooseLane();
        lastCheckPos = pos;
        retargetTimer = Random.Range(0f, 0.15f);
    }

    SpriteRenderer NewSR(string name, Sprite sprite, Color color, int order)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform, false);
        var r = go.AddComponent<SpriteRenderer>();
        r.sprite = sprite;
        r.color = color;
        r.sortingOrder = order;
        return r;
    }

    // ---------- 属性 ----------
    public override float Defense { get { return Def.Defense + 0.1f * (Level - 1); } }
    public float Attack { get { return Def.Attack * (1f + 0.1f * (Level - 1)) * BattleManager.I.State(Faction).AttackMult; } }
    public float Speed { get { return Def.Speed * GameDB.StatsScale; } }
    public float Range { get { return Def.Range * GameDB.StatsScale; } }
    public float AttackRate { get { return Def.AttackRate * (1f + 0.05f * (Level - 1)); } }
    public float NeedExp { get { return 30f + 20f * (Level - 1); } }

    public override Vector3 AimPoint { get { return transform.position + new Vector3(0f, visualSize * 0.3f, 0f); } }

    void ChooseLane()
    {
        var lanes = BattleManager.I.Lanes;
        if (lanes == null || lanes.Length == 0) { laneDone = true; dir = Faction == Faction.Player ? 1 : -1; return; }

        float best = float.MaxValue;
        int bl = 0, bw = 0;
        for (int l = 0; l < lanes.Length; l++)
        {
            for (int w = 0; w < lanes[l].Length; w++)
            {
                float d = (lanes[l][w] - (Vector2)transform.position).sqrMagnitude;
                if (d < best) { best = d; bl = l; bw = w; }
            }
        }
        laneIdx = bl; wpIdx = bw;
        dir = Faction == Faction.Player ? 1 : -1;
        laneDone = false;
    }

    void SnapWaypoint()
    {
        var lane = BattleManager.I.Lanes[laneIdx];
        float best = float.MaxValue;
        int bw = wpIdx;
        for (int w = 0; w < lane.Length; w++)
        {
            float d = (lane[w] - (Vector2)transform.position).sqrMagnitude;
            if (d < best) { best = d; bw = w; }
        }
        wpIdx = bw;
    }

    void Update()
    {
        if (flash > 0f)
        {
            flash = Mathf.Max(0f, flash - Time.deltaTime * 7f);
            if (sr != null) sr.color = Color.Lerp(baseColor, Color.white, flash);
        }

        if (!IsAlive) return;
        if (!BattleManager.I.Running)
        {
            if (rb != null) rb.velocity = Vector2.zero;
            return;
        }

        float dt = Time.deltaTime;
        atkTimer -= dt;
        retargetTimer -= dt;

        if (retargetTimer <= 0f)
        {
            retargetTimer = 0.15f;
            Retarget();
        }

        if (target != null)
        {
            var t = target;
            if (!t.IsAlive)
            {
                target = null;
                SnapWaypoint();
            }
            else
            {
                float dist = Vector2.Distance(transform.position, t.AimPoint);
                if (dist <= Range + 0.22f)
                {
                    rb.velocity = Vector2.zero;
                    if (atkTimer <= 0f)
                    {
                        DoAttack(t);
                        atkTimer = 1f / Mathf.Max(0.05f, AttackRate);
                    }
                }
                else
                {
                    MoveToward(t.AimPoint, dt);
                }
                CheckStuck(dt, false);
                return;
            }
        }

        FollowLane(dt);
        CheckStuck(dt, true);
    }

    void Retarget()
    {
        if (target != null && target.IsAlive)
        {
            float d = Vector2.Distance(transform.position, target.AimPoint);
            if (d <= GameDB.SearchRange) return; // 已在范围内，保持目标
        }
        Entity u = BattleManager.I.NearestEnemyUnit(transform.position, GameDB.SearchRange, Faction);
        if (u != null) { target = u; return; }
        Entity b = BattleManager.I.NearestEnemyBuilding(transform.position, GameDB.SearchRange, Faction);
        target = b;
        if (target == null) SnapWaypoint();
    }

    void FollowLane(float dt)
    {
        Vector3 goal;
        if (!laneDone)
        {
            var lane = BattleManager.I.Lanes[laneIdx];
            if (wpIdx < 0 || wpIdx >= lane.Length) { laneDone = true; }
            else
            {
                goal = lane[wpIdx];
                if (Vector2.Distance(transform.position, goal) < 0.32f)
                {
                    wpIdx += dir;
                    if (wpIdx < 0 || wpIdx >= lane.Length) laneDone = true;
                }
                MoveToward(laneDone ? BasePos() : lane[Mathf.Clamp(wpIdx, 0, lane.Length - 1)], dt);
                return;
            }
        }
        goal = BasePos();
        MoveToward(goal, dt);
    }

    Vector3 BasePos()
    {
        var b = BattleManager.I.BaseOf(Faction == Faction.Player ? Faction.Enemy : Faction.Player);
        if (b != null) return b.AimPoint;
        return new Vector3(Faction == Faction.Player ? 20f : -20f, -0.5f, 0f);
    }

    void MoveToward(Vector3 goal, float dt)
    {
        Vector3 d = goal - transform.position;
        d.z = 0f;
        if (d.sqrMagnitude < 0.0001f) { rb.velocity = Vector2.zero; return; }
        Vector3 step = d.normalized * Speed;
        rb.velocity = new Vector2(step.x, step.y);
    }

    void CheckStuck(float dt, bool moving)
    {
        stuckTimer += dt;
        if (stuckTimer < 0.9f) return;
        stuckTimer = 0f;
        float moved = Vector3.Distance(transform.position, lastCheckPos);
        lastCheckPos = transform.position;
        if (!moving) { stuckCount = 0; return; }
        if (moved < 0.05f)
        {
            stuckCount++;
            if (!laneDone)
            {
                wpIdx += dir;
                if (wpIdx < 0 || wpIdx >= BattleManager.I.Lanes[laneIdx].Length) laneDone = true;
            }
            if (stuckCount >= 3) { laneDone = true; }
        }
        else stuckCount = 0;
    }

    void DoAttack(Entity t)
    {
        float raw = t.Defense > 0f ? Mathf.Max(1f, Attack - t.Defense) : Attack;
        Vector3 dirTo = (t.AimPoint - transform.position);
        dirTo.z = 0f;
        if (dirTo.sqrMagnitude < 0.0001f) dirTo = Vector3.right;

        if (Def.Ranged)
        {
            Projectile.Fire(transform.position, t, raw, Faction, false, 0f, 0f, baseColor, 12f, this);
            AudioManager.Play("shoot", 0.08f);
        }
        else
        {
            t.TakeDamage(raw, Faction, dirTo.normalized);
            if (FxManager.Instance != null)
                FxManager.Instance.Muzzle(transform.position + dirTo.normalized * 0.15f, baseColor, 0.28f);
            if (t is Unit tu && tu.IsAlive)
                tu.ApplyKnockback(dirTo.normalized, 0.15f * GameDB.StatsScale);
            AudioManager.Play("hit", 0.06f);
            if (!t.IsAlive && t is Unit victim)
                BattleManager.I.OnUnitKilled(victim, this);
        }
    }

    public void ApplyKnockback(Vector3 dir, float dist)
    {
        if (rb == null) return;
        rb.position += new Vector2(dir.x, dir.y) * dist;
    }

    public void GainExp(float amount)
    {
        Exp += amount;
        while (IsAlive && Exp >= NeedExp)
        {
            Exp -= NeedExp;
            LevelUp();
        }
    }

    void LevelUp()
    {
        float oldMax = MaxHp;
        Level++;
        MaxHp = Def.MaxHp * (1f + 0.1f * (Level - 1));
        Hp = Mathf.Min(MaxHp, Hp + (MaxHp - oldMax) + MaxHp * 0.2f);
        RefreshBar();
        if (FxManager.Instance != null)
            FxManager.Instance.Muzzle(transform.position, GameDB.Green, 0.35f);
    }

    public override void TakeDamage(float amount, Faction from, Vector3 hitDir)
    {
        if (!IsAlive) return;
        float applied = amount * BattleManager.I.State(Faction).DamageTakenMult;
        Hp -= applied;
        flash = 1f;
        ShowBar();
        RefreshBar();
        if (FxManager.Instance != null)
            FxManager.Instance.DamageText(AimPoint + new Vector3(0f, 0.1f, 0f),
                Mathf.Max(1, Mathf.RoundToInt(applied)).ToString(), GameDB.ColGold, 16);
        if (Hp <= 0f) Die();
    }

    void Die()
    {
        IsAlive = false;
        Hp = 0f;
        if (Bar != null) Bar.SetVisible(false);
        if (selectRing != null) selectRing.gameObject.SetActive(false);
        BattleManager.I.UnregisterUnit(this);
        if (rb != null) { rb.velocity = Vector2.zero; rb.simulated = false; }
        var col = GetComponent<Collider2D>();
        if (col != null) col.enabled = false;

        if (FxManager.Instance != null)
            FxManager.Instance.Burst(transform.position, baseColor, 6, 2.2f, 0.1f);
        StartCoroutine(DeathAnim());
    }

    System.Collections.IEnumerator DeathAnim()
    {
        float t = 0f;
        Vector3 s0 = transform.localScale;
        while (t < 0.2f)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / 0.2f);
            transform.localScale = s0 * (1f - k * 0.6f);
            if (sr != null) sr.color = new Color(sr.color.r, sr.color.g, sr.color.b, 1f - k);
            yield return null;
        }
        Destroy(gameObject);
    }

    public void SetSelected(bool on)
    {
        if (selectRing != null) selectRing.gameObject.SetActive(on);
        if (on) ShowBar();
    }
}
