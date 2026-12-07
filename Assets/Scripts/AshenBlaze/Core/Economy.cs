using UnityEngine;

/// <summary>四资源经济（粮/木/石/金），产出按建筑每秒入账，无资源点、无维护费、无交易。</summary>
public class Economy : MonoBehaviour
{
    public static Economy I { get; private set; }

    public int cap = 9999;

    readonly int[,] res = new int[3, 4];   // [team 1..2][res]
    float incomeAcc;

    void Awake() { I = this; }

    public int Get(int team, ResKind k) => res[team, (int)k];

    public void Add(int team, ResKind k, int v)
        => res[team, (int)k] = Mathf.Clamp(res[team, (int)k] + v, 0, cap);

    public void Set(int team, ResKind k, int v)
        => res[team, (int)k] = Mathf.Clamp(v, 0, cap);

    public bool CanAfford(int team, int[] cost)
    {
        if (cost == null) return true;
        for (int i = 0; i < 4; i++) if (res[team, i] < cost[i]) return false;
        return true;
    }

    public bool Spend(int team, int[] cost)
    {
        if (!CanAfford(team, cost)) return false;
        for (int i = 0; i < 4; i++) res[team, i] -= cost[i];
        return true;
    }

    public void Refund(int team, int[] cost, float ratio)
    {
        if (cost == null) return;
        for (int i = 0; i < 4; i++) Add(team, (ResKind)i, Mathf.RoundToInt(cost[i] * ratio));
    }

    public int[] Snapshot(int team)
        => new int[] { res[team, 0], res[team, 1], res[team, 2], res[team, 3] };

    public void Restore(int team, int[] v)
    {
        if (v == null) return;
        for (int i = 0; i < 4 && i < v.Length; i++) res[team, i] = Mathf.Clamp(v[i], 0, cap);
    }

    void Update()
    {
        if (NetSession.IsClient) return;   // 客户端资源完全由主机快照决定
        if (Time.timeScale == 0f) return;
        if (Registry.I == null) return;

        incomeAcc += Time.deltaTime;
        if (incomeAcc < 0.5f) return;

        float dt = incomeAcc;
        incomeAcc = 0f;

        var all = Registry.I.All;
        for (int i = 0; i < all.Count; i++)
        {
            var b = all[i];
            if (!b.IsAlive) continue;
            var d = b.Def;
            if (d.income > 0) Add(b.team, d.res, Mathf.RoundToInt(d.income * dt));
        }
    }

    /// <summary>开局资源：够造两座资源塔（农田塔 + 伐木塔）还有余量</summary>
    public void ResetToStart()
    {
        for (int t = 1; t <= 2; t++)
        {
            res[t, (int)ResKind.Food] = 300;
            res[t, (int)ResKind.Wood] = 300;
            res[t, (int)ResKind.Stone] = 200;
            res[t, (int)ResKind.Gold] = 250;
        }
    }

    public void Clear()
    {
        for (int t = 0; t < 3; t++)
            for (int k = 0; k < 4; k++) res[t, k] = 0;
    }
}
