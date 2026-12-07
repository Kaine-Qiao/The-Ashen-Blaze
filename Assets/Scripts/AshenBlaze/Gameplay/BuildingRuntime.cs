using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 建筑的运行时表现与玩法：防御塔开火、兵营排队出兵、受击闪烁。
/// 挂在建筑根物体上，id 指向 Registry 里的数据。
/// </summary>
public class BuildingRuntime : MonoBehaviour
{
    public int id;
    public BuildingKind kind;
    public int team;

    /// <summary>true = 客户端上的远端建筑，出兵与开火都由主机算</summary>
    public bool remote;

    PlacedBuilding data;
    BuildingDef def;

    // ---------------- 兵营 ----------------
    public readonly List<UnitKind> queue = new List<UnitKind>();
    public UnitKind produceKind = UnitKind.Spear;
    public Vector2Int rally;
    float spawnTimer;

    // ---------------- 塔 ----------------
    Unit towerTarget;
    float fireTimer;
    float retargetTimer;

    // ---------------- 表现 ----------------
    Vector3 baseScale;
    float flashTimer;

    public PlacedBuilding Data => data;
    public BuildingDef Def => def;
    public int QueueCount => queue.Count;
    /// <summary>队列上限：1 级 10 个，兵营每升 1 级 +5（2 级 15、3 级 20）</summary>
    public int QueueMax => 10 + 5 * ((data != null ? data.level : 1) - 1);
    public float SpawnInterval => def != null && def.isBarracks ? Mathf.Max(2.5f, 5f - 1.2f * (data != null ? data.level - 1 : 0)) : 5f;

    void Start()
    {
        data = Registry.I != null ? Registry.I.Get(id) : null;
        if (data == null) { enabled = false; return; }

        def = data.Def;
        team = data.team;
        baseScale = transform.localScale;

        if (def.isBarracks)
        {
            int dir = team == Defs.PlayerTeam ? 1 : -1;
            int rx = dir > 0 ? data.min.x + def.w + 1 : data.min.x - 1;
            rally = new Vector2Int(rx, data.min.y + def.h / 2);
        }
    }

    void Update()
    {
        if (data == null || !data.IsAlive) return;
        if (Time.timeScale == 0f) return;

        if (flashTimer > 0f)
        {
            flashTimer -= Time.deltaTime;
            float t = Mathf.Clamp01(flashTimer / 0.12f);
            transform.localScale = baseScale * (1f + 0.035f * t);
        }

        if (remote) return;   // 联机客户端只负责显示

        if (def.isBarracks) TickBarracks();
        if (def.rangeCells > 0) TickTower();
    }

    // ------------------------------------------------------------------ 兵营

    public void Enqueue(UnitKind k)
    {
        if (NetSession.IsClient) { NetSession.I.SendTrain(id, k); return; }
        if (remote) return;
        if (queue.Count >= QueueMax) return;
        var d = Defs.U(k);
        if (data == null || data.level < d.unlockBarracksLevel) return;
        if (!Economy.I.CanAfford(team, d.cost)) return;

        Economy.I.Spend(team, d.cost);   // 下单即扣费
        queue.Add(k);
        if (spawnTimer <= 0f) spawnTimer = 0.4f;
    }

    public void CancelQueue(int index)
    {
        if (NetSession.IsClient) { NetSession.I.SendCancelTrain(id, index); return; }
        if (remote) return;
        if (index < 0 || index >= queue.Count) return;
        var d = Defs.U(queue[index]);
        Economy.I.Refund(team, d.cost, 1f);   // 取消全额返还
        queue.RemoveAt(index);
    }

    void TickBarracks()
    {
        if (queue.Count == 0) { spawnTimer = 0f; return; }

        if (spawnTimer > 0f) { spawnTimer -= Time.deltaTime; return; }

        var k = queue[0];
        queue.RemoveAt(0);
        spawnTimer = SpawnInterval;
        SpawnUnit(k);
    }

    /// <summary>
    /// 出兵格：紧贴兵营正面（朝敌方那一侧）的门外一格，被占了就往外/往上下错一格。
    /// 绝不会跑到球场中线对面去。
    /// </summary>
    Vector2Int SpawnCell()
    {
        var g = GridMap.I;
        if (g == null || data == null) return rally;

        int dir = team == Defs.PlayerTeam ? 1 : -1;
        int frontX = dir > 0 ? data.min.x + def.w : data.min.x - 1;   // 兵营正面外沿
        int midY = data.min.y + def.h / 2;

        for (int step = 0; step < 5; step++)
        {
            int x = frontX + dir * step;
            if (!g.InBounds(x, midY)) break;
            if (g.width / 2 > 0)
            {
                if (dir > 0 && x >= g.width / 2) break;   // 玩家：不越过中线
                if (dir < 0 && x < g.width / 2) break;    // 敌方：同样
            }

            for (int dy = 0; dy <= 2; dy++)
            {
                if (dy == 0)
                {
                    if (g.IsWalkable(x, midY)) return new Vector2Int(x, midY);
                    continue;
                }
                if (g.IsWalkable(x, midY - dy)) return new Vector2Int(x, midY - dy);
                if (g.IsWalkable(x, midY + dy)) return new Vector2Int(x, midY + dy);
            }
        }

        // 门口挤满了，就退回“离兵营最近的可走格”
        return Pathfinder.NearestWalkable(new Vector2Int(frontX, midY), 6);
    }

