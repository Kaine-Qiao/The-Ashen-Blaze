using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

public class BattleManager : MonoBehaviour
{
    public static BattleManager I;

    public FactionState Player;
    public FactionState Enemy;
    public GridSystem Grid;
    public LevelDef LevelDef;
    public Building PlayerBase;
    public Building EnemyBase;

    public readonly List<Building> Buildings = new List<Building>();
    public readonly List<Unit> PlayerUnits = new List<Unit>();
    public readonly List<Unit> EnemyUnits = new List<Unit>();

    public bool Running;
    public bool Over;
    public bool Won;
    public bool Paused;
    public int Speed = 1;

    public BattleHUD Hud;
    public EnemyAI Ai;

    public float Elapsed;
    public int KillCount;
    public int BuiltCount;
    public int SoldCount;
    public int MaxLevelBuilt = 1;
    public int TechCount;

    float baseAttackTimer;
    public bool BaseUnderAttack { get { return baseAttackTimer > 0f; } }

    // 建造模式
    BuildingDef placeDef;
    GameObject ghost;
    SpriteRenderer ghostFill;
    SpriteRenderer ghostOutline;
    bool placeArmed;

    public BuildingDef PlaceDef { get { return placeDef; } }
    public Entity Selected { get; private set; }

    public Vector2[][] Lanes { get { return LevelDef != null ? LevelDef.Lanes : null; } }

    void Awake()
    {
        I = this;
        Time.timeScale = 1f;
        Player = new FactionState(Faction.Player);
        Enemy = new FactionState(Faction.Enemy);
        Grid = new GridSystem(GameDB.Cols, GameDB.Rows);
    }

    public FactionState State(Faction f) { return f == Faction.Player ? Player : Enemy; }

    public Building BaseOf(Faction f) { return f == Faction.Player ? PlayerBase : EnemyBase; }

    // ============================================================
    public void Setup(int levelIndex)
    {
        LevelDef = GameDB.Level(levelIndex);
        BuildArena();

        var pbDef = GameDB.BaseDef(false);
        PlayerBase = Building.Spawn(pbDef, Faction.Player, 1, 9, 1);
        Grid.SetBlocked(1, 9, GameDB.BaseSize, GameDB.BaseSize, true);
        Buildings.Add(PlayerBase);

        var ebDef = GameDB.BaseDef(true);
        ebDef.Hp = LevelDef.EnemyBaseHp;
        EnemyBase = Building.Spawn(ebDef, Faction.Enemy, 83, 9, 1);
        Grid.SetBlocked(83, 9, GameDB.BaseSize, GameDB.BaseSize, true);
        Buildings.Add(EnemyBase);

        Running = true;
        Over = false;
        Won = false;
        Paused = false;
        Speed = 1;
        Time.timeScale = 1f;
    }

