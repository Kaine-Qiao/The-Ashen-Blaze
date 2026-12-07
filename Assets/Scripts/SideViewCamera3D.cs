using UnityEngine;

/// <summary>
/// 3D 横版 RTS 镜头：相机永远正对 +Z，在背景平面 (planeZ) 的 X/Y 上平移；
/// 透视模式靠前后推拉缩放，正交模式靠 orthoSize 缩放。边界随缩放动态夹取。
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Camera))]
public class SideViewCamera3D : MonoBehaviour
{
    [Header("背景平面")]
    [Tooltip("横版内容的 Z 位置，相机永远沿 +Z 看向这里")]
    public float planeZ = -12.86f;

    [Header("地图边界（世界 X/Y，不是像素）")]
    public bool autoGetBounds = true;
    [Tooltip("拖 BackGround，或拖包住整张地图的空物体")]
    public Transform mapRoot;
    public Vector2 manualMin = new Vector2(-10.5f, -0.36f);
    public Vector2 manualMax = new Vector2(10.5f, 2.55f);

    [Header("投影方式")]
    public bool orthographic = false;

    [Header("透视缩放（改相机到平面的距离）")]
    public float distance = 5.4f;
    public float minDistance = 2.7f;
    public float maxDistance = 13.5f;

    [Header("正交缩放（改 Size）")]
    public float orthoSize = 1.45f;
    public float minOrthoSize = 0.7f;
    public float maxOrthoSize = 3.6f;

    [Header("缩放手感")]
    [Tooltip("每格滚轮缩放的比例，0.15 = 每格 15%")]
    public float zoomStep = 0.15f;
    public float zoomSmoothTime = 0.12f;

    [Header("平移")]
    [Tooltip("键盘速度：每秒移动几个屏宽")]
    public float keyboardScreenPerSecond = 0.5f;
    [Tooltip("边缘滚动速度：每秒移动几个屏宽")]
    public float edgeScreenPerSecond = 0.8f;
    [Range(0.005f, 0.3f)] public float edgeLeftRight = 0.04f;
    public bool edgeScrollVertical = false;
    [Range(0.005f, 0.3f)] public float edgeTopBottom = 0.08f;
    public bool middleDragPan = true;

    [Header("平滑")]
    public float smoothTime = 0.1f;

    Camera cam;
    Vector2 focus, focusGoal, focusVel;      // 背景平面上的注视点
    float distanceTarget, distanceVel;
    float orthoTarget, orthoVel;
    Vector2 mapMin, mapMax;
    Vector3 lastMouse;

    void Awake()
    {
        cam = GetComponent<Camera>();
        cam.orthographic = orthographic;
        transform.rotation = Quaternion.identity;        // 永远正对 +Z

        distanceTarget = distance;
        orthoTarget = orthoSize;
        cam.orthographicSize = orthoSize;

        RefreshBounds();
        focus = focusGoal = new Vector2((mapMin.x + mapMax.x) * 0.5f,
                                        (mapMin.y + mapMax.y) * 0.5f);
        Apply();
    }

    void LateUpdate()
    {
        float dt = Time.deltaTime;

        HandleZoomInput();

        if (orthographic)
            cam.orthographicSize = Mathf.SmoothDamp(cam.orthographicSize, orthoTarget,
                                                    ref orthoVel, zoomSmoothTime);
        else
            distance = Mathf.SmoothDamp(distance, distanceTarget, ref distanceVel, zoomSmoothTime);

        float halfH = HalfHeight();
        float halfW = halfH * cam.aspect;

        focusGoal += HandlePan(dt, halfW * 2f);

        ClampToMap(ref focusGoal, halfW, halfH);
        focus = Vector2.SmoothDamp(focus, focusGoal, ref focusVel, smoothTime);
        ClampToMap(ref focus, halfW, halfH);

        Apply();
    }

    // 关键：透视下"一屏能看多高"由相机到背景平面的距离决定
    float HalfHeight()
    {
        return orthographic ? cam.orthographicSize
                            : distance * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
    }

