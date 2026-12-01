using UnityEngine;

// ============================================================
// The Ashen Blaze —— 数据层
// 所有数值集中在此，唯一依据：.trae/documents/游戏设计总纲.md
// ============================================================

public enum Faction { Player, Enemy }

public enum ResourceType { Gold = 0, Ore = 1, Wood = 2, Food = 3 }

public enum TowerCategory { Resource, Barracks, Defense, Culture, Base }

public enum UnitType { Infantry, Archer, Shield, Cavalry, Assassin }

public enum TechId { Quench, Armor, Farm, Command, ArrowArray }

public enum Shape { Circle, Square, Triangle, Diamond, Hexagon }

public struct Cost
{
    public int Gold, Ore, Wood;
    public Cost(int g, int o, int w) { Gold = g; Ore = o; Wood = w; }
    public Cost Scale(float k) { return new Cost(Mathf.RoundToInt(Gold * k), Mathf.RoundToInt(Ore * k), Mathf.RoundToInt(Wood * k)); }
    public bool IsZero { get { return Gold == 0 && Ore == 0 && Wood == 0; } }
    public string Text
    {
        get
        {
            var s = "";
            if (Gold > 0) s += Gold + "金 ";
            if (Ore > 0) s += Ore + "矿 ";
            if (Wood > 0) s += Wood + "木";
            return s.Trim();
        }
    }
}

public class UnitDef
{
    public UnitType Type;
    public string Name;
    public float Attack;
    public float Defense;
    public float Speed;        // 原始值，使用前 × StatsScale
    public float AttackRate;   // 次/秒
    public float MaxHp;
    public float Range;        // 原始值，使用前 × StatsScale
    public float ExpProvided;
    public int Food;           // 每个兵消耗干粮
    public bool Ranged;        // 是否发射投射物
    public Shape Sprite;
}

public class BuildingDef
{
    public string Id;
    public string Name;
    public string Short;
    public TowerCategory Category;
    public int SizeX, SizeY;
    public Cost BuildCost;
    public float Hp;
    public Shape Sprite;
    public Color Tint = Color.white;

    // 资源塔
    public int[] Yield = new int[4];   // 索引对应 ResourceType
    public float YieldInterval = 5f;

    // 兵种塔
    public UnitType Unit;
    public float SpawnInterval = 6f;
    public int SpawnCount = 1;

    // 防御 / 文化
    public float Damage;
    public float Range;            // 世界单位
    public float AttackInterval;
    public bool IsCannon;
    public float SplashRadius;
    public float SplashFrac;
    public int MaxTargets = 1;

    // 解锁条件
    public TechId RequiredTech;
    public bool NeedsTech;

    public bool IsBase;
}

public class TechDef
{
    public TechId Id;
    public string Name;
    public string Desc;
    public Cost Cost;
    public TechId[] Requires;
}

public class AiParams
{
    public float DecisionInterval = 4f;
    public int ResourceTarget = 2;
    public int BarracksTarget = 3;
    public int DefenseTarget = 2;
    public int TowerLevelCap = 2;
    public int BaseLevelCap = 4;
}

public class LevelDef
{
    public int Index;
    public string Name;
    public string Difficulty;
    public float EnemyBaseHp;
    public Vector2[][] Lanes;
    public Rect[] Obstacles;
    public AiParams Ai;
}

public static class GameDB
{
    // ---------- 全局常量 ----------
    public const float CellSize = 0.5f;
    public const int Cols = 88;
    public const int Rows = 22;
    public const float WorldMinX = -22f;
    public const float WorldMaxX = 22f;
    public const float WorldMinY = -6f;
    public const float WorldMaxY = 5f;
    public const float StatsScale = 0.5f;
    public const float UnitVisualScale = 0.5f;
    public const float SearchRange = 4f;
    public const int BaseSize = 4;

    public const int StartGold = 50;
    public const int StartOre = 20;
    public const int StartWood = 30;
    public const int StartFood = 20;

    public const float PlayerBaseHp = 600f;
    public const int MaxTowerLevel = 5;
    public const int MaxBaseLevel = 6;

    public const int UnitCapPerFaction = 200;
    public const int UnitCapGlobal = 400;

