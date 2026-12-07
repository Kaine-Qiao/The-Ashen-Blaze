using UnityEngine;

/// <summary>
/// 横版 RTS 镜头：正交、XY 平移、档位缩放、跟随选中单位、边缘滚动、中键拖拽。
/// 新增「全图」档：按地图尺寸与当前画面比例算出正交尺寸，让整张地图正好铺满 16:9 画面。
/// </summary>
public class RTSCamera : MonoBehaviour
{
    public static RTSCamera I { get; private set; }

    [Header("平面深度")]
    public float planeZ = -12.84f;
    public float cameraZ = -45f;

    [Header("移动")]
    public float keySpeed = 18f;
    public float edgeSpeed = 22f;
    public float edgePixels = 8f;
    public bool edgeScroll = true;

    [Header("缩放档位（正交尺寸，越小越近）")]
    public float[] zoomSteps = { 5f, 7.5f, 10f, 14f };
    public int zoomIndex = 3;
    public float zoomLerp = 9f;

    [Header("跟随")]
    public float followLerp = 7f;

    [Tooltip("允许镜头越过地图边缘的比例（全图档也能拖动一点）")]
    public float panSlack = 0.12f;

    [Header("全图模式")]
    public bool fitMapOnStart = true;
    [Tooltip("全图档为右侧建造栏让出的像素宽度")]
    public float fitPaddingRightPixels = 0f;

    [Header("边界（世界坐标）")]
    public Vector2 boundsMin = new Vector2(-64f, 0f);
    public Vector2 boundsMax = new Vector2(64f, 72f);

    /// <summary>让整张地图刚好装进画面所需的正交尺寸（按当前画面比例实时计算）</summary>
    public float FitSize { get; private set; }

    /// <summary>当前实际可用的缩放档位（最后一个是「全图」）</summary>
    public float[] Steps => steps;

    float[] steps;
    Vector3 targetPos;
    float targetSize;
    bool dragging;
    Vector3 dragOrigin;

    void Awake()
    {
        I = this;
        var cam = GetComponent<Camera>();
        if (cam != null) { cam.orthographic = true; cam.orthographicSize = zoomSteps[Mathf.Clamp(zoomIndex, 0, zoomSteps.Length - 1)]; }
    }

    void Start()
    {
        if (GridMap.I != null) ConfigureFromMap();

        Rebuild();
        targetPos = new Vector3((boundsMin.x + boundsMax.x) * 0.5f,
                                (boundsMin.y + boundsMax.y) * 0.5f, cameraZ);
        if (fitMapOnStart) FitMap();
        else
        {
            targetSize = steps[Mathf.Clamp(zoomIndex, 0, steps.Length - 1)];
            targetPos = new Vector3((boundsMin.x + boundsMax.x) * 0.5f, (boundsMin.y + boundsMax.y) * 0.5f, cameraZ);
        }
        transform.position = targetPos;
        if (GetComponent<Camera>() != null) GetComponent<Camera>().orthographicSize = targetSize;
    }

    /// <summary>从 GridMap 读取地图边界</summary>
    public void ConfigureFromMap()
    {
        var g = GridMap.I;
        if (g == null) return;
        Configure(new Vector2(g.Origin.x, g.Origin.y),
                  new Vector2(g.Origin.x + g.Width * g.CellSize, g.Origin.y + g.Height * g.CellSize));
    }

    public void Configure(Vector2 min, Vector2 max)
    {
        boundsMin = min;
        boundsMax = max;
        Rebuild();
        if (fitMapOnStart) FitMap();
    }

    void Rebuild()
    {
        var cam = GetComponent<Camera>();
        float aspect = cam != null ? cam.aspect : 16f / 9f;
        float w = boundsMax.x - boundsMin.x;
        float h = boundsMax.y - boundsMin.y;

        FitSize = Mathf.Max(h * 0.5f, w * 0.5f / Mathf.Max(0.1f, aspect));

        steps = new float[zoomSteps.Length + 1];
        for (int i = 0; i < zoomSteps.Length; i++) steps[i] = Mathf.Min(zoomSteps[i], FitSize * 0.99f);
        steps[steps.Length - 1] = FitSize;
        zoomIndex = Mathf.Clamp(zoomIndex, 0, steps.Length - 1);
    }

    /// <summary>立刻切到「全图」档，地图铺满画面（右侧给建造栏让位）</summary>
    public void FitMap()
    {
        if (steps == null) Rebuild();
        zoomIndex = steps.Length - 1;
        FitSize = ComputeFitSize(out float offsetX);
        targetSize = FitSize;
        targetPos = new Vector3((boundsMin.x + boundsMax.x) * 0.5f + offsetX,
                                (boundsMin.y + boundsMax.y) * 0.5f, cameraZ);
    }

