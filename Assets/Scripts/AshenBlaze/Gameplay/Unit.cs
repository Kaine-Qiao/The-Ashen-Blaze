using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 士兵单位：二维平面自由移动（可上下左右、可绕路），A* 寻路，
/// 优先级：敌方士兵 &gt; 敌方建筑 &gt; 敌方大本营。
/// </summary>
public class Unit : MonoBehaviour
{
    public static readonly List<Unit> All = new List<Unit>();

    public const float UnitZ = -1.6f;   // 相对背景墙的深度（站在建筑前面）

    public int team = Defs.PlayerTeam;
    public UnitKind kind = UnitKind.Spear;
    public int hp = 100;
    public int maxHp = 100;
    /// <summary>出身兵营的等级：1 级兵营出兵是 1 级兵，3 级兵营出兵是 3 级兵（更肉更痛）</summary>
    public int tier = 1;

    /// <summary>联机用的全局编号（主机分配，客户端按快照还原）</summary>
    public int id;
    /// <summary>true = 客户端上的远端单位，只按快照移动，不跑本地逻辑</summary>
    public bool remote;

    static int idSeq;

    public static void ResetIdSeq() { idSeq = 0; }

    Vector3 netTarget;
    float netSpeed = 6f;

    UnitDef def;
    float atkMul = 1f;

    Vector3 pos;
    List<Vector2Int> path;
    int pathIdx;
    float pathTimer;
    float atkTimer;
    float thinkTimer;
    float stuckTimer;
    Vector3 lastPos;
    int stuckStage;
    float sepTimer;

    // 指令
    bool hasManualDest;
    Vector3 manualDest;

    Unit targetUnit;
    PlacedBuilding targetBuilding;
    Unit retaliateTarget;

    Transform ring;
    Renderer body;
    Material bodyMat;
    float flashTimer;
    Color baseColor;

    public bool IsAlive => hp > 0;
    public UnitKind Kind => kind;
    public int Team => team;
    public Vector3 Center => pos;
    public UnitDef Def => def;

    /// <summary>算上等级加成后的实际攻击力（界面显示用）</summary>
    public int Attack => def != null ? Mathf.RoundToInt(def.dmg * atkMul) : 0;

    void OnEnable() { if (!All.Contains(this)) All.Add(this); }
    void OnDisable() { All.Remove(this); }

    public void Init(int teamId, UnitKind k, int level = 1)
    {
        team = teamId;
        kind = k;
        def = Defs.U(k);

        tier = Mathf.Clamp(level, 1, 3);
        atkMul = 1f + def.dmgPerLevel * (tier - 1);
        maxHp = Mathf.RoundToInt(def.hp * (1f + def.hpPerLevel * (tier - 1)));
        hp = maxHp;

        baseColor = Color.Lerp(def.color, Defs.TeamColor(team), 0.35f);

        var r = GetComponentInChildren<Renderer>();
        if (r != null)
        {
            body = r;
            var sh = BlzShader.Find("FlatBlock");
            if (sh != null)
            {
                bodyMat = new Material(sh);
                bodyMat.color = baseColor;
                if (bodyMat.HasProperty("_Glossiness")) bodyMat.SetFloat("_Glossiness", 0f);
                if (bodyMat.HasProperty("_Metallic")) bodyMat.SetFloat("_Metallic", 0f);
                r.sharedMaterial = bodyMat;
            }
        }

        // 脚下的选中环
        var ringGo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        ringGo.name = "SelectRing";
        Destroy(ringGo.GetComponent<Collider>());
        ringGo.transform.SetParent(transform, false);
        ringGo.transform.localScale = new Vector3(1.9f, 0.01f, 1.9f);
        ringGo.transform.localPosition = new Vector3(0f, -0.48f, 0f);
        var rr = ringGo.GetComponent<Renderer>();
        var rm = new Material(Shader.Find("Unlit/Color"));
        rm.color = new Color(0.35f, 1f, 0.55f, 1f);
        rr.sharedMaterial = rm;
        ring = ringGo.transform;
        ring.gameObject.SetActive(false);
    }

    public void SetPosition(Vector3 world)
    {
        pos = new Vector3(world.x, world.y, GridMap.I != null ? GridMap.I.PlaneZ + UnitZ : world.z);
        transform.position = pos;
        lastPos = pos;
    }

    public void SetSelected(bool on)
    {
        if (ring != null) ring.gameObject.SetActive(on);
    }