    void Apply()
    {
        transform.position = new Vector3(focus.x, focus.y, planeZ - distance);
    }

    void HandleZoomInput()
    {
        float dir = 0f;
        float scroll = Input.GetAxis("Mouse ScrollWheel");
        if (scroll > 0.0001f) dir = -1f;
        else if (scroll < -0.0001f) dir = 1f;

        if (Input.GetKeyDown(KeyCode.Equals) || Input.GetKeyDown(KeyCode.KeypadPlus)) dir = -1f;
        if (Input.GetKeyDown(KeyCode.Minus) || Input.GetKeyDown(KeyCode.KeypadMinus)) dir = 1f;

        if (dir == 0f) return;

        if (orthographic)
            orthoTarget = Mathf.Clamp(orthoTarget * (1f + dir * zoomStep), minOrthoSize, maxOrthoSize);
        else
            distanceTarget = Mathf.Clamp(distanceTarget * (1f + dir * zoomStep), minDistance, maxDistance);
    }

    Vector2 HandlePan(float dt, float screenW)
    {
        Vector2 move = Vector2.zero;

        float h = Input.GetAxisRaw("Horizontal");
        float v = Input.GetAxisRaw("Vertical");
        if (Mathf.Abs(h) > 0.01f || Mathf.Abs(v) > 0.01f)
            move += new Vector2(h, v).normalized * (keyboardScreenPerSecond * screenW * dt);

        Vector3 m = Input.mousePosition;
        if (m.x >= 0 && m.y >= 0 && m.x <= Screen.width && m.y <= Screen.height)
        {
            float tx = Screen.width * edgeLeftRight;
            float ex = 0f;
            if (m.x < tx) ex = m.x / tx - 1f;
            else if (m.x > Screen.width - tx) ex = 1f - (Screen.width - m.x) / tx;

            float ey = 0f;
            if (edgeScrollVertical)
            {
                float ty = Screen.height * edgeTopBottom;
                if (m.y < ty) ey = m.y / ty - 1f;
                else if (m.y > Screen.height - ty) ey = 1f - (Screen.height - m.y) / ty;
            }
            move += new Vector2(ex, ey) * (edgeScreenPerSecond * screenW * dt);
        }

        if (middleDragPan)
        {
            if (Input.GetMouseButtonDown(2)) lastMouse = Input.mousePosition;
            if (Input.GetMouseButton(2))
            {
                Vector2 d = (Vector2)(Input.mousePosition - lastMouse);
                lastMouse = Input.mousePosition;
                float worldPerPixel = 2f * HalfHeight() / Mathf.Max(Screen.height, 1);
                move += new Vector2(-d.x, -d.y) * worldPerPixel;
            }
        }

        return move;
    }

    void ClampToMap(ref Vector2 p, float halfW, float halfH)
    {
        float loX = mapMin.x + halfW, hiX = mapMax.x - halfW;
        p.x = loX > hiX ? (mapMin.x + mapMax.x) * 0.5f : Mathf.Clamp(p.x, loX, hiX);

        float loY = mapMin.y + halfH, hiY = mapMax.y - halfH;
        p.y = loY > hiY ? (mapMin.y + mapMax.y) * 0.5f : Mathf.Clamp(p.y, loY, hiY);
    }

    void RefreshBounds()
    {
        if (autoGetBounds && mapRoot != null)
        {
            var rs = mapRoot.GetComponentsInChildren<Renderer>();
            if (rs.Length > 0)
            {
                Bounds b = rs[0].bounds;
                for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
                mapMin = new Vector2(b.min.x, b.min.y);
                mapMax = new Vector2(b.max.x, b.max.y);
                return;
            }
        }
        mapMin = manualMin;
        mapMax = manualMax;
    }

    public void JumpTo(Vector2 worldXY, bool instant = false)
    {
        focusGoal = worldXY;
        if (instant)
        {
            focus = focusGoal;
            focusVel = Vector2.zero;
            Apply();
        }
    }
}
