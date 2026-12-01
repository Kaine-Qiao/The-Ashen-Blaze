using System.Collections.Generic;
using UnityEngine;

public class FactionState
{
    public readonly Faction Faction;
    public int Gold = GameDB.StartGold;
    public int Ore = GameDB.StartOre;
    public int Wood = GameDB.StartWood;
    public int Food = GameDB.StartFood;

    public readonly HashSet<TechId> Techs = new HashSet<TechId>();

    public FactionState(Faction f) { Faction = f; }

    public int Get(ResourceType t)
    {
        switch (t)
        {
            case ResourceType.Gold: return Gold;
            case ResourceType.Ore: return Ore;
            case ResourceType.Wood: return Wood;
            default: return Food;
        }
    }

    public void Add(ResourceType t, int amount)
    {
        switch (t)
        {
            case ResourceType.Gold: Gold += amount; break;
            case ResourceType.Ore: Ore += amount; break;
            case ResourceType.Wood: Wood += amount; break;
            default: Food += amount; break;
        }
    }

    public bool CanAfford(Cost c)
    {
        return Gold >= c.Gold && Ore >= c.Ore && Wood >= c.Wood;
    }

    public bool CanAfford(int gold, int ore, int wood)
    {
        return Gold >= gold && Ore >= ore && Wood >= wood;
    }

    public bool Spend(Cost c)
    {
        if (!CanAfford(c)) return false;
        Gold -= c.Gold; Ore -= c.Ore; Wood -= c.Wood;
        return true;
    }

    public void Refund(Cost c)
    {
        Gold += c.Gold; Ore += c.Ore; Wood += c.Wood;
    }

    public void AddAll(int gold, int ore, int wood, int food)
    {
        Gold += gold; Ore += ore; Wood += wood; Food += food;
    }

    public bool Has(TechId id) { return Techs.Contains(id); }

    // ---------- 科技加成 ----------
    public float AttackMult { get { return Has(TechId.Quench) ? 1.10f : 1f; } }
    public float DamageTakenMult { get { return Has(TechId.Armor) ? 0.90f : 1f; } }
    public float ResourceMult { get { return Has(TechId.Farm) ? 1.15f : 1f; } }
    public float AttackSpeedMult { get { return Has(TechId.Command) ? 1.10f : 1f; } }
    public bool ArrowArrayUnlocked { get { return Has(TechId.ArrowArray); } }
}
