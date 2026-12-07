using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 选择与指令：左键点选 / 框选，右键移动或攻击，F 跟随选中单位。
/// 拖拽框在 HUD 里绘制（读 DragGuiRect）。
/// </summary>
public class SelectionManager : MonoBehaviour
{
    public static SelectionManager I { get; private set; }

    public readonly List<Unit> SelectedUnits = new List<Unit>();
    public PlacedBuilding SelectedBuilding;
    public bool Following { get; private set; }

    public bool IsDragging { get; private set; }
    public Rect DragGuiRect { get; private set; }

    Vector3 dragStart;
    bool dragging;
    bool suppressClick;
    readonly List<int> netIds = new List<int>();

    void Awake() { I = this; }

    void Update()
    {
        if (GameManager.I == null || GameManager.I.State != GameState.Playing) return;
        if (HUD.MouseOverUI) { dragging = false; IsDragging = false; return; }

        // 建造模式下左键归 BuildingPlacer
        bool buildMode = BuildingPlacer.I != null && BuildingPlacer.I.IsBuilding;

        if (Input.GetKeyDown(KeyCode.F)) ToggleFollow();
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            ClearSelection();
            Following = false;
        }

        if (!buildMode && Input.GetMouseButtonDown(0))
        {
            dragging = true;
            dragStart = Input.mousePosition;
            IsDragging = false;
        }

        if (dragging && Input.GetMouseButton(0))
        {
            Vector3 d = Input.mousePosition - dragStart;
            if (d.magnitude > 6f)
            {
                IsDragging = true;
                DragGuiRect = ToGuiRect(dragStart, Input.mousePosition);
            }
        }

        if (dragging && Input.GetMouseButtonUp(0))
        {
            dragging = false;
            if (IsDragging) { BoxSelect(ToGuiRect(dragStart, Input.mousePosition)); }
            else if (!buildMode) { ClickSelect(); }
            IsDragging = false;
        }

        if (!buildMode && Input.GetMouseButtonDown(1)) IssueCommand();
    }

    // ------------------------------------------------------------------ 选择

    void ClickSelect()
    {
        if (!BuildingPlacer.ScreenToPlane(Input.mousePosition, GridMap.I.PlaneZ, out Vector3 world)) return;

        var u = FindUnitAt(world);
        if (u != null)
        {
            ClearSelection();
            SelectedUnits.Add(u);
            Following = false;
            RefreshRings();
            return;
        }

        var b = BuildingPlacer.I.FindPlayerBuildingAt(world);
        ClearSelection();
        SelectedBuilding = b;
        RefreshRings();
        Following = false;
    }

    void BoxSelect(Rect gui)
    {
        ClearSelection();
        var cam = Camera.main;
        if (cam == null) return;

        int myTeam = NetSession.MyTeam;
        var all = Unit.All;
        for (int i = 0; i < all.Count; i++)
        {
            var u = all[i];
            if (!u.IsAlive || u.team != myTeam) continue;
            Vector3 sp = cam.WorldToScreenPoint(u.Center);
            if (sp.z < 0f) continue;
            Vector2 p = new Vector2(sp.x, Screen.height - sp.y);
            if (gui.Contains(p)) SelectedUnits.Add(u);
        }
        RefreshRings();
        Following = false;
    }

    Unit FindUnitAt(Vector3 world)
    {
        var all = Unit.All;
        Unit best = null; float bestD = 1.4f;
        for (int i = 0; i < all.Count; i++)
        {
            var u = all[i];
            if (!u.IsAlive) continue;
            float d = Vector3.Distance(new Vector2(u.Center.x, u.Center.y), new Vector2(world.x, world.y));
            if (d < bestD) { bestD = d; best = u; }
        }
        return best;
    }

    public void ClearSelection()
    {
        SelectedUnits.Clear();
        SelectedBuilding = null;
        RefreshRings();
    }

    /// <summary>某个单位被移除（联机快照）时把它从选择里踢掉</summary>
    public void Forget(Unit u)
    {
        if (u == null) return;
        SelectedUnits.Remove(u);
        if (SelectedUnits.Count == 0) Following = false;
    }

    void RefreshRings()
    {
        var all = Unit.All;
        for (int i = 0; i < all.Count; i++) all[i].SetSelected(false);
        for (int i = 0; i < SelectedUnits.Count; i++) SelectedUnits[i].SetSelected(true);
    }

    // ------------------------------------------------------------------ 指令

    void IssueCommand()
    {
        if (SelectedUnits.Count == 0) return;
        if (!BuildingPlacer.ScreenToPlane(Input.mousePosition, GridMap.I.PlaneZ, out Vector3 world)) return;

        // 敌方单位优先
        var targetUnit = FindEnemyUnitAt(world);
        var targetBuilding = targetUnit != null ? null : FindEnemyBuildingAt(world);

        if (NetSession.IsClient)
        {
            NetSession.CollectIds(SelectedUnits, netIds);
            if (targetUnit != null) NetSession.I.SendAttack(netIds, true, targetUnit.id);
            else if (targetBuilding != null) NetSession.I.SendAttack(netIds, false, targetBuilding.id);
            else NetSession.I.SendMove(netIds, world);
            return;
        }

        if (targetUnit != null)
        {
            for (int i = 0; i < SelectedUnits.Count; i++) SelectedUnits[i].CommandAttack(targetUnit);
            return;
        }

        if (targetBuilding != null)
        {
            for (int i = 0; i < SelectedUnits.Count; i++) SelectedUnits[i].CommandAttack(targetBuilding);
            return;
        }

        for (int i = 0; i < SelectedUnits.Count; i++) SelectedUnits[i].CommandMove(world);
    }

    Unit FindEnemyUnitAt(Vector3 world)
    {
        int myTeam = NetSession.MyTeam;
        var all = Unit.All;
        Unit best = null; float bestD = 1.6f;
        for (int i = 0; i < all.Count; i++)
        {
            var u = all[i];
            if (!u.IsAlive || u.team == myTeam) continue;
            float d = Vector3.Distance(new Vector2(u.Center.x, u.Center.y), new Vector2(world.x, world.y));
            if (d < bestD) { bestD = d; best = u; }
        }
        return best;
    }

    PlacedBuilding FindEnemyBuildingAt(Vector3 world)
    {
        int myTeam = NetSession.MyTeam;
        var all = Registry.I.All;
        for (int i = all.Count - 1; i >= 0; i--)
        {
            var b = all[i];
            if (!b.IsAlive || b.team == myTeam) continue;
            if (b.ContainsPoint(world)) return b;
        }
        return null;
    }

    // ------------------------------------------------------------------ 跟随

    void ToggleFollow()
    {
        if (SelectedUnits.Count == 0 && SelectedBuilding == null) { Following = false; return; }
        Following = !Following;
    }

    public Vector3? FollowPoint
    {
        get
        {
            if (SelectedUnits.Count > 0 && SelectedUnits[0] != null) return SelectedUnits[0].Center;
            if (SelectedBuilding != null) return SelectedBuilding.Center;
            return null;
        }
    }

    static Rect ToGuiRect(Vector3 a, Vector3 b)
    {
        float x1 = Mathf.Min(a.x, b.x);
        float x2 = Mathf.Max(a.x, b.x);
        float y1 = Mathf.Min(Screen.height - a.y, Screen.height - b.y);
        float y2 = Mathf.Max(Screen.height - a.y, Screen.height - b.y);
        return new Rect(x1, y1, x2 - x1, y2 - y1);
    }
}