    void SpawnUnit(UnitKind k)
    {
        var cell = SpawnCell();
        Unit.Spawn(team, k, cell, data != null ? data.level : 1);   // 兵营等级越高，出兵越强
        GameAudio.Spawn();
    }

    // ------------------------------------------------------------------ 防御塔

    void TickTower()
    {
        if (towerTarget != null && (!towerTarget.IsAlive || Vector3.Distance(towerTarget.Center, data.Center) > RangeMeters + 1.5f))
            towerTarget = null;

        retargetTimer -= Time.deltaTime;
        if (towerTarget == null && retargetTimer <= 0f)
        {
            retargetTimer = 0.25f;
            towerTarget = FindTarget();
        }

        if (fireTimer > 0f) fireTimer -= Time.deltaTime;
        if (towerTarget == null || fireTimer > 0f) return;

        fireTimer = def.interval;
        Fire(towerTarget);

        if (def.aoeCells > 0f) GameAudio.Cannon();
        else GameAudio.Arrow();
    }

    float RangeMeters => def.rangeCells * GridMap.I.CellSize;

    Unit FindTarget()
    {
        int enemy = team == Defs.PlayerTeam ? Defs.EnemyTeam : Defs.PlayerTeam;
        Unit best = null;
        float bestD = RangeMeters;
        var all = Unit.All;
        for (int i = 0; i < all.Count; i++)
        {
            var u = all[i];
            if (!u.IsAlive || u.team != enemy) continue;
            float d = Vector3.Distance(u.Center, data.Center);
            if (d < bestD) { bestD = d; best = u; }
        }
        return best;
    }

    void Fire(Unit target)
    {
        BlzFx.Burst(data.Center + new Vector3(0f, 0f, 0.6f), def.aoeCells > 0f ? new Color(1f, 0.75f, 0.3f) : new Color(1f, 0.9f, 0.55f),
                    def.aoeCells > 0f ? 10 : 4, 7f, 0.3f);

        int dmg = Mathf.RoundToInt(def.dmg * (data != null ? data.AttackMul : 1f));   // 等级加成

        if (def.aoeCells > 0f)
        {
            float radius = def.aoeCells * GridMap.I.CellSize;
            var all = Unit.All;
            int enemy = team == Defs.PlayerTeam ? Defs.EnemyTeam : Defs.PlayerTeam;
            for (int i = all.Count - 1; i >= 0; i--)
            {
                var u = all[i];
                if (!u.IsAlive || u.team != enemy) continue;
                if (Vector3.Distance(u.Center, target.Center) <= radius)
                    u.TakeDamage(dmg, null);
            }
        }
        else
        {
            target.TakeDamage(dmg, null);
        }
    }

    // ------------------------------------------------------------------ 表现回调

    public void Flash() { flashTimer = 0.12f; }

    public void ShowDamage() { }   // 血条由 HUD 统一绘制

    public void OnUpgraded()
    {
        transform.localScale = baseScale * (1f + 0.06f * (data != null ? data.level - 1 : 0));
        baseScale = transform.localScale;
    }
}

/// <summary>建筑生成工厂：校验 + 占地 + 生成占位模型</summary>
public static class BuildingFactory
{
    static Material sharedMaterial;

    static Material Shared()
    {
        if (sharedMaterial == null)
        {
            // 像素块面：平涂 + 硬边分档明暗，没有高光和渐变
            var sh = BlzShader.Find("FlatBlock");
            sharedMaterial = new Material(sh);
            sharedMaterial.color = Color.white;
            if (sharedMaterial.HasProperty("_Glossiness")) sharedMaterial.SetFloat("_Glossiness", 0f);
            if (sharedMaterial.HasProperty("_Metallic")) sharedMaterial.SetFloat("_Metallic", 0f);
        }
        return sharedMaterial;
    }

    static GameObject Cube(Transform parent, string name, Vector3 size, Vector3 localPos, Color color)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        var col = go.GetComponent<Collider>();
        if (col != null) Object.Destroy(col);
        go.transform.SetParent(parent, false);
        go.transform.localScale = size;
        go.transform.localPosition = localPos;