    // 颜色
    public static readonly Color ColPlayer = Hex("3FA9FF");
    public static readonly Color ColEnemy = Hex("FF5A4D");
    public static readonly Color ColGold = Hex("FFD166");
    public static readonly Color ColOre = Hex("9AA7B8");
    public static readonly Color ColWood = Hex("5CFFB1");
    public static readonly Color ColFood = Hex("FF9A3C");
    public static readonly Color Bg = Hex("0B0E14");
    public static readonly Color BgGrid = Hex("121619");
    public static readonly Color Panel = Hex("141A22");
    public static readonly Color Panel2 = Hex("1A212B");
    public static readonly Color TextMain = Hex("E6F1FF");
    public static readonly Color TextDim = Hex("8593A6");
    public static readonly Color Accent = Hex("FF6B3D");
    public static readonly Color Green = Hex("5CFFB1");
    public static readonly Color Red = Hex("FF4D6D");

    static Color Hex(string h) { ColorUtility.TryParseHtmlString("#" + h, out var c); return c; }

    // ---------- 网格坐标 ----------
    public static Vector3 CellCenter(int col, int row)
    {
        return new Vector3(WorldMinX + (col + 0.5f) * CellSize, WorldMinY + (row + 0.5f) * CellSize, 0f);
    }

    public static Vector3 RectCenter(int col, int row, int w, int h)
    {
        return new Vector3(WorldMinX + (col + w * 0.5f) * CellSize, WorldMinY + (row + h * 0.5f) * CellSize, 0f);
    }

    public static int SortOrder(Vector3 p)
    {
        return 100 + Mathf.RoundToInt((WorldMaxY - p.y) * 10f);
    }

    // ---------- 兵种 ----------
    public static readonly UnitDef[] Units =
    {
        new UnitDef{ Type=UnitType.Infantry, Name="步兵", Attack=10, Defense=2, Speed=3f, AttackRate=1.0f, MaxHp=100, Range=1.5f, ExpProvided=10, Food=1, Ranged=false, Sprite=Shape.Square },
        new UnitDef{ Type=UnitType.Archer,   Name="弓兵", Attack=12, Defense=0, Speed=2.5f, AttackRate=0.8f, MaxHp=70, Range=6f, ExpProvided=12, Food=2, Ranged=true, Sprite=Shape.Triangle },
        new UnitDef{ Type=UnitType.Shield,   Name="盾兵", Attack=6, Defense=8, Speed=2.5f, AttackRate=0.8f, MaxHp=160, Range=1.2f, ExpProvided=15, Food=3, Ranged=false, Sprite=Shape.Square },
        new UnitDef{ Type=UnitType.Cavalry,  Name="骑兵", Attack=14, Defense=2, Speed=5f, AttackRate=1.0f, MaxHp=120, Range=2f, ExpProvided=15, Food=4, Ranged=false, Sprite=Shape.Triangle },
        new UnitDef{ Type=UnitType.Assassin, Name="刺客", Attack=20, Defense=1, Speed=4f, AttackRate=1.5f, MaxHp=80, Range=1.2f, ExpProvided=20, Food=5, Ranged=false, Sprite=Shape.Diamond },
    };

    public static UnitDef Unit(UnitType t)
    {
        for (int i = 0; i < Units.Length; i++) if (Units[i].Type == t) return Units[i];
        return Units[0];
    }

