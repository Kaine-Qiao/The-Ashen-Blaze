using UnityEngine;

[RequireComponent(typeof(Camera))]
public class CameraRig : MonoBehaviour
{
    public float MinSize = 3f;
    public float MaxSize = 5.5f;
    public float PanSpeed = 14f;
    public float ZoomSpeed = 3.5f;

    Camera cam;
    Vector3 dragOrigin;
    bool dragging;

    void Awake()
    {
        cam = GetComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = Mathf.Clamp(4.6f, MinSize, MaxSize);
        cam.backgroundColor = GameDB.Bg;
        cam.clearFlags = CameraClearFlags.SolidColor;
    }

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        HandleZoom();
        HandlePan(dt);
        Clamp();
    }

    void HandleZoom()
    {
        float scroll = Input.mouseScrollDelta.y;
        if (Mathf.Abs(scroll) > 0.01f)
        {
            Vector3 before = ScreenToWorld(Input.mousePosition);
            cam.orthographicSize = Mathf.Clamp(cam.orthographicSize - scroll * ZoomSpeed * 0.1f, MinSize, MaxSize);
            Vector3 after = ScreenToWorld(Input.mousePosition);
            transform.position += before - after;
        }
    }

    Vector3 ScreenToWorld(Vector3 screen)
    {
        var p = cam.ScreenToWorldPoint(screen);
        p.z = -10f;
        return p;
    }

    void HandlePan(float dt)
    {
        Vector3 move = Vector3.zero;
        if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) move.x -= 1f;
        if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) move.x += 1f;
        if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) move.y += 1f;
        if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) move.y -= 1f;

        // 中键拖拽
        if (Input.GetMouseButtonDown(2)) { dragging = true; dragOrigin = ScreenToWorld(Input.mousePosition); }
        if (Input.GetMouseButtonUp(2)) dragging = false;
        if (dragging && Input.GetMouseButton(2))
        {
            Vector3 now = ScreenToWorld(Input.mousePosition);
            transform.position += dragOrigin - now;
            dragOrigin = now;
        }

        if (move.sqrMagnitude > 0.001f)
        {
            float scale = cam.orthographicSize / 4.6f;
            transform.position += move.normalized * PanSpeed * scale * dt;
        }

        // 空格回到自己基地
        if (Input.GetKeyDown(KeyCode.Space) && BattleManager.I != null && BattleManager.I.PlayerBase != null)
            FocusOn(BattleManager.I.PlayerBase.transform.position);
    }

    public void FocusOn(Vector3 world)
    {
        transform.position = new Vector3(world.x, world.y, -10f);
    }

    void Clamp()
    {
        float halfH = cam.orthographicSize;
        float halfW = cam.orthographicSize * cam.aspect;
        float cx = transform.position.x;
        float cy = transform.position.y;

        float minX = GameDB.WorldMinX + halfW;
        float maxX = GameDB.WorldMaxX - halfW;
        if (minX > maxX) cx = (GameDB.WorldMinX + GameDB.WorldMaxX) * 0.5f;
        else cx = Mathf.Clamp(cx, minX, maxX);

        float minY = GameDB.WorldMinY + halfH;
        float maxY = GameDB.WorldMaxY - halfH;
        if (minY > maxY) cy = (GameDB.WorldMinY + GameDB.WorldMaxY) * 0.5f;
        else cy = Mathf.Clamp(cy, minY, maxY);

        transform.position = new Vector3(cx, cy, -10f);
    }

    public Rect ViewRect()
    {
        float halfH = cam.orthographicSize;
        float halfW = cam.orthographicSize * cam.aspect;
        return new Rect(transform.position.x - halfW, transform.position.y - halfH, halfW * 2f, halfH * 2f);
    }
}