    void Update()
    {
        if (!IsAlive || def == null) return;
        if (Time.timeScale == 0f) return;

        if (remote) { RemoteTick(); return; }

        float dt = Time.deltaTime;
        atkTimer -= dt;
        thinkTimer -= dt;

        if (flashTimer > 0f)
        {
            flashTimer -= dt;
            if (bodyMat != null) bodyMat.color = Color.Lerp(Color.white, baseColor, 1f - Mathf.Clamp01(flashTimer / 0.12f));
        }

        if (thinkTimer <= 0f) { thinkTimer = 0.3f; AcquireTarget(); }

        bool busy = false;
        if (targetUnit != null && targetUnit.IsAlive) busy = EngageUnit(dt);
        else if (targetBuilding != null && targetBuilding.IsAlive) busy = EngageBuilding(dt);

        if (!busy)
        {
            targetUnit = null;
            targetBuilding = null;
            if (hasManualDest) MoveTowards(manualDest, dt, 0.15f);
            else FollowPath(dt);
        }

        Face();
        StuckCheck(dt);

        sepTimer -= dt;
        if (sepTimer <= 0f) { sepTimer = 0.2f; Separate(); }
    }

    // ------------------------------------------------------------------ 目标选择

    void AcquireTarget()
    {
        // 被打了先还手
        if (retaliateTarget != null && !retaliateTarget.IsAlive) retaliateTarget = null;

        // 玩家手动指定的目标优先
        if (targetUnit != null && targetUnit.IsAlive) return;
        if (targetBuilding != null && targetBuilding.IsAlive) return;

        float sight = Mathf.Max(10f, def.range + 9f);

        if (retaliateTarget != null)
        {
            float d = Vector3.Distance(pos, retaliateTarget.Center);
            if (d <= sight * 1.4f) { targetUnit = retaliateTarget; return; }
            retaliateTarget = null;
        }

        // 1. 敌方士兵
        Unit best = null; float bestD = float.MaxValue;
        for (int i = 0; i < All.Count; i++)
        {
            var u = All[i];
            if (!u.IsAlive || u.team == team) continue;
            float d = Vector3.Distance(pos, u.Center);
            if (d < bestD && d <= sight) { bestD = d; best = u; }
        }
        if (best != null) { targetUnit = best; return; }

        // 2. 敌方建筑（含大本营），取最近
        var bb = Registry.I.NearestBuilding(team == Defs.PlayerTeam ? Defs.EnemyTeam : Defs.PlayerTeam, pos, sight);
        if (bb != null) { targetBuilding = bb; return; }

        // 3. 都没有就朝敌方大本营走
        var hq = Registry.I.FindHQ(team == Defs.PlayerTeam ? Defs.EnemyTeam : Defs.PlayerTeam);
        if (hq != null && !hasManualDest)
        {
            targetBuilding = hq;
        }
    }

    // ------------------------------------------------------------------ 交战

    bool EngageUnit(float dt)
    {
        float d = Vector3.Distance(pos, targetUnit.Center);
        if (d <= def.range)
        {
            path = null;
            if (atkTimer <= 0f)
            {
                atkTimer = def.interval;
                int dmg = RollDamage(out bool crit);
                targetUnit.TakeDamage(dmg, this, crit);
            }
            return true;
        }
        MoveTowards(targetUnit.Center, dt, def.range * 0.85f);
        return true;
    }

    bool EngageBuilding(float dt)
    {
        float d = targetBuilding.DistanceTo(pos);
        if (d <= def.range)
        {
            path = null;
            if (atkTimer <= 0f)
            {
                atkTimer = def.interval;
                int dmg = RollDamage(out bool crit);
                bool destroyed = Registry.I.ApplyDamage(targetBuilding.id, dmg);
                if (destroyed) targetBuilding = null;
            }
            return true;
        }
        var cell = Pathfinder.NearestWalkable(targetBuilding.min);
        MoveTowards(GridMap.I.CellToWorld(cell.x, cell.y), dt, 0.1f);
        return true;
    }

    int RollDamage(out bool crit)
    {
        crit = Random.value < def.crit;
        int allies = 0;
        for (int i = 0; i < All.Count; i++)
        {
            var u = All[i];
            if (u == this || !u.IsAlive || u.team != team) continue;
            if (Vector3.Distance(pos, u.Center) <= 8f) allies++;
        }
        float morale = 1f + Mathf.Min(0.25f, 0.03f * allies);
        float raw = def.dmg * atkMul * morale * (crit ? 1.6f : 1f);
        return Mathf.Max(1, Mathf.RoundToInt(raw));
    }