    // ---------- 建筑 ----------
    public static readonly BuildingDef[] Buildings =
    {
        // 资源塔
        new BuildingDef{ Id="ore", Name="矿石塔", Short="矿", Category=TowerCategory.Resource, SizeX=2, SizeY=2,
            BuildCost=new Cost(30,10,20), Hp=150, Sprite=Shape.Circle, Tint=ColGold, YieldInterval=5f,
            Yield=new int[]{8,4,0,0} },
        new BuildingDef{ Id="wood", Name="木材塔", Short="木", Category=TowerCategory.Resource, SizeX=2, SizeY=2,
            BuildCost=new Cost(20,0,10), Hp=150, Sprite=Shape.Circle, Tint=ColWood, YieldInterval=5f,
            Yield=new int[]{0,0,5,0} },
        new BuildingDef{ Id="food", Name="干粮塔", Short="粮", Category=TowerCategory.Resource, SizeX=2, SizeY=2,
            BuildCost=new Cost(30,0,10), Hp=150, Sprite=Shape.Circle, Tint=ColFood, YieldInterval=7f,
            Yield=new int[]{0,0,0,12} },

        // 兵种塔
        new BuildingDef{ Id="inf", Name="步兵塔", Short="步", Category=TowerCategory.Barracks, SizeX=3, SizeY=3,
            BuildCost=new Cost(50,0,30), Hp=200, Sprite=Shape.Square, Tint=ColPlayer, Unit=UnitType.Infantry,
            SpawnInterval=6f, SpawnCount=3 },
        new BuildingDef{ Id="arc", Name="弓兵塔", Short="弓", Category=TowerCategory.Barracks, SizeX=3, SizeY=3,
            BuildCost=new Cost(70,0,40), Hp=200, Sprite=Shape.Triangle, Tint=Hex("7CD6FF"), Unit=UnitType.Archer,
            SpawnInterval=7f, SpawnCount=2 },
        new BuildingDef{ Id="shd", Name="盾兵塔", Short="盾", Category=TowerCategory.Barracks, SizeX=3, SizeY=3,
            BuildCost=new Cost(80,0,40), Hp=200, Sprite=Shape.Square, Tint=Hex("B8C6D8"), Unit=UnitType.Shield,
            SpawnInterval=8f, SpawnCount=2 },
        new BuildingDef{ Id="cav", Name="骑兵塔", Short="骑", Category=TowerCategory.Barracks, SizeX=3, SizeY=3,
            BuildCost=new Cost(90,0,50), Hp=200, Sprite=Shape.Triangle, Tint=Hex("FFC46B"), Unit=UnitType.Cavalry,
            SpawnInterval=8f, SpawnCount=1 },
        new BuildingDef{ Id="asm", Name="刺客塔", Short="刺", Category=TowerCategory.Barracks, SizeX=3, SizeY=3,
            BuildCost=new Cost(100,0,50), Hp=200, Sprite=Shape.Diamond, Tint=Hex("D98BFF"), Unit=UnitType.Assassin,
            SpawnInterval=9f, SpawnCount=1 },

        // 防御塔
        new BuildingDef{ Id="arrow", Name="箭塔", Short="箭", Category=TowerCategory.Defense, SizeX=3, SizeY=3,
            BuildCost=new Cost(40,0,30), Hp=200, Sprite=Shape.Diamond, Tint=Hex("9BE38C"),
            Damage=30f, Range=5f, AttackInterval=1.5f, MaxTargets=1 },
        new BuildingDef{ Id="cannon", Name="炮塔", Short="炮", Category=TowerCategory.Defense, SizeX=3, SizeY=3,
            BuildCost=new Cost(80,20,40), Hp=200, Sprite=Shape.Circle, Tint=Hex("FF8A5C"),
            Damage=60f, Range=4f, AttackInterval=3f, IsCannon=true, SplashRadius=1f, SplashFrac=0.5f, MaxTargets=1 },

        // 文化塔
        new BuildingDef{ Id="array", Name="箭阵塔", Short="阵", Category=TowerCategory.Culture, SizeX=2, SizeY=2,
            BuildCost=new Cost(60,0,40), Hp=200, Sprite=Shape.Hexagon, Tint=Hex("FF6BD6"),
            Damage=8f, Range=2.5f, AttackInterval=2f, MaxTargets=6, NeedsTech=true, RequiredTech=TechId.ArrowArray },
    };

    public static BuildingDef Build(string id)
    {
        for (int i = 0; i < Buildings.Length; i++) if (Buildings[i].Id == id) return Buildings[i];
        return Buildings[0];
    }

    public static BuildingDef BaseDef(bool enemy)
    {
        return new BuildingDef
        {
            Id = enemy ? "enemybase" : "playerbase",
            Name = enemy ? "敌方基地" : "我方基地",
            Short = "基",
            Category = TowerCategory.Base,
            SizeX = BaseSize, SizeY = BaseSize,
            Hp = enemy ? 800f : PlayerBaseHp,
            Sprite = Shape.Hexagon,
            Tint = enemy ? ColEnemy : ColPlayer,
            IsBase = true
        };
    }

    // ---------- 科技 ----------
    public static readonly TechDef[] Techs =
    {
        new TechDef{ Id=TechId.Quench, Name="淬火", Desc="所有攻击 +10%", Cost=new Cost(100,50,30), Requires=new TechId[0] },
        new TechDef{ Id=TechId.Armor, Name="甲胄", Desc="受到的伤害 -10%", Cost=new Cost(120,60,35), Requires=new TechId[0] },
        new TechDef{ Id=TechId.Farm, Name="屯田", Desc="资源塔产出 +15%", Cost=new Cost(150,80,45), Requires=new TechId[0] },
        new TechDef{ Id=TechId.Command, Name="军令", Desc="攻击 / 出兵速度 +10%", Cost=new Cost(180,100,55), Requires=new[]{TechId.Quench} },
        new TechDef{ Id=TechId.ArrowArray, Name="箭阵术", Desc="解锁箭阵塔", Cost=new Cost(250,150,90), Requires=new[]{TechId.Quench, TechId.Armor} },
    };

