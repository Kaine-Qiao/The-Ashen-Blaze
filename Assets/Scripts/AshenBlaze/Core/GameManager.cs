using System.Collections.Generic;
using UnityEngine;

public enum GameState { Menu, Playing, Paused, Victory, Defeat }

/// <summary>
/// 比赛总控：按关卡数据搭战场、暂停、胜负判定、进度解锁。
/// 关卡内不做读档；只有通关进度自动保存（Progress）。
/// </summary>
public class GameManager : MonoBehaviour
{
    public static GameManager I { get; private set; }

    public GameState State { get; private set; } = GameState.Menu;

    /// <summary>true = 战役关卡；false = 自由对战</summary>
    public bool IsLevelMode { get; private set; }
    public int LevelIndex { get; private set; } = -1;
    public LevelDef Level { get; private set; }
    public int FreeDifficulty = 1;

    /// <summary>true = 局域网对战</summary>
    public bool IsNetMode { get; private set; }
    /// <summary>联机时主机同步过来的对局时间（客户端显示用）</summary>
    public float NetClock;

    public float PlayTime { get; private set; }

    /// <summary>限时 / 坚守模式的剩余秒数；0 表示没有倒计时</summary>
    public float RemainTime { get; private set; }

    void Awake()
    {
        I = this;
        Progress.Load();
    }

    void Start()
    {
        if (State == GameState.Menu) Time.timeScale = 0f;   // 菜单阶段冻结
    }

    void Update()
    {
        if (State == GameState.Playing)
        {
            PlayTime += Time.deltaTime;
            if (RemainTime > 0f) RemainTime = Mathf.Max(0f, RemainTime - Time.deltaTime);
        }

        if (!IsNetMode && Input.GetKeyDown(KeyCode.Space) &&
            (State == GameState.Playing || State == GameState.Paused))
        {
            TogglePause();
        }

        if (State == GameState.Playing && !NetSession.IsClient) CheckVictory();
    }

    // ------------------------------------------------------------------ 开局

    public void StartLevel(int index)
    {
        if (!LevelLibrary.IsValid(index)) return;

        IsNetMode = false;
        IsLevelMode = true;
        LevelIndex = index;
        Level = LevelLibrary.All[index];
        if (EnemyAI.I != null) { EnemyAI.I.difficulty = Level.difficulty; EnemyAI.I.enabledAI = true; }

        BuildWorld(Level);
    }

    public void StartFreeBattle(int difficulty)
    {
        IsNetMode = false;
        IsLevelMode = false;
        LevelIndex = -1;
        FreeDifficulty = Mathf.Clamp(difficulty, 0, 2);
        Level = LevelLibrary.FreeBattle(FreeDifficulty);
        if (EnemyAI.I != null) { EnemyAI.I.difficulty = FreeDifficulty; EnemyAI.I.enabledAI = true; }

        BuildWorld(Level);
    }

    /// <summary>局域网对战开局：主机摆好两边大本营，客户端只搭地图等快照</summary>
    public void StartNetBattle(bool asHost)
    {
        IsNetMode = true;
        IsLevelMode = false;
        LevelIndex = -1;
        Level = LevelLibrary.NetBattle();

        if (EnemyAI.I != null) EnemyAI.I.enabledAI = false;

        BuildWorld(Level, asHost);
    }

    /// <summary>主机判定胜负后同步给客户端</summary>
    public void SetNetResult(bool win)
    {
        if (State != GameState.Playing) return;
        State = win ? GameState.Victory : GameState.Defeat;
        Time.timeScale = 0f;
        if (win) GameAudio.Victory(); else GameAudio.Defeat();
    }

    public void NetWin(int winnerTeam)
    {
        bool win = winnerTeam == NetSession.MyTeam;
        SetNetResult(win);
        if (NetSession.I != null) NetSession.I.SendResult(winnerTeam);
    }

    public void RestartCurrent()
    {
        if (IsLevelMode) StartLevel(LevelIndex);
        else StartFreeBattle(FreeDifficulty);
    }

    void BuildWorld(LevelDef lv, bool placeEntities = true)
    {
        Time.timeScale = 1f;
        PlayTime = 0f;
        RemainTime = lv.win == WinCondition.DestroyHQ ? 0f : lv.targetSeconds;

        ClearWorld();
        ApplyMap(lv);

        Economy.I.Clear();
        Economy.I.Restore(Defs.PlayerTeam, lv.startRes);
        Economy.I.Restore(Defs.EnemyTeam, lv.startResAI);

        var g = GridMap.I;
        int h = g.Height, w = g.Width;

        if (placeEntities)
        {
            int py = lv.playerHQy >= 0 ? lv.playerHQy : Mathf.Clamp(h / 2 - 2, 0, h - 4);
            int px = lv.playerHQx >= 0 ? lv.playerHQx : 2;
            int ey = lv.enemyHQy >= 0 ? lv.enemyHQy : py;
            int ex = lv.enemyHQx >= 0 ? lv.enemyHQx : w - 6;

            BuildingFactory.Place(BuildingKind.Headquarters, Defs.PlayerTeam, new Vector2Int(px, py));
            BuildingFactory.Place(BuildingKind.Headquarters, Defs.EnemyTeam, new Vector2Int(ex, ey));

            if (lv.presets != null)
            {
                for (int i = 0; i < lv.presets.Length; i++)
                {
                    var p = lv.presets[i];
                    BuildingFactory.Place(p.kind, Defs.EnemyTeam, new Vector2Int(p.x, p.y), p.level);
                }
            }
        }
        else
        {
            Economy.I.Clear();   // 客户端资源完全由快照决定
        }

        State = GameState.Playing;

        if (EnemyAI.I != null) EnemyAI.I.ResetForGame();

        if (RTSCamera.I != null)
        {
            RTSCamera.I.fitPaddingRightPixels = 0f;   // 右侧建造栏已收进按钮，全图不再为它让位
            RTSCamera.I.ConfigureFromMap();
            RTSCamera.I.FitMap();
        }
        if (SelectionManager.I != null) SelectionManager.I.ClearSelection();
    }

