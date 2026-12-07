using System.Collections.Generic;
using UnityEngine;

/// <summary>一座已经落地的建筑（纯数据，视图在 BuildingRuntime 上）</summary>
public class PlacedBuilding
{
    public int id;
    public BuildingKind kind;
    public int team;
    public Vector2Int min;      // 左下角格
    public int hp;
    public int maxHp;
    public int level = 1;
    public BuildingRuntime rt;

    public bool IsAlive => hp > 0;
    public BuildingDef Def => Defs.B(kind);
    public int W => Defs.B(kind).w;
    public int H => Defs.B(kind).h;

    public Color TeamColor => Defs.TeamColor(team);

    /// <summary>当前等级的血量倍率（1 级 = 1.0）</summary>
    public float HpMul => 1f + Def.hpPerLevel * (level - 1);

    /// <summary>当前等级的攻击力倍率（1 级 = 1.0）</summary>
    public float AttackMul => 1f + Def.dmgPerLevel * (level - 1);

    /// <summary>建筑中心（世界）</summary>
    public Vector3 Center
    {
        get
        {
            var g = GridMap.I;
            return g.RectCenter(min.x, min.y, W, H);
        }
    }

    /// <summary>点到建筑矩形的最短距离（米），在内部返回 0</summary>
    public float DistanceTo(Vector3 p)
    {
        var g = GridMap.I;
        float minX = g.Origin.x + min.x * g.CellSize;
        float maxX = minX + W * g.CellSize;
        float minY = g.Origin.y + min.y * g.CellSize;
        float maxY = minY + H * g.CellSize;
        float dx = Mathf.Max(minX - p.x, p.x - maxX, 0f);
        float dy = Mathf.Max(minY - p.y, p.y - maxY, 0f);
        return Mathf.Sqrt(dx * dx + dy * dy);
    }

    public bool ContainsPoint(Vector3 p)
    {
        var g = GridMap.I;
        float minX = g.Origin.x + min.x * g.CellSize;
        float maxX = minX + W * g.CellSize;
        float minY = g.Origin.y + min.y * g.CellSize;
        float maxY = minY + H * g.CellSize;
        return p.x >= minX && p.x <= maxX && p.y >= minY && p.y <= maxY;
    }
}

/// <summary>所有建筑的登记处：占地、伤害结算、摧毁、升级</summary>
public class Registry : MonoBehaviour
{
    public static Registry I { get; private set; }

    public readonly List<PlacedBuilding> All = new List<PlacedBuilding>();
    int nextId = 1;

    void Awake() { I = this; }

    public PlacedBuilding Add(BuildingKind kind, int team, Vector2Int min, int level = 1, int forceId = 0)
    {
        var def = Defs.B(kind);
        if (def == null) { Debug.LogError("未知建筑类型: " + kind); return null; }

        int bid = forceId > 0 ? forceId : nextId;
        if (bid >= nextId) nextId = bid + 1;

        var b = new PlacedBuilding
        {
            id = bid,
            kind = kind,
            team = team,
            min = min,
            level = level
        };
        b.maxHp = Mathf.RoundToInt(def.hp * (1f + def.hpPerLevel * (level - 1)));
        b.hp = b.maxHp;

        All.Add(b);
        GridMap.I.Occupy(min.x, min.y, def.w, def.h, b.id);
        return b;
    }

    public PlacedBuilding Get(int id)
    {
        for (int i = 0; i < All.Count; i++) if (All[i].id == id) return All[i];
        return null;
    }

    public PlacedBuilding FindHQ(int team)
    {
        for (int i = 0; i < All.Count; i++)
        {
            var b = All[i];
            if (b.team == team && b.kind == BuildingKind.Headquarters && b.IsAlive) return b;
        }
        return null;
    }

    public List<PlacedBuilding> OfTeam(int team)
    {
        var list = new List<PlacedBuilding>();
        for (int i = 0; i < All.Count; i++)
            if (All[i].team == team && All[i].IsAlive) list.Add(All[i]);
        return list;
    }

    /// <summary>施加伤害（已含护甲减免）。返回该建筑是否因此被摧毁。</summary>
    public bool ApplyDamage(int id, int raw)
    {
        var b = Get(id);
        if (b == null || !b.IsAlive) return false;

        int dmg = Mathf.Max(1, raw - b.Def.armor);
        b.hp -= dmg;

        if (b.rt != null)
        {
            b.rt.Flash();
            b.rt.ShowDamage();
        }

        if (b.hp > 0)
        {
            GameAudio.Hit();
            return false;
        }

        BlzFx.Burst(b.Center, new Color(1f, 0.62f, 0.28f), 14, 8f, 0.6f, 0.24f);
        GameAudio.Explosion();
        Remove(b);
        return true;
    }

    public void Remove(PlacedBuilding b)
    {
        All.Remove(b);
        GridMap.I.Release(b.id);
        if (b.rt != null) Destroy(b.rt.gameObject);
        b.hp = 0;
    }

    /// <summary>升级：按建筑自身的成长系数同时提升血量上限与攻击力（塔/兵营/大本营）。</summary>
    public void Upgrade(PlacedBuilding b)
    {
        if (b == null || b.level >= 3) return;
        b.level++;
        b.maxHp = Mathf.RoundToInt(b.Def.hp * (1f + b.Def.hpPerLevel * (b.level - 1)));
        b.hp = b.maxHp;
        if (b.rt != null) b.rt.OnUpgraded();
    }

    public int CountOfTeam(BuildingKind kind, int team)
    {
        int n = 0;
        for (int i = 0; i < All.Count; i++)
            if (All[i].team == team && All[i].kind == kind && All[i].IsAlive) n++;
        return n;
    }

    /// <summary>找该方离 p 最近的建筑（不分配内存，士兵每帧都会调用）</summary>
    public PlacedBuilding NearestBuilding(int team, Vector3 p, float maxDist)
    {
        PlacedBuilding best = null;
        float bestD = maxDist;
        for (int i = 0; i < All.Count; i++)
        {
            var b = All[i];
            if (!b.IsAlive || b.team != team) continue;
            float d = b.DistanceTo(p);
            if (d < bestD) { bestD = d; best = b; }
        }
        return best;
    }
}
