using UnityEngine;

/* =====================================================================
 *  关卡表（战役模式）
 *  一关一份配置：地图尺寸、大本营位置、初始资源、AI 难度、
 *  敌方开局预置建筑、胜利条件。改数值直接改这里。
 * ===================================================================== */

public enum WinCondition
{
    DestroyHQ = 0,       // 拆掉敌方大本营
    Survive = 1,         // 坚守指定时间
    DestroyHQInTime = 2  // 限时拆家
}

/// <summary>敌方开局就摆好的建筑（直接落格，不花钱）</summary>
public class EnemyPreset
{
    public BuildingKind kind;
    public int x, y;
    public int level = 1;

    public EnemyPreset(BuildingKind k, int px, int py, int lv = 1)
    {
        kind = k; x = px; y = py; level = lv;
    }
}

public class LevelDef
{
    public string name = "未命名";
    public string intro = "";
    public int width = 64, height = 36;
    public int difficulty = 1;

    public int[] startRes = { 300, 300, 200, 250 };
    public int[] startResAI = { 300, 300, 200, 250 };

    public int playerHQx = 2, playerHQy = -1;   // -1 = 自动居中
    public int enemyHQx = -1, enemyHQy = -1;    // -1 = 自动（贴右边界 / 与玩家同高）

    public WinCondition win = WinCondition.DestroyHQ;
    public float targetSeconds = 0f;            // 坚守 / 限时用

    public EnemyPreset[] presets;

    /// <summary>选关卡片上的一句话目标</summary>
    public string TargetText()
    {
        switch (win)
        {
            case WinCondition.Survive: return "坚守 " + Mathf.RoundToInt(targetSeconds) + " 秒";
            case WinCondition.DestroyHQInTime: return Mathf.RoundToInt(targetSeconds) + " 秒内拆掉敌方大本营";
            default: return "摧毁敌方大本营";
        }
    }

    public string DifficultyText()
    {
        return difficulty <= 0 ? "简单" : difficulty == 1 ? "普通" : "困难";
    }
}

public static class LevelLibrary
{
    public static readonly LevelDef[] All =
    {
        new LevelDef
        {
            name = "灰烬初燃",
            intro = "对面还没站稳脚。先造农田塔和伐木塔把经济铺开，再出兵推掉大本营。",
            width = 64, height = 36, difficulty = 0,
            startRes = new[] { 450, 400, 250, 300 },
            startResAI = new[] { 250, 250, 150, 200 },
            win = WinCondition.DestroyHQ
        },
        new LevelDef
        {
            name = "河岸争夺",
            intro = "地图更宽，对面开局就有两座资源塔，经济比你快一步。抓紧第一波兵。",
            width = 72, height = 36, difficulty = 1,
            startRes = new[] { 300, 300, 200, 250 },
            startResAI = new[] { 320, 320, 200, 280 },
            enemyHQx = 66, enemyHQy = 16,
            presets = new[]
            {
                new EnemyPreset(BuildingKind.Farm, 54, 6),
                new EnemyPreset(BuildingKind.LumberMill, 54, 26)
            },
            win = WinCondition.DestroyHQ
        },
        new LevelDef
        {
            name = "峡谷窄道",
            intro = "战场只有 48 格宽，兵线全挤在中间，两座箭塔卡住了进攻路线。",
            width = 48, height = 30, difficulty = 1,
            startRes = new[] { 260, 220, 140, 180 },
            startResAI = new[] { 280, 260, 180, 220 },
            playerHQy = 13, enemyHQx = 42, enemyHQy = 13,
            presets = new[]
            {
                new EnemyPreset(BuildingKind.ArrowTower, 33, 4),
                new EnemyPreset(BuildingKind.ArrowTower, 33, 22)
            },
            win = WinCondition.DestroyHQ
        },
        new LevelDef
        {
            name = "铁　壁",
            intro = "对面开局就有二级兵营和两座箭塔，正面硬碰打不过。先拆它的资源塔。",
            width = 64, height = 36, difficulty = 2,
            startRes = new[] { 320, 320, 200, 260 },
            startResAI = new[] { 420, 420, 300, 420 },
            enemyHQx = 58, enemyHQy = 16,
            presets = new[]
            {
                new EnemyPreset(BuildingKind.Barracks, 50, 4, 2),
                new EnemyPreset(BuildingKind.ArrowTower, 46, 16),
                new EnemyPreset(BuildingKind.ArrowTower, 52, 30),
                new EnemyPreset(BuildingKind.Farm, 56, 2)
            },
            win = WinCondition.DestroyHQ
        },
        new LevelDef
        {
            name = "最后一战",
            intro = "守住 6 分钟。对面两座三级兵营、三座箭塔，会一波接一波压上来。",
            width = 80, height = 44, difficulty = 2,
            startRes = new[] { 400, 400, 300, 400 },
            startResAI = new[] { 600, 600, 400, 600 },
            playerHQy = 20, enemyHQx = 74, enemyHQy = 20,
            presets = new[]
            {
                new EnemyPreset(BuildingKind.Barracks, 62, 6, 3),
                new EnemyPreset(BuildingKind.Barracks, 62, 32, 3),
                new EnemyPreset(BuildingKind.ArrowTower, 58, 20),
                new EnemyPreset(BuildingKind.ArrowTower, 66, 10),
                new EnemyPreset(BuildingKind.ArrowTower, 66, 30),
                new EnemyPreset(BuildingKind.Farm, 70, 2),
                new EnemyPreset(BuildingKind.GoldMine, 70, 38)
            },
            win = WinCondition.Survive,
            targetSeconds = 360f
        }
    };

    public static int Count => All.Length;

    public static bool IsValid(int index) => index >= 0 && index < All.Length;

    /// <summary>局域网对战用：对称地图，双方各守一边，没有 AI、没有预置建筑</summary>
    public static LevelDef NetBattle()
    {
        return new LevelDef
        {
            name = "局域网对战",
            intro = "两位玩家对战，拆掉对方大本营。",
            width = 64, height = 36, difficulty = 1,
            startRes = new[] { 400, 400, 300, 300 },
            startResAI = new[] { 400, 400, 300, 300 },
            win = WinCondition.DestroyHQ
        };
    }

    /// <summary>自由对战用的一份临时关卡配置</summary>
    public static LevelDef FreeBattle(int difficulty)
    {
        int[] res = difficulty == 0 ? new[] { 350, 350, 250, 300 }
                  : difficulty == 1 ? new[] { 300, 300, 200, 250 }
                                    : new[] { 280, 280, 180, 220 };

        return new LevelDef
        {
            name = "自由对战",
            intro = "不限时、不记进度，随便打。",
            width = 64, height = 36, difficulty = difficulty,
            startRes = (int[])res.Clone(),
            startResAI = (int[])res.Clone(),
            win = WinCondition.DestroyHQ
        };
    }
}