    /// <summary>按关卡尺寸重建网格、网格线、背景板（地图尺寸可以逐关不同）</summary>
    void ApplyMap(LevelDef lv)
    {
        var g = GridMap.I;
        float cell = g.CellSize;
        float planeZ = g.origin.z;
        float wm = lv.width * cell;
        float hm = lv.height * cell;

        g.Configure(lv.width, lv.height, cell, new Vector3(-wm * 0.5f, 0f, planeZ));

        // 沙漠背景：网格线改成深棕色，浅沙底上才看得清
        var lines = Object.FindObjectsOfType<GridRenderer>(true);
        for (int i = 0; i < lines.Length; i++)
        {
            lines[i].lineColor = new Color(0.34f, 0.23f, 0.11f, 0.22f);
            lines[i].axisColor = new Color(0.46f, 0.20f, 0.08f, 0.50f);
        }
        GridRenderer.RebuildAll();

        var bg = GameObject.Find("BackGround");
        if (bg != null)
        {
            bg.transform.position = new Vector3(0f, hm * 0.5f, planeZ + 0.06f);
            bg.transform.rotation = Quaternion.identity;
            bg.transform.localScale = new Vector3(wm + 26f, hm + 26f, 0.01f);

            var r = bg.GetComponent<Renderer>();
            if (r != null) r.sharedMaterial = DesertMaterial();
        }
    }

    static Material desertMat;

    /// <summary>沙漠黄背景材质（无光照纯色，只建一次）</summary>
    static Material DesertMaterial()
    {
        if (desertMat != null) return desertMat;

        var sh = Shader.Find("Unlit/Color");
        if (sh == null) sh = Shader.Find("Standard");
        desertMat = new Material(sh) { name = "DesertBackdrop" };
        desertMat.color = new Color(0.85f, 0.71f, 0.43f);
        return desertMat;
    }

    // ------------------------------------------------------------------ 流程

    public void TogglePause()
    {
        if (IsNetMode) return;   // 联机不能暂停

        if (State == GameState.Playing)
        {
            State = GameState.Paused;
            Time.timeScale = 0f;
        }
        else if (State == GameState.Paused)
        {
            State = GameState.Playing;
            Time.timeScale = 1f;
        }
    }

    public void BackToMenu()
    {
        Time.timeScale = 0f;
        State = GameState.Menu;
        ClearWorld();
        if (NetSession.Active && NetSession.I != null) NetSession.I.Leave();
        IsNetMode = false;
    }

    void CheckVictory()
    {
        bool playerDead = Registry.I.FindHQ(NetSession.MyTeam) == null;
        bool enemyDead = Registry.I.FindHQ(NetSession.OpTeam) == null;

        if (IsNetMode)
        {
            if (playerDead) { NetWin(NetSession.OpTeam); return; }
            if (enemyDead) { NetWin(NetSession.MyTeam); return; }
            return;
        }

        if (playerDead) { Lose(); return; }

        var lv = Level;
        if (lv != null && lv.win == WinCondition.Survive)
        {
            if (RemainTime <= 0f) Win();
            return;
        }

        if (enemyDead) { Win(); return; }

        if (lv != null && lv.win == WinCondition.DestroyHQInTime && RemainTime <= 0f) Lose();
    }

    void Win()
    {
        State = GameState.Victory;
        Time.timeScale = 0f;
        GameAudio.Victory();
        if (IsLevelMode) Progress.MarkCleared(LevelIndex);   // 自动存进度
    }

    void Lose()
    {
        State = GameState.Defeat;
        Time.timeScale = 0f;
        GameAudio.Defeat();
    }

    public void ClearWorld()
    {
        var list = new List<PlacedBuilding>(Registry.I.All);
        for (int i = 0; i < list.Count; i++) Registry.I.Remove(list[i]);

        var units = new List<Unit>(Unit.All);
        for (int i = 0; i < units.Count; i++)
        {
            if (units[i] == null) continue;
            units[i].hp = 0;                 // 本帧内立刻失效
            Destroy(units[i].gameObject);
        }
        Unit.All.Clear();
        Unit.ResetIdSeq();

        if (NetSession.I != null) NetSession.I.ClearMirrors();
        if (SelectionManager.I != null) SelectionManager.I.ClearSelection();
    }
}