        var r = go.GetComponent<Renderer>();
        r.sharedMaterial = Shared();
        var mpb = new MaterialPropertyBlock();
        mpb.SetColor("_Color", color);
        r.SetPropertyBlock(mpb);
        return go;
    }

    /// <summary>是否可以在这里放建筑（不含钱与等级以外的其它限制）</summary>
    public static bool CanPlace(BuildingKind kind, int team, Vector2Int min, out string reason)
    {
        reason = "";
        var g = GridMap.I;
        var def = Defs.B(kind);
        if (g == null || def == null) { reason = "缺少网格数据"; return false; }

        if (min.x < 0 || min.y < 0 || min.x + def.w > g.Width || min.y + def.h > g.Height)
        { reason = "超出地图范围"; return false; }

        if (!g.AreaEmpty(min.x, min.y, def.w, def.h)) { reason = "这块地方被占了"; return false; }

        var hq = Registry.I.FindHQ(team);
        int hqLevel = hq != null ? hq.level : 1;
        if (hqLevel < def.unlockHqLevel) { reason = "需要大本营升到 " + def.unlockHqLevel + " 级"; return false; }

        if (def.unique && Registry.I.CountOfTeam(kind, team) > 0) { reason = "只能造一个"; return false; }

        if (!InBuildArea(team, min.x, min.y, def.w, def.h))
        { reason = "超出建造范围（只能建在自己半场）"; return false; }

        return true;
    }

    /// <summary>
    /// 建造范围 = 己方势力范围（整张地图对半分，中线为界）。
    /// 不再有「三分之一」的限制。
    /// </summary>
    public static bool InBuildArea(int team, int x, int y, int w, int h)
    {
        var g = GridMap.I;
        if (g == null) return false;

        int half = g.Width / 2;
        if (team == Defs.PlayerTeam) return x >= 0 && x + w <= half;
        return x >= half && x + w <= g.Width;
    }

    public static PlacedBuilding Place(BuildingKind kind, int team, Vector2Int min, int level = 1)
    {
        var b = Registry.I.Add(kind, team, min, level);
        if (b == null) return null;

        BuildVisual(b, kind, team, min, false);
        GameAudio.Build();
        return b;
    }

    /// <summary>联机客户端：按主机给的 id 还原一座建筑，不走花费与音效</summary>
    public static PlacedBuilding PlaceRemote(int id, BuildingKind kind, int team, Vector2Int min, int level)
    {
        var b = Registry.I.Add(kind, team, min, level, id);
        if (b == null) return null;

        BuildVisual(b, kind, team, min, true);
        return b;
    }

    static void BuildVisual(PlacedBuilding b, BuildingKind kind, int team, Vector2Int min, bool remote)
    {
        var def = Defs.B(kind);

        var g = GridMap.I;
        float cell = g.CellSize;
        float wWorld = def.w * cell;
        float hWorld = def.h * cell;

        var root = new GameObject(def.en + "_" + team);
        Vector3 center = g.RectCenter(min.x, min.y, def.w, def.h);
        // 建筑底边贴在所占地格的底边上，绝不浮空
        root.transform.position = new Vector3(center.x, g.Origin.y + min.y * cell, g.PlaneZ - 0.6f);

        Color teamC = Defs.TeamColor(team);
        Color bodyC = Color.Lerp(def.color, teamC, 0.30f);

        // 底座（贴地）
        Cube(root.transform, "Base", new Vector3(wWorld * 1.0f, 0.36f, 1.35f),
             new Vector3(0f, 0.18f, 0f), Color.Lerp(bodyC, Color.black, 0.45f));

        // 主体：高度正好铺满占格
        Cube(root.transform, "Body", new Vector3(wWorld * 0.92f, hWorld * 0.94f, 1.2f),
             new Vector3(0f, hWorld * 0.47f + 0.3f, 0f), bodyC);

        // 队伍色环带
        Cube(root.transform, "Band", new Vector3(wWorld * 0.95f, hWorld * 0.09f, 1.24f),
             new Vector3(0f, hWorld * 0.80f, 0f), teamC);

        // 顶部装饰
        if (kind == BuildingKind.Headquarters)
        {
            Cube(root.transform, "Spire", new Vector3(0.5f, hWorld * 0.22f, 0.5f),
                 new Vector3(0f, hWorld * 1.05f, 0f), teamC);
            Cube(root.transform, "Banner", new Vector3(1.5f, 1.1f, 0.12f),
                 new Vector3(0f, hWorld * 1.02f, 0f), teamC);
        }
        else if (def.rangeCells > 0)
        {
            Cube(root.transform, "Barrel", new Vector3(0.55f, def.rangeCells > 5 ? 0.5f : 0.9f, 1.0f),
                 new Vector3(0f, hWorld * 0.92f, 0.12f), Color.Lerp(bodyC, Color.black, 0.55f));
        }
        else if (def.isBarracks)
        {
            Cube(root.transform, "FlagPole", new Vector3(0.12f, 2.2f, 0.12f),
                 new Vector3(wWorld * 0.42f, hWorld + 1.0f, 0f), Color.gray);
            Cube(root.transform, "Flag", new Vector3(1.0f, 0.7f, 0.08f),
                 new Vector3(wWorld * 0.42f + 0.5f, hWorld + 1.7f, 0f), teamC);
        }
        else
        {
            Cube(root.transform, "Cap", new Vector3(wWorld * 0.55f, 0.5f, 1.0f),
                 new Vector3(0f, hWorld * 0.99f, 0f), Color.Lerp(bodyC, Color.white, 0.15f));
        }

        var rt = root.AddComponent<BuildingRuntime>();
        rt.id = b.id;
        rt.kind = kind;
        rt.team = team;
        rt.remote = remote;
        b.rt = rt;
    }
}