    /// <summary>
    /// 计算「全图」档的正交尺寸：地图完整塞进 16:9 画面，并为右侧建造栏留出空档，
    /// 这样敌方大本营不会被 UI 挡住。
    /// </summary>
    float ComputeFitSize(out float offsetX)
    {
        var cam = GetComponent<Camera>();
        float aspect = cam != null ? cam.aspect : 16f / 9f;
        float mapW = boundsMax.x - boundsMin.x;
        float mapH = boundsMax.y - boundsMin.y;

        float pad = Mathf.Clamp(fitPaddingRightPixels, 0f, Screen.width * 0.4f);
        float usable = Mathf.Max(1f, Screen.width - pad);
        float k = Screen.width / usable;

        float size = Mathf.Max(mapH * 0.5f, mapW * k * 0.5f / Mathf.Max(0.1f, aspect));
        float worldPerPixel = (2f * size * aspect) / Mathf.Max(1f, Screen.width);
        offsetX = pad * 0.5f * worldPerPixel;
        return size;
    }

    void Update()
    {
        if (GameManager.I != null && GameManager.I.State == GameState.Menu) return;

        if (Input.GetKeyDown(KeyCode.Z) || Input.GetKeyDown(KeyCode.Home)) FitMap();

        HandleZoom();
        HandlePan();
        HandleFollow();
        Apply();
    }

    void HandleZoom()
    {
        float scroll = Input.mouseScrollDelta.y;
        if (Mathf.Abs(scroll) < 0.01f) return;
        if (HUD.MouseOverUI) return;

        int ni = zoomIndex + (scroll > 0 ? -1 : 1);
        ni = Mathf.Clamp(ni, 0, steps.Length - 1);
        if (ni == zoomIndex) return;
        zoomIndex = ni;
        targetSize = steps[zoomIndex];
    }

    void HandlePan()
    {
        Vector2 dir = Vector2.zero;

        if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) dir.x -= 1f;
        if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) dir.x += 1f;
        if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) dir.y += 1f;
        if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) dir.y -= 1f;

        float spd = GameSettings.CameraSpeed;

        if (dir.sqrMagnitude > 0f)
            targetPos += (Vector3)(dir.normalized * keySpeed * spd * Time.unscaledDeltaTime);

        if (edgeScroll && Application.isFocused)
        {
            Vector3 m = Input.mousePosition;
            if (m.x >= 0 && m.y >= 0 && m.x <= Screen.width && m.y <= Screen.height)
            {
                if (m.x < edgePixels) targetPos.x -= edgeSpeed * spd * Time.unscaledDeltaTime;
                if (m.x > Screen.width - edgePixels) targetPos.x += edgeSpeed * spd * Time.unscaledDeltaTime;
                if (m.y < edgePixels) targetPos.y -= edgeSpeed * spd * Time.unscaledDeltaTime;
                if (m.y > Screen.height - edgePixels) targetPos.y += edgeSpeed * spd * Time.unscaledDeltaTime;
            }
        }

        // 中键拖拽
        if (Input.GetMouseButtonDown(2))
        {
            dragging = true;
            dragOrigin = Input.mousePosition;
        }
        if (Input.GetMouseButton(2) && dragging)
        {
            Vector3 delta = Input.mousePosition - dragOrigin;
            dragOrigin = Input.mousePosition;
            float scale = (targetSize * 2f) / Mathf.Max(1f, Screen.height);
            targetPos -= new Vector3(delta.x * scale, delta.y * scale, 0f);
        }
        if (Input.GetMouseButtonUp(2)) dragging = false;
    }

    void HandleFollow()
    {
        var sel = SelectionManager.I;
        if (sel == null || !sel.Following) return;
        var p = sel.FollowPoint;
        if (p.HasValue) targetPos = new Vector3(p.Value.x, p.Value.y, cameraZ);
    }

    void Apply()
    {
        var cam = GetComponent<Camera>();
        float aspect = cam != null ? cam.aspect : 16f / 9f;

        // 每帧重算：改 Game 视图分辨率 / 开关 UI 时，全图档都能立刻贴合
        FitSize = ComputeFitSize(out _);
        if (steps != null && steps.Length > 0) steps[steps.Length - 1] = FitSize;

        if (zoomIndex == steps.Length - 1) targetSize = FitSize;

        float size = cam != null ? cam.orthographicSize : targetSize;
        size = Mathf.Lerp(size, targetSize, 1f - Mathf.Exp(-zoomLerp * Time.unscaledDeltaTime));
        if (cam != null) cam.orthographicSize = size;

        float halfH = size;
        float halfW = size * aspect;

        // 允许多出来一点边，这样全图档也能用中键拖动
        float slackX = halfW * panSlack;
        float slackY = halfH * panSlack;

        float minX = boundsMin.x + halfW - slackX, maxX = boundsMax.x - halfW + slackX;
        float minY = boundsMin.y + halfH - slackY, maxY = boundsMax.y - halfH + slackY;

        if (minX > maxX) { float c = (boundsMin.x + boundsMax.x) * 0.5f; minX = maxX = c; }
        if (minY > maxY) { float c = (boundsMin.y + boundsMax.y) * 0.5f; minY = maxY = c; }

        targetPos.x = Mathf.Clamp(targetPos.x, minX, maxX);
        targetPos.y = Mathf.Clamp(targetPos.y, minY, maxY);
        targetPos.z = cameraZ;

        transform.position = Vector3.Lerp(transform.position, targetPos, 1f - Mathf.Exp(-followLerp * Time.unscaledDeltaTime));
        transform.rotation = Quaternion.identity;
    }

    public void Focus(Vector3 world)
    {
        targetPos = new Vector3(world.x, world.y, cameraZ);
    }
}
