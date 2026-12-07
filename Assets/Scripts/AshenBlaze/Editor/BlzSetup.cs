using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// 一键把当前场景搭成可玩的战斗场景。
/// 菜单：Tools / Ashen Blaze / ① 搭建战斗场景
/// </summary>
public static class BlzSetup
{
    const float PlaneZ = -12.84f;

    [MenuItem("Tools/Ashen Blaze/① 搭建战斗场景 (Build Battle Scene)")]
    public static void BuildBattleScene()
    {
        // ---------- 1. 网格数据 ----------
        var gridGo = FindOrCreate("GridRoot");
        var grid = GetOrAdd<GridMap>(gridGo);
        grid.width = 64;
        grid.height = 36;
        grid.cellSize = 2f;
        grid.origin = new Vector3(-64f, 0f, PlaneZ);
        gridGo.transform.position = Vector3.zero;

        var linesGo = FindOrCreate("GridLines", gridGo.transform);
        var lines = GetOrAdd<GridRenderer>(linesGo);
        lines.map = grid;
        lines.lineOffset = 0.02f;

        // ---------- 2. 背景板 ----------
        var bg = GameObject.Find("BackGround");
        if (bg == null)
        {
            bg = GameObject.CreatePrimitive(PrimitiveType.Cube);
            bg.name = "BackGround";
            bg.transform.position = new Vector3(0f, 36f, PlaneZ + 0.02f);
            bg.transform.localScale = new Vector3(132f, 76f, 0.01f);
            Object.DestroyImmediate(bg.GetComponent<Collider>());
        }
        else
        {
            // 原来的背景只有 21×3，铺不满 128×72 的战场（正好 16:9），这里按地图大小重设一次
            var sc = bg.transform.localScale;
            if (sc.x < 120f || sc.y < 70f)
            {
                bg.transform.position = new Vector3(0f, 36f, PlaneZ + 0.02f);
                bg.transform.rotation = Quaternion.identity;
                bg.transform.localScale = new Vector3(132f, 76f, 0.01f);
                Debug.Log("[灰烬之焰] 已把 BackGround 放大到 132×76 以覆盖整张战场（可 Ctrl+Z 撤销）。");
            }
        }

        // ---------- 3. 相机 ----------
        var camGo = GameObject.Find("Main Camera");
        if (camGo == null)
        {
            var c = Camera.main;
            if (c != null) camGo = c.gameObject;
        }
        if (camGo == null)
        {
            camGo = new GameObject("Main Camera");
            camGo.AddComponent<Camera>();
        }
        camGo.tag = "MainCamera";

        var old = camGo.GetComponent<SideViewCamera3D>();
        if (old != null) Object.DestroyImmediate(old);

        var cam = GetOrAdd<Camera>(camGo);
        cam.orthographic = true;
        cam.orthographicSize = 10f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.06f, 0.07f, 0.10f);
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 200f;

        camGo.transform.position = new Vector3(0f, 36f, -45f);
        camGo.transform.rotation = Quaternion.identity;

        var rts = GetOrAdd<RTSCamera>(camGo);
        rts.planeZ = PlaneZ;
        rts.cameraZ = -45f;
        rts.zoomIndex = 3;
        rts.fitMapOnStart = true;
        rts.boundsMin = new Vector2(-64f, 0f);
        rts.boundsMax = new Vector2(64f, 72f);

        // ---------- 4. 游戏逻辑根 ----------
        var gameGo = FindOrCreate("GameRoot");
        GetOrAdd<Registry>(gameGo);
        GetOrAdd<Economy>(gameGo);
        GetOrAdd<BuildingPlacer>(gameGo);
        GetOrAdd<SelectionManager>(gameGo);
        GetOrAdd<EnemyAI>(gameGo);
        GetOrAdd<GameManager>(gameGo);
        GetOrAdd<HUD>(gameGo);

        // ---------- 5. 收尾 ----------
        EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());

        Debug.Log("<color=#7fd16a>[灰烬之焰]</color> 战斗场景已搭好：GridRoot / GameRoot / 相机。\n" +
                  "地图 64×36 格 = 128×72 米，正好 16:9，相机会自动「全图」铺满画面。\n" +
                  "如果画面空白，检查 Main Camera 的 Z 是否为 -45。");
        Selection.activeGameObject = gameGo;
    }

    static GameObject FindOrCreate(string name, Transform parent = null)
    {
        var go = GameObject.Find(name);
        if (go != null) return go;

        go = new GameObject(name);
        if (parent != null) go.transform.SetParent(parent, false);
        return go;
    }

    static T GetOrAdd<T>(GameObject go) where T : Component
    {
        var c = go.GetComponent<T>();
        return c != null ? c : go.AddComponent<T>();
    }
}