    public static TechDef Tech(TechId id)
    {
        for (int i = 0; i < Techs.Length; i++) if (Techs[i].Id == id) return Techs[i];
        return Techs[0];
    }

    // ---------- 关卡 ----------
    public static readonly LevelDef[] Levels =
    {
        new LevelDef
        {
            Index = 1, Name = "余烬原野", Difficulty = "简单", EnemyBaseHp = 800f,
            Lanes = new[] { new[] {
                new Vector2(-19f,-0.5f), new Vector2(-10f,-0.5f), new Vector2(0f,-0.5f),
                new Vector2(10f,-0.5f), new Vector2(19f,-0.5f) } },
            Obstacles = new Rect[0],
            Ai = new AiParams{ DecisionInterval=4f, ResourceTarget=2, BarracksTarget=3, DefenseTarget=2, TowerLevelCap=2, BaseLevelCap=4 }
        },
        new LevelDef
        {
            Index = 2, Name = "裂谷双径", Difficulty = "普通", EnemyBaseHp = 1000f,
            Lanes = new[] {
                new[] { new Vector2(-19f,2.8f), new Vector2(-8f,3.2f), new Vector2(0f,3.2f), new Vector2(8f,3.2f), new Vector2(19f,2.8f) },
                new[] { new Vector2(-19f,-3.5f), new Vector2(-8f,-3.8f), new Vector2(0f,-3.8f), new Vector2(8f,-3.8f), new Vector2(19f,-3.5f) }
            },
            Obstacles = new[] {
                new Rect(-4f,-1.2f,8f,2.4f),
                new Rect(-12f,0.5f,6f,1.1f),
                new Rect(6f,-1.6f,6f,1.1f)
            },
            Ai = new AiParams{ DecisionInterval=2f, ResourceTarget=3, BarracksTarget=5, DefenseTarget=3, TowerLevelCap=4, BaseLevelCap=5 }
        },
        new LevelDef
        {
            Index = 3, Name = "灰烬壁垒", Difficulty = "困难", EnemyBaseHp = 1200f,
            Lanes = new[] {
                new[] { new Vector2(-19f,3.0f), new Vector2(-12f,3.2f), new Vector2(-6f,3.6f), new Vector2(0f,3.4f), new Vector2(6f,3.6f), new Vector2(12f,3.2f), new Vector2(19f,3.0f) },
                new[] { new Vector2(-19f,-0.6f), new Vector2(-12f,-0.4f), new Vector2(-6f,-0.6f), new Vector2(0f,-0.8f), new Vector2(6f,-0.6f), new Vector2(12f,-0.4f), new Vector2(19f,-0.6f) },
                new[] { new Vector2(-19f,-4.4f), new Vector2(-12f,-4.2f), new Vector2(-6f,-4.4f), new Vector2(0f,-4.4f), new Vector2(6f,-4.2f), new Vector2(12f,-4.4f), new Vector2(19f,-4.4f) }
            },
            Obstacles = new[] {
                new Rect(-8f,0.4f,4f,1.4f),
                new Rect(2f,-2.6f,5f,1.4f),
                new Rect(-14f,1.8f,4f,1.0f),
                new Rect(8f,-3.4f,5f,0.8f),
                new Rect(10f,0.6f,4f,1.4f),
                new Rect(-2f,-3.6f,6f,1.2f)
            },
            Ai = new AiParams{ DecisionInterval=1f, ResourceTarget=5, BarracksTarget=7, DefenseTarget=4, TowerLevelCap=5, BaseLevelCap=6 }
        },
    };

    public static LevelDef Level(int index)
    {
        return Levels[Mathf.Clamp(index - 1, 0, Levels.Length - 1)];
    }

    // ---------- 形状 ----------
    public static Sprite ShapeSprite(Shape s)
    {
        switch (s)
        {
            case Shape.Square: return ShapeFactory.Square;
            case Shape.Triangle: return ShapeFactory.Triangle;
            case Shape.Diamond: return ShapeFactory.Diamond;
            case Shape.Hexagon: return ShapeFactory.Hexagon;
            default: return ShapeFactory.Circle;
        }
    }

    public static Color FactionColor(Faction f) { return f == Faction.Player ? ColPlayer : ColEnemy; }
    public static Color FactionDark(Faction f) { return f == Faction.Player ? Hex("153A5A") : Hex("5A2320"); }
}
