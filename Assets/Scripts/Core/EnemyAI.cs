using UnityEngine;

public class EnemyAI : MonoBehaviour
{
    float timer;
    System.Random rng = new System.Random(12345);

    AiParams P { get { return BattleManager.I.LevelDef.Ai; } }
    BattleManager M { get { return BattleManager.I; } }
    FactionState St { get { return M.Enemy; } }

    void Update()
    {
        if (!M.Running || M.Paused || M.Over) return;
        timer -= Time.deltaTime;
        if (timer > 0f) return;
        timer = P.DecisionInterval;
        Decide();
    }

    void Decide()
    {
        int ore = CountById("ore");
        int wood = CountById("wood");
        int foodT = CountById("food");
        int barr = M.CountBuildings(Faction.Enemy, TowerCategory.Barracks);
        int def = M.CountBuildings(Faction.Enemy, TowerCategory.Defense);
        int res = M.CountBuildings(Faction.Enemy, TowerCategory.Resource);

        // ---------- 发育骨架（买不起则尝试下一项，避免死锁） ----------
        if (ore < 1 && TryBuild("ore")) return;
        if (wood < 1 && TryBuild("wood")) return;
        if (ore < 2 && TryBuild("ore")) return;
        if (foodT < 1 && TryBuild("food")) return;
        if (barr < 1 && TryBuild("inf")) return;
        if (def < 1 && TryBuild("arrow")) return;

        // ---------- 动态决策 ----------
        int myUnits = M.EnemyUnits.Count;
        int playerUnits = M.PlayerUnits.Count;

        // 资源塔目标
        if (res < P.ResourceTarget)
        {
            if (ore <= wood) { if (TryBuild("ore")) return; if (TryBuild("wood")) return; }
            else { if (TryBuild("wood")) return; if (TryBuild("ore")) return; }
        }

        // 干粮产出不足
        if (foodT < 2 && St.Food < 40) { if (TryBuild("food")) return; }

        // 玩家兵力碾压 -> 转防守
        if (playerUnits > myUnits * 1.5f + 3)
        {
            if (def < P.DefenseTarget) { if (TryBuild("arrow")) return; if (TryBuild("cannon")) return; }
            if (TryUpgradeBarracks()) return;
            if (TryUpgradeBase()) return;
            if (TryBuild("arrow")) return;
            return;
        }

        // 扩兵
        if (barr < P.BarracksTarget) { if (TryBuild(MirrorBarracks())) return; }

        // 防御
        if (def < P.DefenseTarget) { if (TryBuild("arrow")) return; if (TryBuild("cannon")) return; }

        // 文化塔（研究后）
        if (St.ArrowArrayUnlocked && M.CountBuildings(Faction.Enemy, TowerCategory.Culture) < 2)
        {
            if (TryBuild("array")) return;
        }

        // 科技
        if (TryResearch()) return;

        // 升级
        if (TryUpgradeBase()) return;
        if (TryUpgradeTowers()) return;
    }

    int CountById(string id)
    {
        int n = 0;
        for (int i = 0; i < M.Buildings.Count; i++)
        {
            var b = M.Buildings[i];
            if (b.IsAlive && b.Faction == Faction.Enemy && b.Def.Id == id) n++;
        }
        return n;
    }

    string MirrorBarracks()
    {
        int inf = 0, arc = 0, shd = 0, cav = 0, asm = 0;
        for (int i = 0; i < M.Buildings.Count; i++)
        {
            var b = M.Buildings[i];
            if (!b.IsAlive || b.Faction != Faction.Player || b.Def.Category != TowerCategory.Barracks) continue;
            switch (b.Def.Unit)
            {
                case UnitType.Infantry: inf++; break;
                case UnitType.Archer: arc++; break;
                case UnitType.Shield: shd++; break;
                case UnitType.Cavalry: cav++; break;
                case UnitType.Assassin: asm++; break;
            }
        }
        int max = Mathf.Max(inf, Mathf.Max(arc, Mathf.Max(shd, Mathf.Max(cav, asm))));
        if (max == 0) return "inf";
        if (inf == max) return "inf";
        if (arc == max) return "arc";
        if (shd == max) return "shd";
        if (cav == max) return "cav";
        return "asm";
    }

    bool TryBuild(string id)
    {
        var def = GameDB.Build(id);
        if (def.NeedsTech && !St.ArrowArrayUnlocked) return false;
        if (!St.CanAfford(def.BuildCost)) return false;

        int cMin, cMax;
        switch (def.Category)
        {
            case TowerCategory.Resource: cMin = 74; cMax = 86; break;
            case TowerCategory.Barracks: cMin = 58; cMax = 74; break;
            case TowerCategory.Defense: cMin = 45; cMax = 60; break;
            case TowerCategory.Culture: cMin = 55; cMax = 74; break;
            default: cMin = 60; cMax = 75; break;
        }
        var spot = M.Grid.FindFreeSpot(def, Faction.Enemy, cMin, cMax, 1, 20, 60, rng);
        if (spot.x < 0) return false;
        return M.TryPlace(def, Faction.Enemy, spot.x, spot.y) != null;
    }

    bool TryResearch()
    {
        TechId[] order = { TechId.Quench, TechId.Farm, TechId.Armor, TechId.Command, TechId.ArrowArray };
        for (int i = 0; i < order.Length; i++)
        {
            var t = GameDB.Tech(order[i]);
            string reason;
            if (M.CanResearch(Faction.Enemy, t, out reason))
            {
                if (M.Research(Faction.Enemy, order[i])) return true;
            }
        }
        return false;
    }

    bool TryUpgradeBase()
    {
        var b = M.EnemyBase;
        if (b == null || b.Level >= P.BaseLevelCap || b.Level >= GameDB.MaxBaseLevel) return false;
        if (!St.CanAfford(b.UpgradeCost)) return false;
        St.Spend(b.UpgradeCost);
        b.ApplyUpgrade();
        return true;
    }

    bool TryUpgradeBarracks()
    {
        var list = M.BuildingsOf(Faction.Enemy, TowerCategory.Barracks);
        for (int i = 0; i < list.Count; i++)
        {
            var b = list[i];
            if (b.Level >= P.TowerLevelCap) continue;
            if (!St.CanAfford(b.UpgradeCost)) continue;
            St.Spend(b.UpgradeCost);
            b.ApplyUpgrade();
            return true;
        }
        return false;
    }

    bool TryUpgradeTowers()
    {
        if (St.Gold < 150) return false;
        var list = M.BuildingsOf(Faction.Enemy);
        Building best = null;
        float bestCost = float.MaxValue;
        for (int i = 0; i < list.Count; i++)
        {
            var b = list[i];
            if (b.Def.IsBase) continue;
            if (b.Level >= P.TowerLevelCap) continue;
            var baseB = M.EnemyBase;
            if (baseB != null && b.Level + 1 > baseB.Level) continue;
            if (!St.CanAfford(b.UpgradeCost)) continue;
            float c = b.UpgradeCost.Gold + b.UpgradeCost.Ore + b.UpgradeCost.Wood;
            if (c < bestCost) { bestCost = c; best = b; }
        }
        if (best == null) return false;
        St.Spend(best.UpgradeCost);
        best.ApplyUpgrade();
        return true;
    }
}
