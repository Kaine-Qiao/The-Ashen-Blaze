using UnityEngine;

/// <summary>
/// 敌方 AI：先铺资源塔 → 攒够造兵营 → 持续出兵 → 定期成波进攻。
/// 难度只影响节奏与少量资源补贴，不改数值表。
/// </summary>
public class EnemyAI : MonoBehaviour
{
    public static EnemyAI I { get; private set; }

    [Tooltip("0 简单 / 1 普通 / 2 困难")]
    public int difficulty = 1;
    public bool enabledAI = true;

    float thinkTimer = 4f;
    float waveTimer = 50f;

    static readonly BuildingKind[] EcoOrder =
    {
        BuildingKind.Farm, BuildingKind.LumberMill, BuildingKind.Quarry, BuildingKind.GoldMine
    };

    int Team => Defs.EnemyTeam;

    float WaveInterval => difficulty == 0 ? 45f : difficulty == 1 ? 32f : 22f;

    void Awake() { I = this; }

    /// <summary>每局开始重置节奏计时（否则重开一局会沿用上一局的倒计时）</summary>
    public void ResetForGame()
    {
        thinkTimer = 3f;
        waveTimer = WaveInterval * 0.85f;
    }

    void Update()
    {
        if (!enabledAI) return;
        if (GameManager.I == null || GameManager.I.State != GameState.Playing) return;
        if (Time.timeScale == 0f) return;

        float dt = Time.deltaTime;
        thinkTimer -= dt;
        waveTimer -= dt;

        if (thinkTimer <= 0f) { thinkTimer = 2.2f; Think(); }
        if (waveTimer <= 0f) { waveTimer = WaveInterval; LaunchWave(); }
    }

    void Think()
    {
        var hq = Registry.I.FindHQ(Team);
        if (hq == null) return;

        if (difficulty >= 2) Economy.I.Add(Team, ResKind.Gold, 2);

        // 四种资源塔，缺哪种补哪种
        for (int i = 0; i < EcoOrder.Length; i++)
        {
            if (Registry.I.CountOfTeam(EcoOrder[i], Team) == 0)
            {
                if (TryBuild(EcoOrder[i])) return;
            }
        }

        // 兵营
        if (Registry.I.CountOfTeam(BuildingKind.Barracks, Team) == 0)
        {
            if (TryBuild(BuildingKind.Barracks)) return;
        }

        // 偶尔补一座箭塔守家
        if (Registry.I.CountOfTeam(BuildingKind.ArrowTower, Team) < 2 &&
            Economy.I.Get(Team, ResKind.Gold) > 320 && Random.value < 0.35f)
        {
            if (TryBuild(BuildingKind.ArrowTower)) return;
        }

        // 大本营升级
        if (hq.level < 3 && Economy.I.Get(Team, ResKind.Gold) > 700 && Economy.I.Get(Team, ResKind.Wood) > 500)
        {
            var cost = BuildingPlacer.I != null ? BuildingPlacer.I.UpgradeCost(hq) : null;
            if (cost != null && Economy.I.Spend(Team, cost)) { Registry.I.Upgrade(hq); return; }
        }

        TrainUnits();
    }

    void TrainUnits()
    {
        var barracks = Registry.I.All.FindAll(b => b.team == Team && b.kind == BuildingKind.Barracks && b.IsAlive);
        if (barracks.Count == 0) return;

        for (int i = 0; i < barracks.Count; i++)
        {
            var rt = barracks[i].rt;
            if (rt == null || rt.QueueCount >= rt.QueueMax) continue;

            UnitKind k = PickUnit(barracks[i].level);
            rt.Enqueue(k);
        }
    }

    UnitKind PickUnit(int barracksLevel)
    {
        float r = Random.value;
        if (barracksLevel >= 3 && r < 0.18f) return UnitKind.Assassin;
        if (barracksLevel >= 2 && r < 0.42f) return UnitKind.Cavalry;
        if (r < 0.62f) return UnitKind.Spear;
        if (r < 0.82f) return UnitKind.Shield;
        return UnitKind.Archer;
    }

    bool TryBuild(BuildingKind kind)
    {
        var def = Defs.B(kind);
        if (!Economy.I.CanAfford(Team, def.cost)) return false;

        var hq = Registry.I.FindHQ(Team);
        if (hq == null) return false;

        var g = GridMap.I;
        for (int attempt = 0; attempt < 80; attempt++)
        {
            int cx = hq.min.x + Random.Range(-10, 12);
            int cy = hq.min.y + Random.Range(-8, 10);
            int x = Mathf.Clamp(cx, 0, g.Width - def.w);
            int y = Mathf.Clamp(cy, 0, g.Height - def.h);
            var min = new Vector2Int(x, y);

            if (!BuildingFactory.CanPlace(kind, Team, min, out _)) continue;
            if (!Economy.I.Spend(Team, def.cost)) return false;
            BuildingFactory.Place(kind, Team, min);
            return true;
        }
        return false;
    }

    void LaunchWave()
    {
        var hq = Registry.I.FindHQ(Defs.PlayerTeam);
        if (hq == null) return;

        Vector3 target = hq.Center;
        var all = Unit.All;
        for (int i = 0; i < all.Count; i++)
        {
            var u = all[i];
            if (!u.IsAlive || u.team != Team) continue;
            u.CommandMove(target);
        }
    }
}
