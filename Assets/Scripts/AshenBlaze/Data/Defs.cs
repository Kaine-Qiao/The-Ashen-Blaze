using System.Collections.Generic;
using UnityEngine;

/* =====================================================================
 *  《灰烬之焰》核心数值表
 *  所有数值都是我（AI）先给的标准值，全部集中在 Defs.cs，改这里就行。
 * ===================================================================== */

public enum ResKind { Food = 0, Wood = 1, Stone = 2, Gold = 3 }

public enum BuildingKind
{
    Headquarters = 0,  // 大本营 4x4
    Farm = 1,          // 资源塔·粮
    LumberMill = 2,    // 资源塔·木
    Quarry = 3,        // 资源塔·石
    GoldMine = 4,      // 资源塔·金
    ArrowTower = 5,    // 防御塔·箭塔
    CannonTower = 6,   // 防御塔·炮塔
    Barracks = 7       // 兵营 3x3
}

public enum UnitKind
{
    Shield = 0,   // 盾兵
    Spear = 1,    // 长枪兵
    Cavalry = 2,  // 骑兵
    Assassin = 3, // 刺客
    Archer = 4    // 弓箭手
}

public class BuildingDef
{
    public BuildingKind kind;
    public string cn, en;
    public int w = 2, h = 2;
    public int[] cost = new int[4];
    public int hp = 800;
    public int armor;
    public int unlockHqLevel = 1;   // 需要大本营等级
    public bool unique;             // 全图唯一（大本营）
    public bool isResourceTower;
    public ResKind res;
    public int income;              // 每秒产出
    public int rangeCells;          // 射程（格），0 = 不是塔
    public int dmg;
    public float interval = 1f;
    public float aoeCells;          // 0 = 单体
    public bool isBarracks;
    public Color color = Color.gray;
    public float height = 4f;

    // 升级成长：每提升 1 级，血量 / 攻击力的加成比例
    public float hpPerLevel = 0.45f;
    public float dmgPerLevel = 0.35f;
}

public class UnitDef
{
    public UnitKind kind;
    public string cn, en;
    public int hp = 100;
    public int dmg = 10;
    public float interval = 1f;
    public float range = 2.5f;   // 米
    public float speed = 3f;     // 米/秒
    public int armor;
    public float crit;           // 暴击率
    public float dodge;          // 闪避率
    public int[] cost = new int[4];
    public int unlockBarracksLevel = 1;
    public Color color = Color.white;
    public float size = 0.85f;

    // 兵营等级带来的成长：每 1 级，士兵的血量 / 攻击力加成比例
    public float hpPerLevel = 0.15f;
    public float dmgPerLevel = 0.12f;
}

public static class Defs
{
    public const int PlayerTeam = 1;
    public const int EnemyTeam = 2;

    public static readonly Color TeamColor1 = new Color(0.32f, 0.62f, 1f);
    public static readonly Color TeamColor2 = new Color(1f, 0.36f, 0.30f);

