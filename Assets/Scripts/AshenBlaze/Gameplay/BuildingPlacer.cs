using UnityEngine;

/// <summary>
/// 建造 / 拆除 / 升级。左侧点地面放置，右键取消。
/// 校验交给 BuildingFactory.CanPlace（占格、范围、等级、唯一性）。
/// </summary>
public class BuildingPlacer : MonoBehaviour
{
    public static BuildingPlacer I { get; private set; }

    public BuildingKind? Selected;

    GameObject ghost;
    Renderer ghostRenderer;
    Material ghostMat;
    Vector2Int ghostMin;
    bool ghostValid;
    string ghostReason = "";

    public bool IsBuilding => Selected.HasValue;
    public string Reason => ghostReason;

    void Awake() { I = this; }

    void Start() { CreateGhost(); }

    void CreateGhost()
    {
        ghost = GameObject.CreatePrimitive(PrimitiveType.Cube);
        ghost.name = "BuildGhost";
        Destroy(ghost.GetComponent<Collider>());
        ghostRenderer = ghost.GetComponent<Renderer>();

        var sh = Shader.Find("Sprites/Default");
        if (sh == null) sh = Shader.Find("Unlit/Color");
        ghostMat = new Material(sh);
        ghostRenderer.sharedMaterial = ghostMat;
        ghost.SetActive(false);
    }

    void Update()
    {
        if (GameManager.I == null || GameManager.I.State != GameState.Playing) { HideGhost(); return; }
        if (HUD.MouseOverUI) { HideGhost(); return; }

        if (Input.GetMouseButtonDown(1))
        {
            Selected = null;
            HideGhost();
            return;
        }

        if (!Selected.HasValue) { HideGhost(); return; }

        UpdateGhost();

        if (Input.GetMouseButtonDown(0))
        {
            if (ghostValid)
            {
                if (NetSession.IsClient)
                {
                    // 联机客户端：把建造请求发给主机，等快照里出现这座建筑
                    NetSession.I.SendBuild(Selected.Value, ghostMin);
                    Selected = null;
                    HideGhost();
                    return;
                }

                var def = Defs.B(Selected.Value);
                if (Economy.I.Spend(NetSession.MyTeam, def.cost))
                    BuildingFactory.Place(Selected.Value, NetSession.MyTeam, ghostMin);
                else GameAudio.Error();
            }
            else
            {
                GameAudio.Error();   // 放不下的地方给个提示音
            }
        }
    }

    void UpdateGhost()
    {
        var g = GridMap.I;
        var def = Defs.B(Selected.Value);

        if (!ScreenToPlane(Input.mousePosition, g.PlaneZ, out Vector3 world)) { HideGhost(); return; }

        Vector2Int c = g.WorldToCell(world);
        ghostMin = new Vector2Int(c.x - def.w / 2, c.y - def.h / 2);

        ghost.SetActive(true);
        float cell = g.CellSize;
        ghost.transform.position = new Vector3(
            g.Origin.x + (ghostMin.x + def.w * 0.5f) * cell,
            g.Origin.y + (ghostMin.y + def.h * 0.5f) * cell,
            g.PlaneZ - 0.9f);
        ghost.transform.localScale = new Vector3(def.w * cell * 0.95f, def.h * cell * 0.95f, 0.08f);

        ghostValid = BuildingFactory.CanPlace(Selected.Value, NetSession.MyTeam, ghostMin, out ghostReason)
                     && Economy.I.CanAfford(NetSession.MyTeam, def.cost);
        if (ghostValid == false && ghostReason == "" && !Economy.I.CanAfford(NetSession.MyTeam, def.cost))
            ghostReason = "资源不足";

        ghostMat.color = ghostValid ? new Color(0.3f, 1f, 0.45f, 0.38f) : new Color(1f, 0.3f, 0.3f, 0.38f);
    }

    void HideGhost()
    {
        if (ghost != null) ghost.SetActive(false);
    }

    /// <summary>直接拆除（属性栏按一下就生效，不进拆除模式）：返还一半，大本营不能拆</summary>
    public void Demolish(PlacedBuilding b)
    {
        if (b == null || !b.IsAlive) return;
        if (b.kind == BuildingKind.Headquarters) return;
        if (b.team != NetSession.MyTeam) return;

        if (NetSession.IsClient) { NetSession.I.SendDemolish(b.id); return; }

        Economy.I.Refund(b.team, b.Def.cost, 0.5f);
        Registry.I.Remove(b);
        GameAudio.Build();
    }

    public PlacedBuilding FindPlayerBuildingAt(Vector3 world)
    {
        int myTeam = NetSession.MyTeam;
        var all = Registry.I.All;
        for (int i = all.Count - 1; i >= 0; i--)
        {
            var b = all[i];
            if (!b.IsAlive || b.team != myTeam) continue;
            if (b.ContainsPoint(world)) return b;
        }
        return null;
    }

    /// <summary>升级费用：大本营固定 木/金 = 150×等级；其它建筑 = 基础造价 × 当前等级 × 0.8</summary>
    public int[] UpgradeCost(PlacedBuilding b)
    {
        var cost = new int[4];
        if (b == null) return cost;

        if (b.kind == BuildingKind.Headquarters)
        {
            cost[(int)ResKind.Wood] = 150 * b.level;
            cost[(int)ResKind.Gold] = 150 * b.level;
            return cost;
        }

        for (int i = 0; i < 4; i++) cost[i] = Mathf.RoundToInt(b.Def.cost[i] * b.level * 0.8f);
        return cost;
    }

    public bool CanUpgrade(PlacedBuilding b)
    {
        if (b == null || b.level >= 3) return false;
        if (b.kind == BuildingKind.Farm || b.kind == BuildingKind.LumberMill ||
            b.kind == BuildingKind.Quarry || b.kind == BuildingKind.GoldMine) return false;
        if (b.kind == BuildingKind.Headquarters && b.level >= 3) return false;
        return true;
    }

    public void Upgrade(PlacedBuilding b)
    {
        if (!CanUpgrade(b)) return;
        if (NetSession.IsClient) { NetSession.I.SendUpgrade(b.id); return; }
        var cost = UpgradeCost(b);
        if (!Economy.I.Spend(b.team, cost)) { GameAudio.Error(); return; }
        Registry.I.Upgrade(b);
        GameAudio.Upgrade();
    }

    // ------------------------------------------------------------------ 工具

    public static bool ScreenToPlane(Vector3 screen, float z, out Vector3 world)
    {
        world = Vector3.zero;
        var cam = Camera.main;
        if (cam == null) return false;
        var ray = cam.ScreenPointToRay(screen);
        var plane = new Plane(Vector3.forward, new Vector3(0f, 0f, z));
        if (!plane.Raycast(ray, out float dist)) return false;
        world = ray.GetPoint(dist);
        return true;
    }
}