    void BuildArena()
    {
        var root = new GameObject("Arena").transform;

        var bg = new GameObject("bg").AddComponent<SpriteRenderer>();
        bg.transform.SetParent(root, false);
        bg.sprite = ShapeFactory.MakeGrid(GameDB.Cols, GameDB.Rows, 8);
        bg.transform.localScale = Vector3.one * 0.5f;
        bg.transform.position = new Vector3(0f, -0.5f, 0f);
        bg.color = new Color(1f, 1f, 1f, 0.9f);
        bg.sortingOrder = -200;

        // 中线
        var mid = new GameObject("midline").AddComponent<SpriteRenderer>();
        mid.transform.SetParent(root, false);
        mid.sprite = ShapeFactory.Pixel;
        mid.color = new Color(GameDB.Accent.r, GameDB.Accent.g, GameDB.Accent.b, 0.28f);
        mid.transform.position = new Vector3(0f, -0.5f, 0f);
        mid.transform.localScale = new Vector3(0.04f, GameDB.WorldMaxY - GameDB.WorldMinY, 1f);
        mid.sortingOrder = -190;

        // 边框
        var border = new GameObject("border").AddComponent<SpriteRenderer>();
        border.transform.SetParent(root, false);
        border.sprite = ShapeFactory.Frame;
        border.color = new Color(GameDB.TextDim.r, GameDB.TextDim.g, GameDB.TextDim.b, 0.35f);
        border.transform.position = new Vector3(0f, -0.5f, 0f);
        border.transform.localScale = new Vector3(GameDB.WorldMaxX - GameDB.WorldMinX, GameDB.WorldMaxY - GameDB.WorldMinY, 1f);
        border.sortingOrder = -185;

        // 路线
        for (int i = 0; i < LevelDef.Lanes.Length; i++)
        {
            var lane = LevelDef.Lanes[i];
            var lineGo = new GameObject("lane" + i);
            lineGo.transform.SetParent(root, false);
            var lr = lineGo.AddComponent<LineRenderer>();
            lr.material = new Material(Shader.Find("Sprites/Default"));
            lr.startColor = new Color(1f, 1f, 1f, 0.07f);
            lr.endColor = new Color(1f, 1f, 1f, 0.07f);
            lr.startWidth = 0.55f;
            lr.endWidth = 0.55f;
            lr.useWorldSpace = true;
            lr.sortingOrder = -180;
            lr.positionCount = lane.Length;
            for (int w = 0; w < lane.Length; w++)
                lr.SetPosition(w, new Vector3(lane[w].x, lane[w].y, 0f));
        }

        // 障碍物
        foreach (var rect in LevelDef.Obstacles)
        {
            int c0 = Mathf.FloorToInt((rect.xMin - GameDB.WorldMinX) / GameDB.CellSize);
            int r0 = Mathf.FloorToInt((rect.yMin - GameDB.WorldMinY) / GameDB.CellSize);
            int c1 = Mathf.CeilToInt((rect.xMax - GameDB.WorldMinX) / GameDB.CellSize);
            int r1 = Mathf.CeilToInt((rect.yMax - GameDB.WorldMinY) / GameDB.CellSize);
            Grid.SetBlocked(c0, r0, Mathf.Max(1, c1 - c0), Mathf.Max(1, r1 - r0), true);

            var go = new GameObject("obstacle");
            go.transform.SetParent(root, false);
            go.transform.position = new Vector3(rect.center.x, rect.center.y, 0f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = ShapeFactory.Square;
            sr.color = new Color(0.16f, 0.18f, 0.22f, 0.96f);
            sr.sortingOrder = GameDB.SortOrder(go.transform.position) - 5;
            go.transform.localScale = new Vector3(rect.width - 0.04f, rect.height - 0.04f, 1f);
            var col = go.AddComponent<BoxCollider2D>();
            col.size = new Vector3(rect.width, rect.height, 1f);
        }
    }

    // ============================================================
    void Update()
    {
        if (Over) return;

        if (Running && !Paused)
        {
            Elapsed += Time.deltaTime;
        }
        if (baseAttackTimer > 0f) baseAttackTimer -= Time.unscaledDeltaTime;

        if (Paused) return;

        if (placeDef != null) UpdatePlacement();
        else HandleSelectionClick();
    }

    // ---------- 建造模式 ----------
    public void BeginPlace(BuildingDef def)
    {
        var st = Player;
        if (def.NeedsTech && !st.ArrowArrayUnlocked)
        {
            Hud.Toast("需要研究「箭阵术」");
            AudioManager.Play("error", 0.5f);
            return;
        }
        if (!st.CanAfford(def.BuildCost))
        {
            Hud.Toast("资源不足");
            AudioManager.Play("error", 0.5f);
            return;
        }
        CancelPlace();
        placeDef = def;
        placeArmed = false;
        BuildGhost(def);
        Hud.RefreshBuildSelection(def);
    }

    void BuildGhost(BuildingDef def)
    {
        ghost = new GameObject("ghost");
        ghostFill = ghost.AddComponent<SpriteRenderer>();
        ghostFill.sprite = GameDB.ShapeSprite(def.Sprite);
        ghostFill.sortingOrder = 5000;
        var o = new GameObject("outline");
        o.transform.SetParent(ghost.transform, false);
        ghostOutline = o.AddComponent<SpriteRenderer>();
        ghostOutline.sprite = ShapeFactory.Frame;
        ghostOutline.sortingOrder = 5001;
        ghostOutline.transform.localScale = Vector3.one * 1.04f;
        ghost.transform.localScale = new Vector3(def.SizeX * GameDB.CellSize, def.SizeY * GameDB.CellSize, 1f);
    }

    public void CancelPlace()
    {
        placeDef = null;
        if (ghost != null) Destroy(ghost);
        ghost = null;
        if (Hud != null) Hud.RefreshBuildSelection(null);
    }

    void UpdatePlacement()
    {
        if (!placeArmed)
        {
            if (!Input.GetMouseButton(0)) placeArmed = true;
            else { UpdateGhostVisual(); return; }
        }

        UpdateGhostVisual();

        if (Input.GetMouseButtonDown(1) || Input.GetKeyDown(KeyCode.Escape))
        {
            CancelPlace();
            return;
        }

        if (Input.GetMouseButtonDown(0) && !PointerOverUI())
        {
            Vector3 w = MouseWorld();
            int c = Mathf.FloorToInt((w.x - GameDB.WorldMinX) / GameDB.CellSize - placeDef.SizeX * 0.5f);
            int r = Mathf.FloorToInt((w.y - GameDB.WorldMinY) / GameDB.CellSize - placeDef.SizeY * 0.5f);
            if (CanPlacePlayer(placeDef, c, r))
            {
                var built = TryPlace(placeDef, Faction.Player, c, r);
                if (built != null)
                {
                    CancelPlace();
                }
            }
            else
            {
                Hud.Toast("无法在此建造");
                AudioManager.Play("error", 0.4f);
            }
        }
    }

    void UpdateGhostVisual()
    {
        if (ghost == null || placeDef == null) return;
        Vector3 w = MouseWorld();
        int c = Mathf.FloorToInt((w.x - GameDB.WorldMinX) / GameDB.CellSize - placeDef.SizeX * 0.5f);
        int r = Mathf.FloorToInt((w.y - GameDB.WorldMinY) / GameDB.CellSize - placeDef.SizeY * 0.5f);
        ghost.transform.position = Grid.RectCenter(c, r, placeDef.SizeX, placeDef.SizeY);
        bool ok = CanPlacePlayer(placeDef, c, r);
        Color col = ok ? GameDB.Green : GameDB.Red;
        ghostFill.color = new Color(col.r, col.g, col.b, 0.4f);
        ghostOutline.color = new Color(col.r, col.g, col.b, 0.9f);
    }

    bool CanPlacePlayer(BuildingDef def, int c, int r)
    {
        return Grid.CanPlace(def, c, r, Faction.Player) && Player.CanAfford(def.BuildCost);
    }

    public Building TryPlace(BuildingDef def, Faction f, int c, int r)
    {
        if (!Grid.CanPlace(def, c, r, f)) return null;
        var st = State(f);
        if (!st.Spend(def.BuildCost)) return null;

        var b = Building.Spawn(def, f, c, r, 1);
        Grid.SetBlocked(c, r, def.SizeX, def.SizeY, true);
        Buildings.Add(b);

        if (f == Faction.Player)
        {
            BuiltCount++;
            MaxLevelBuilt = Mathf.Max(MaxLevelBuilt, 1);
            AudioManager.Play("build", 0.6f);
        }
        return b;
    }

    // ---------- 选择 ----------
    void HandleSelectionClick()
    {
        if (!Input.GetMouseButtonDown(0)) return;
        if (PointerOverUI()) return;

        Vector3 w = MouseWorld();
        Building hitB = null;
        for (int i = 0; i < Buildings.Count; i++)
        {
            var b = Buildings[i];
            if (!b.IsAlive) continue;
            if (Mathf.Abs(w.x - b.transform.position.x) <= b.WorldW * 0.5f &&
                Mathf.Abs(w.y - b.transform.position.y) <= b.WorldH * 0.5f)
            {
                hitB = b;
                break;
            }
        }
        if (hitB != null) { Select(hitB); return; }

        Unit hitU = null;
        float best = 0.45f;
        var list = PlayerUnits;
        for (int i = 0; i < list.Count; i++)
        {
            float d = Vector2.Distance(w, list[i].transform.position);
            if (d < best) { best = d; hitU = list[i]; }
        }
        if (hitU == null)
        {
            list = EnemyUnits;
            for (int i = 0; i < list.Count; i++)
            {
                float d = Vector2.Distance(w, list[i].transform.position);
                if (d < best) { best = d; hitU = list[i]; }
            }
        }
        if (hitU != null) Select(hitU);
        else Select(null);
    }

    public void Select(Entity e)
    {
        if (Selected != null)
        {
            if (Selected is Building ob) ob.SetSelected(false);
            else if (Selected is Unit ou) ou.SetSelected(false);
        }
        Selected = e;
        if (e != null)
        {
            if (e is Building nb) nb.SetSelected(true);
            else if (e is Unit nu) nu.SetSelected(true);
        }
        if (Hud != null) Hud.OnSelectionChanged();
    }

    // ---------- 升级 / 拆除 / 科技 ----------
    public void UpgradeSelected()
    {
        if (!(Selected is Building b) || b.Faction != Faction.Player) return;
        string reason;
        if (!b.CanUpgrade(out reason))
        {
            Hud.Toast(reason);
            AudioManager.Play("error", 0.5f);
            return;
        }
        Player.Spend(b.UpgradeCost);
        b.ApplyUpgrade();
        MaxLevelBuilt = Mathf.Max(MaxLevelBuilt, b.Level);
        Hud.OnSelectionChanged();
    }

    public void SellSelected()
    {
        if (!(Selected is Building b) || b.Faction != Faction.Player) return;
        if (b.Def.IsBase) { Hud.Toast("大本营不可拆除"); return; }
        Player.Refund(b.SellRefund);
        SoldCount++;
        b.Demolish();
        Select(null);
        AudioManager.Play("demolish", 0.5f);
    }

    public bool IsResearched(Faction f, TechId id) { return State(f).Has(id); }

    public bool CanResearch(Faction f, TechDef tech, out string reason)
    {
        reason = null;
        var st = State(f);
        if (st.Has(tech.Id)) { reason = "已研究"; return false; }
        for (int i = 0; i < tech.Requires.Length; i++)
        {
            if (!st.Has(tech.Requires[i])) { reason = "需要前置：" + GameDB.Tech(tech.Requires[i]).Name; return false; }
        }
        if (!st.CanAfford(tech.Cost)) { reason = "资源不足"; return false; }
        return true;
    }

    public bool Research(Faction f, TechId id)
    {
        var tech = GameDB.Tech(id);
        string reason;
        if (!CanResearch(f, tech, out reason)) return false;
        State(f).Spend(tech.Cost);
        State(f).Techs.Add(id);
        if (f == Faction.Player)
        {
            TechCount++;
            AudioManager.Play("tech", 0.6f);
        }
        if (Hud != null && f == Faction.Player) Hud.OnSelectionChanged();
        return true;
    }

    // ---------- 单位 ----------
    public bool CanSpawnUnit(Faction f)
    {
        int own = f == Faction.Player ? PlayerUnits.Count : EnemyUnits.Count;
        int total = PlayerUnits.Count + EnemyUnits.Count;
        return own < GameDB.UnitCapPerFaction && total < GameDB.UnitCapGlobal;
    }

    public Unit SpawnUnit(UnitType type, Faction f, Vector3 pos, int startLevel, Building owner)
    {
        if (!CanSpawnUnit(f)) return null;
        var u = Unit.Spawn(GameDB.Unit(type), f, pos, startLevel, owner);
        (f == Faction.Player ? PlayerUnits : EnemyUnits).Add(u);
        return u;
    }

    public void UnregisterUnit(Unit u)
    {
        PlayerUnits.Remove(u);
        EnemyUnits.Remove(u);
    }

    public void UnregisterBuilding(Building b)
    {
        Buildings.Remove(b);
        if (b == PlayerBase) PlayerBase = null;
        if (b == EnemyBase) EnemyBase = null;
    }

    public void UnitsInRadius(Vector3 pos, float radius, Faction from, List<Unit> result)
    {
        var list = from == Faction.Player ? EnemyUnits : PlayerUnits;
        float r2 = radius * radius;
        for (int i = 0; i < list.Count; i++)
        {
            var u = list[i];
            if (!u.IsAlive) continue;
            if (((Vector2)(u.transform.position - pos)).sqrMagnitude <= r2) result.Add(u);
        }
    }

    public Entity NearestEnemyUnit(Vector3 pos, float range, Faction from)
    {
        var list = from == Faction.Player ? EnemyUnits : PlayerUnits;
        Entity best = null;
        float bd = range * range;
        for (int i = 0; i < list.Count; i++)
        {
            var u = list[i];
            if (!u.IsAlive) continue;
            float d = ((Vector2)(u.transform.position - pos)).sqrMagnitude;
            if (d <= bd) { bd = d; best = u; }
        }
        return best;
    }

    public List<Unit> NearestEnemyUnits(Vector3 pos, float range, Faction from, int max)
    {
        var list = from == Faction.Player ? EnemyUnits : PlayerUnits;
        var found = new List<Unit>();
        float r2 = range * range;
        for (int i = 0; i < list.Count; i++)
        {
            var u = list[i];
            if (!u.IsAlive) continue;
            if (((Vector2)(u.transform.position - pos)).sqrMagnitude <= r2) found.Add(u);
        }
        found.Sort((a, b) =>
            ((Vector2)(a.transform.position - pos)).sqrMagnitude
            .CompareTo(((Vector2)(b.transform.position - pos)).sqrMagnitude));
        if (found.Count > max) found.RemoveRange(max, found.Count - max);
        return found;
    }

    public Entity NearestEnemyBuilding(Vector3 pos, float range, Faction from)
    {
        Entity best = null;
        float bd = range * range;
        for (int i = 0; i < Buildings.Count; i++)
        {
            var b = Buildings[i];
            if (!b.IsAlive || b.Faction == from) continue;
            float d = ((Vector2)(b.transform.position - pos)).sqrMagnitude;
            if (d <= bd) { bd = d; best = b; }
        }
        return best;
    }

    public void OnUnitKilled(Unit victim, Unit killer)
    {
        if (killer == null) return;
        if (killer.Faction == Faction.Player) KillCount++;
        float exp = victim.Def.ExpProvided;
        killer.GainExp(exp);
        if (killer.Owner != null && killer.Owner.IsAlive)
            killer.Owner.AddExp(exp * 0.5f);
    }

    // ---------- 胜负 ----------
    public void NotifyBaseAttacked(Faction f)
    {
        if (f == Faction.Player) baseAttackTimer = 1.4f;
    }

    public void OnBaseDestroyed(Building b)
    {
        if (b == EnemyBase) EndGame(true);
        else if (b == PlayerBase) EndGame(false);
    }

    void EndGame(bool win)
    {
        if (Over) return;
        Over = true;
        Won = win;
        Running = false;
        Time.timeScale = 0f;
        CancelPlace();
        Select(null);
        if (win) GameProgress.CompleteLevel(LevelDef.Index);
        AudioManager.Play(win ? "win" : "lose", 0.7f);
        if (FxManager.Instance != null) FxManager.Instance.Shake(0.25f, 0.5f);
        if (Hud != null) Hud.ShowResult(win);
    }

    // ---------- 暂停 / 倍速 / 场景 ----------
    public void TogglePause()
    {
        if (Over) return;
        Paused = !Paused;
        Time.timeScale = Paused ? 0f : Speed;
        if (Hud != null) Hud.RefreshPause();
    }

    public void SetPaused(bool p)
    {
        if (Over) return;
        Paused = p;
        Time.timeScale = p ? 0f : Speed;
        if (Hud != null) Hud.RefreshPause();
    }

    public void ToggleSpeed()
    {
        if (Over) return;
        Speed = Speed == 1 ? 2 : 1;
        if (!Paused) Time.timeScale = Speed;
        if (Hud != null) Hud.RefreshPause();
    }

    public void RestartLevel()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void NextLevel()
    {
        if (LevelDef.Index >= 3) return;
        GameProgress.SelectedLevel = LevelDef.Index + 1;
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void BackToMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene("MainMenu");
    }

    // ---------- 工具 ----------
    public Vector3 MouseWorld()
    {
        var cam = Camera.main;
        if (cam == null) return Vector3.zero;
        var p = cam.ScreenToWorldPoint(Input.mousePosition);
        p.z = 0f;
        return p;
    }

    public static bool PointerOverUI()
    {
        return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
    }

    public int CountBuildings(Faction f, TowerCategory cat)
    {
        int n = 0;
        for (int i = 0; i < Buildings.Count; i++)
            if (Buildings[i].IsAlive && Buildings[i].Faction == f && Buildings[i].Def.Category == cat) n++;
        return n;
    }

    public List<Building> BuildingsOf(Faction f, TowerCategory cat = (TowerCategory)(-1))
    {
        var res = new List<Building>();
        for (int i = 0; i < Buildings.Count; i++)
        {
            var b = Buildings[i];
            if (!b.IsAlive || b.Faction != f) continue;
            if ((int)cat != -1 && b.Def.Category != cat) continue;
            res.Add(b);
        }
        return res;
    }
}