    public static readonly BuildingDef[] Buildings =
    {
        new BuildingDef {
            kind = BuildingKind.Headquarters, cn = "大本营", en = "Stronghold",
            w = 4, h = 4, cost = new int[]{ 0, 0, 0, 0 },
            hp = 3000, armor = 4, unique = true,
            isResourceTower = true, res = ResKind.Food, income = 2,
            color = new Color(0.95f, 0.82f, 0.40f), height = 9f
        },
        new BuildingDef {
            kind = BuildingKind.Farm, cn = "农田塔", en = "Farm Tower",
            w = 2, h = 2, cost = new int[]{ 0, 40, 0, 30 },
            hp = 700, armor = 2,
            isResourceTower = true, res = ResKind.Food, income = 8,
            color = new Color(0.55f, 0.80f, 0.42f), height = 3.4f
        },
        new BuildingDef {
            kind = BuildingKind.LumberMill, cn = "伐木塔", en = "Lumber Tower",
            w = 2, h = 2, cost = new int[]{ 0, 0, 30, 30 },
            hp = 700, armor = 2,
            isResourceTower = true, res = ResKind.Wood, income = 6,
            color = new Color(0.62f, 0.45f, 0.28f), height = 3.4f
        },
        new BuildingDef {
            kind = BuildingKind.Quarry, cn = "采石塔", en = "Quarry Tower",
            w = 2, h = 2, cost = new int[]{ 0, 50, 0, 35 },
            hp = 800, armor = 3,
            isResourceTower = true, res = ResKind.Stone, income = 4,
            color = new Color(0.60f, 0.62f, 0.66f), height = 3.6f
        },
        new BuildingDef {
            kind = BuildingKind.GoldMine, cn = "铸金塔", en = "Gold Tower",
            w = 2, h = 2, cost = new int[]{ 0, 50, 40, 0 },
            hp = 700, armor = 2,
            isResourceTower = true, res = ResKind.Gold, income = 5,
            color = new Color(0.90f, 0.72f, 0.22f), height = 3.4f
        },
        new BuildingDef {
            kind = BuildingKind.ArrowTower, cn = "箭塔", en = "Arrow Tower",
            w = 1, h = 1, cost = new int[]{ 0, 60, 40, 30 },
            hp = 500, armor = 3,
            rangeCells = 6, dmg = 14, interval = 0.9f,
            color = new Color(0.72f, 0.72f, 0.78f), height = 6f
        },
        new BuildingDef {
            kind = BuildingKind.CannonTower, cn = "炮塔", en = "Cannon Tower",
            w = 2, h = 2, cost = new int[]{ 0, 60, 90, 90 },
            hp = 900, armor = 4, unlockHqLevel = 2,
            rangeCells = 4, dmg = 26, interval = 1.8f, aoeCells = 1.2f,
            color = new Color(0.45f, 0.44f, 0.48f), height = 8.5f
        },
        new BuildingDef {
            kind = BuildingKind.Barracks, cn = "兵营", en = "Barracks",
            w = 3, h = 3, cost = new int[]{ 0, 150, 100, 100 },
            hp = 1200, armor = 3, isBarracks = true,
            color = new Color(0.66f, 0.58f, 0.50f), height = 6f
        }
    };

    public static readonly UnitDef[] Units =
    {
        new UnitDef {
            kind = UnitKind.Shield, cn = "盾兵", en = "Shieldman",
            hp = 240, dmg = 12, interval = 1.2f, range = 2.2f, speed = 2.2f,
            armor = 6, crit = 0.05f, dodge = 0.05f,
            cost = new int[]{ 60, 0, 0, 25 }, unlockBarracksLevel = 1,
            color = new Color(0.52f, 0.58f, 0.70f), size = 0.95f
        },
        new UnitDef {
            kind = UnitKind.Spear, cn = "长枪兵", en = "Spearman",
            hp = 150, dmg = 17, interval = 1.1f, range = 3.0f, speed = 2.6f,
            armor = 3, crit = 0.10f, dodge = 0.08f,
            cost = new int[]{ 45, 0, 0, 25 }, unlockBarracksLevel = 1,
            color = new Color(0.80f, 0.74f, 0.52f), size = 0.85f
        },
        new UnitDef {
            kind = UnitKind.Cavalry, cn = "骑兵", en = "Cavalry",
            hp = 200, dmg = 24, interval = 1.3f, range = 2.4f, speed = 4.6f,
            armor = 4, crit = 0.15f, dodge = 0.10f,
            cost = new int[]{ 85, 0, 0, 45 }, unlockBarracksLevel = 2,
            color = new Color(0.78f, 0.46f, 0.30f), size = 1.05f
        },
        new UnitDef {
            kind = UnitKind.Assassin, cn = "刺客", en = "Assassin",
            hp = 95, dmg = 28, interval = 0.7f, range = 1.8f, speed = 4.2f,
            armor = 1, crit = 0.35f, dodge = 0.20f,
            cost = new int[]{ 35, 0, 0, 50 }, unlockBarracksLevel = 3,
            color = new Color(0.55f, 0.38f, 0.72f), size = 0.78f
        },
        new UnitDef {
            kind = UnitKind.Archer, cn = "弓箭手", en = "Archer",
            hp = 85, dmg = 24, interval = 1.0f, range = 9f, speed = 2.8f,
            armor = 0, crit = 0.15f, dodge = 0.08f,
            cost = new int[]{ 35, 25, 0, 20 }, unlockBarracksLevel = 1,
            color = new Color(0.56f, 0.76f, 0.42f), size = 0.82f
        }
    };