    public void TakeDamage(int raw, Unit from, bool crit = false)
    {
        if (!IsAlive) return;

        if (Random.value < def.dodge)
        {
            // 闪避
            return;
        }

        int dmg = Mathf.Max(1, raw - def.armor);
        hp -= dmg;

        if (bodyMat != null) { bodyMat.color = Color.white; flashTimer = 0.12f; }

        if (from != null && from.IsAlive) retaliateTarget = from;

        // 击退一点点
        if (from != null)
        {
            Vector3 dir = (pos - from.Center);
            if (dir.sqrMagnitude > 0.0001f)
            {
                pos += dir.normalized * 0.18f;
                transform.position = pos;
            }
        }

        if (hp <= 0) Die(from);
    }

    void Die(Unit killer)
    {
        hp = 0;
        if (killer != null && Economy.I != null)
            Economy.I.Add(killer.team, ResKind.Gold, 12);

        if (SelectionManager.I != null) SelectionManager.I.Forget(this);
        GameAudio.Death();
        Destroy(gameObject);
    }

    // ------------------------------------------------------------------ 移动

    public void CommandMove(Vector3 world)
    {
        hasManualDest = true;
        manualDest = world;
        targetUnit = null;
        targetBuilding = null;
        retaliateTarget = null;
        path = null;
        pathTimer = 0f;
    }

    public void CommandAttack(Unit u)
    {
        if (u == null || !u.IsAlive) return;
        hasManualDest = false;
        targetUnit = u;
        targetBuilding = null;
        path = null;
    }

    public void CommandAttack(PlacedBuilding b)
    {
        if (b == null || !b.IsAlive) return;
        hasManualDest = false;
        targetUnit = null;
        targetBuilding = b;
        path = null;
    }

    public void Stop()
    {
        hasManualDest = false;
        targetUnit = null;
        targetBuilding = null;
        retaliateTarget = null;
        path = null;
    }

    void MoveTowards(Vector3 worldDest, float dt, float stopDist)
    {
        if (Vector3.Distance(pos, worldDest) <= stopDist) { path = null; return; }

        pathTimer -= dt;
        if (path == null || pathTimer <= 0f)
        {
            pathTimer = 0.7f;
            Vector2Int start = GridMap.I.WorldToCell(pos);
            Vector2Int goal = GridMap.I.WorldToCell(worldDest);
            goal = Pathfinder.NearestWalkable(goal);
            if (!GridMap.I.InBounds(start.x, start.y)) return;
            path = Pathfinder.FindPath(start, goal);
            pathIdx = path.Count > 1 ? 1 : 0;
        }

        FollowPath(dt);
    }

    void FollowPath(float dt)
    {
        if (path == null || pathIdx >= path.Count) { path = null; return; }

        Vector2Int cell = path[pathIdx];
        Vector3 wp = GridMap.I.CellToWorld(cell.x, cell.y);
        Vector3 dir = wp - pos;
        dir.z = 0f;

        if (dir.magnitude <= 0.12f)
        {
            pathIdx++;
            if (pathIdx >= path.Count) path = null;
            return;
        }

        pos += dir.normalized * def.speed * dt;
        pos.z = GridMap.I.PlaneZ + UnitZ;
        transform.position = pos;

        if (path != null && pathIdx < path.Count)
        {
            Vector3 n = GridMap.I.CellToWorld(path[pathIdx].x, path[pathIdx].y);
            if ((new Vector2(pos.x, pos.y) - new Vector2(n.x, n.y)).sqrMagnitude <= 0.04f) pathIdx++;
        }
    }

    void Face()
    {
        if (targetUnit != null)
        {
            float dx = targetUnit.Center.x - pos.x;
            if (Mathf.Abs(dx) > 0.01f) transform.localScale = new Vector3(Mathf.Sign(dx) * Mathf.Abs(transform.localScale.x), transform.localScale.y, transform.localScale.z);
        }
    }

    // ------------------------------------------------------------------ 脱困 / 分离