    public static BuildingDef B(BuildingKind k)
    {
        for (int i = 0; i < Buildings.Length; i++) if (Buildings[i].kind == k) return Buildings[i];
        return null;
    }

    public static UnitDef U(UnitKind k)
    {
        for (int i = 0; i < Units.Length; i++) if (Units[i].kind == k) return Units[i];
        return null;
    }

    public static string ResCN(ResKind r)
    {
        switch (r)
        {
            case ResKind.Food: return "粮";
            case ResKind.Wood: return "木";
            case ResKind.Stone: return "石";
            default: return "金";
        }
    }

    public static string ResEN(ResKind r)
    {
        switch (r)
        {
            case ResKind.Food: return "Food";
            case ResKind.Wood: return "Wood";
            case ResKind.Stone: return "Stone";
            default: return "Gold";
        }
    }

    public static Color TeamColor(int team) => team == PlayerTeam ? TeamColor1 : TeamColor2;

    /// <summary>造价转成一行可读文本，例如 "木40 金30"</summary>
    public static string CostText(int[] cost)
    {
        if (cost == null) return "—";
        string s = "";
        for (int i = 0; i < 4; i++)
            if (cost[i] > 0) s += ResCN((ResKind)i) + cost[i] + " ";
        return s.Trim();
    }

    /// <summary>带资源色的造价文本（富文本，按钮里用）</summary>
    public static string CostRich(int[] cost)
    {
        if (cost == null) return "—";
        string s = "";
        for (int i = 0; i < 4; i++)
            if (cost[i] > 0) s += "<color=" + ResHex((ResKind)i) + ">" + ResCN((ResKind)i) + cost[i] + "</color> ";
        return s.Trim();
    }

    public static string ResHex(ResKind r)
    {
        switch (r)
        {
            case ResKind.Food: return "#e3b565";
            case ResKind.Wood: return "#93c06a";
            case ResKind.Stone: return "#b8c0c8";
            default: return "#ffd24a";
        }
    }
}

/* =====================================================================
 *  A* 寻路（8 方向，允许走对角线；对角穿墙角会额外检查两个正交邻居）
 * ===================================================================== */
public static class Pathfinder
{
    struct Node
    {
        public int idx;
        public float g;
        public float f;
    }

    static readonly int[] DX = { 1, -1, 0, 0, 1, 1, -1, -1 };
    static readonly int[] DY = { 0, 0, 1, -1, 1, -1, 1, -1 };

    public static List<Vector2Int> FindPath(Vector2Int start, Vector2Int goal, int maxNodes = 6000)
    {
        var g = GridMap.I;
        var result = new List<Vector2Int>();
        if (g == null) return result;
        if (!g.InBounds(goal.x, goal.y) || !g.IsWalkable(goal.x, goal.y)) return result;

        int w = g.Width;
        int total = w * g.Height;

        int si = start.y * w + start.x;
        int gi = goal.y * w + goal.x;

        var gScore = new float[total];
        var fScore = new float[total];
        var cameFrom = new int[total];
        var closed = new bool[total];
        var open = new bool[total];

        for (int i = 0; i < total; i++) { gScore[i] = float.MaxValue; fScore[i] = float.MaxValue; cameFrom[i] = -1; }

        gScore[si] = 0f;
        fScore[si] = H(start, goal);

        // 简单二叉堆
        var heap = new List<Node>();
        Push(heap, new Node { idx = si, g = 0f, f = fScore[si] });
        open[si] = true;

        int expanded = 0;

        while (heap.Count > 0)
        {
            Node cur = Pop(heap);
            if (cur.idx == gi)
            {
                // 回溯
                int c = gi;
                while (c != -1)
                {
                    result.Add(new Vector2Int(c % w, c / w));
                    c = cameFrom[c];
                }
                result.Reverse();
                return result;
            }

            if (closed[cur.idx]) continue;
            closed[cur.idx] = true;
            if (++expanded > maxNodes) break;

            int cx = cur.idx % w;
            int cy = cur.idx / w;

            for (int k = 0; k < 8; k++)
            {
                int nx = cx + DX[k];
                int ny = cy + DY[k];
                if (!g.IsWalkable(nx, ny)) continue;

                // 对角穿墙角检查
                if (k >= 4 && (!g.IsWalkable(cx + DX[k], cy) || !g.IsWalkable(cx, cy + DY[k]))) continue;

                int ni = ny * w + nx;
                if (closed[ni]) continue;

                float step = (k >= 4) ? 1.4142f : 1f;
                float ng = gScore[cur.idx] + step;
                if (ng >= gScore[ni]) continue;

                cameFrom[ni] = cur.idx;
                gScore[ni] = ng;
                fScore[ni] = ng + H(new Vector2Int(nx, ny), goal);
                if (!open[ni]) { open[ni] = true; Push(heap, new Node { idx = ni, g = ng, f = fScore[ni] }); }
                else Push(heap, new Node { idx = ni, g = ng, f = fScore[ni] });
            }
        }
        return result;
    }

    static float H(Vector2Int a, Vector2Int b)
    {
        int dx = Mathf.Abs(a.x - b.x);
        int dy = Mathf.Abs(a.y - b.y);
        return (dx + dy) + (1.4142f - 2f) * Mathf.Min(dx, dy);
    }

    static void Push(List<Node> heap, Node n)
    {
        heap.Add(n);
        int i = heap.Count - 1;
        while (i > 0)
        {
            int p = (i - 1) / 2;
            if (heap[p].f <= heap[i].f) break;
            var tmp = heap[p]; heap[p] = heap[i]; heap[i] = tmp;
            i = p;
        }
    }

    static Node Pop(List<Node> heap)
    {
        Node top = heap[0];
        int last = heap.Count - 1;
        heap[0] = heap[last];
        heap.RemoveAt(last);
        int i = 0;
        while (true)
        {
            int l = i * 2 + 1, r = l + 1, m = i;
            if (l < heap.Count && heap[l].f < heap[m].f) m = l;
            if (r < heap.Count && heap[r].f < heap[m].f) m = r;
            if (m == i) break;
            var tmp = heap[m]; heap[m] = heap[i]; heap[i] = tmp;
            i = m;
        }
        return top;
    }

    /// <summary>找一个离目标最近的可走格（目标格被建筑占住时用）</summary>
    public static Vector2Int NearestWalkable(Vector2Int cell, int maxRadius = 6)
    {
        var g = GridMap.I;
        if (g == null) return cell;
        if (g.IsWalkable(cell.x, cell.y)) return cell;
        for (int r = 1; r <= maxRadius; r++)
        {
            for (int dy = -r; dy <= r; dy++)
                for (int dx = -r; dx <= r; dx++)
                {
                    if (Mathf.Abs(dx) != r && Mathf.Abs(dy) != r) continue;
                    int x = cell.x + dx, y = cell.y + dy;
                    if (g.IsWalkable(x, y)) return new Vector2Int(x, y);
                }
        }
        return cell;
    }
}