    void StuckCheck(float dt)
    {
        stuckTimer += dt;
        if (stuckTimer < 1.2f) return;

        float moved = Vector3.Distance(new Vector2(pos.x, pos.y), new Vector2(lastPos.x, lastPos.y));
        lastPos = pos;
        stuckTimer = 0f;

        bool wantsToMove = (path != null && pathIdx < path.Count) || hasManualDest || (targetUnit != null && Vector3.Distance(pos, targetUnit.Center) > def.range);
        if (!wantsToMove) { stuckStage = 0; return; }
        if (moved > 0.4f) { stuckStage = 0; return; }

        stuckStage++;
        if (stuckStage >= 2)
        {
            stuckStage = 0;
            // 抖动一下，把单位从卡住的角落推出来
            pos += new Vector3(Random.Range(-0.4f, 0.4f), Random.Range(-0.4f, 0.4f), 0f);
            transform.position = pos;
            path = null;
            pathTimer = 0f;
        }
    }

    /// <summary>单位之间互相推开，避免叠在一起</summary>
    public void Separate()
    {
        for (int i = 0; i < All.Count; i++)
        {
            var other = All[i];
            if (other == this || !other.IsAlive) continue;
            Vector3 d = pos - other.Center;
            d.z = 0f;
            float dist = d.magnitude;
            float minDist = (def.size + other.Def.size) * 0.55f;
            if (dist > 0.001f && dist < minDist)
            {
                pos += d.normalized * (minDist - dist) * 0.5f;
                pos.z = GridMap.I.PlaneZ + UnitZ;
                transform.position = pos;
            }
        }
    }

    // ------------------------------------------------------------------ 联机（客户端远端单位）

    /// <summary>主机快照送来的目标位置</summary>
    public void SetNetTarget(Vector3 world)
    {
        netTarget = new Vector3(world.x, world.y, GridMap.I != null ? GridMap.I.PlaneZ + UnitZ : world.z);
        if (def != null) netSpeed = Mathf.Max(7f, def.speed * 2.4f);
    }

    /// <summary>客户端上的士兵：只做平滑跟随，攻击与寻路都在主机算</summary>
    void RemoteTick()
    {
        float dt = Time.deltaTime;

        if (flashTimer > 0f)
        {
            flashTimer -= dt;
            if (bodyMat != null) bodyMat.color = Color.Lerp(Color.white, baseColor, 1f - Mathf.Clamp01(flashTimer / 0.12f));
        }

        Vector3 d = netTarget - pos;
        d.z = 0f;
        float step = netSpeed * dt;
        if (d.magnitude <= step) pos = netTarget;
        else pos += d.normalized * step;
        pos.z = GridMap.I != null ? GridMap.I.PlaneZ + UnitZ : pos.z;
        transform.position = pos;

        if (Mathf.Abs(d.x) > 0.01f)
            transform.localScale = new Vector3(Mathf.Sign(d.x) * Mathf.Abs(transform.localScale.x),
                                               transform.localScale.y, transform.localScale.z);
    }

    // ------------------------------------------------------------------ 工厂

    /// <summary>建一个士兵物体（不含出生位置与初始指令）</summary>
    static Unit Create(int teamId, UnitKind kind, int level = 1)
    {
        var d = Defs.U(kind);

        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = d.en + "_" + teamId;
        var col = go.GetComponent<Collider>();
        if (col != null) Object.Destroy(col);

        // 方块士兵：正面看是竖条，侧面很薄
        float s = d.size;
        go.transform.localScale = new Vector3(s, s * 1.15f, s * 0.55f);

        var u = go.AddComponent<Unit>();
        u.Init(teamId, kind, level);
        u.id = ++idSeq;
        return u;
    }

    /// <summary>客户端按主机的编号还原一个远端士兵</summary>
    public static Unit CreateRemote(int unitId, int teamId, UnitKind kind, int level, Vector3 world)
    {
        var u = Create(teamId, kind, level);
        u.id = unitId;
        u.remote = true;
        if (unitId > idSeq) idSeq = unitId;

        var g = GridMap.I;
        var p = new Vector3(world.x, world.y, g != null ? g.PlaneZ + UnitZ : world.z);
        u.pos = p;
        u.transform.position = p;
        u.netTarget = p;
        return u;
    }

    public static Unit Spawn(int team, UnitKind kind, Vector2Int cell, int level = 1)
    {
        var u = Create(team, kind, level);
        var w = GridMap.I.CellToWorld(cell.x, cell.y);
        u.SetPosition(w);
        u.CommandMove(w);   // 出生后先原地待命，等玩家/AI 下令
        return u;
    }
}
