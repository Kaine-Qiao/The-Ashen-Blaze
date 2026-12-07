using UnityEngine;

public enum CellType : byte { Ground = 0, Blocked = 1, Resource = 2 }

/// <summary>
/// 网格地图数据层（横版 XY 平面）：格坐标 (x,y) 对应世界 X（水平）与 Y（垂直），Z 固定为背景墙深度。
/// 只存数据，不做任何渲染。
/// </summary>
public class GridMap : MonoBehaviour
{
    public static GridMap I { get; private set; }

    [Header("网格尺寸（格）")]
    public int width = 64;
    public int height = 36;
    [Tooltip("一格的世界边长（米）")]
    public float cellSize = 2f;
    [Tooltip("网格左下角的世界坐标，Z 即背景墙深度")]
    public Vector3 origin = new Vector3(-64f, 0f, -12.84f);

    CellType[] terrain;
    int[] occupant;

    public int Width => width;
    public int Height => height;
    public float CellSize => cellSize;
    public float PlaneZ => origin.z;
    public Vector3 Origin => origin;

    void Awake()
    {
        if (I != null && I != this)
        {
            Debug.LogWarning("场景里存在多个 GridMap，已忽略后一个。", this);
            enabled = false;
            return;
        }
        I = this;
        Allocate();
    }

    /// <summary>按关卡数据重建网格（换地图尺寸用，运行时可调用）</summary>
    public void Configure(int w, int h, float cell, Vector3 org)
    {
        width = Mathf.Max(8, w);
        height = Mathf.Max(6, h);
        cellSize = Mathf.Max(0.5f, cell);
        origin = org;
        Allocate();
    }

    void Allocate()
    {
        int n = width * height;
        terrain = new CellType[n];
        occupant = new int[n];
        for (int i = 0; i < n; i++) occupant[i] = -1;
    }

    public bool InBounds(int x, int y) => x >= 0 && y >= 0 && x < width && y < height;
    int Idx(int x, int y) => y * width + x;

    public Vector3 CellToWorld(int x, int y)
        => new Vector3(origin.x + (x + 0.5f) * cellSize,
                       origin.y + (y + 0.5f) * cellSize,
                       origin.z);

    public Vector2Int WorldToCell(Vector3 w)
        => new Vector2Int(Mathf.FloorToInt((w.x - origin.x) / cellSize),
                          Mathf.FloorToInt((w.y - origin.y) / cellSize));

    public Vector3 RectCenter(int minX, int minY, int w, int h)
        => new Vector3(origin.x + (minX + w * 0.5f) * cellSize,
                       origin.y + (minY + h * 0.5f) * cellSize,
                       origin.z);

    public CellType GetTerrain(int x, int y) => InBounds(x, y) ? terrain[Idx(x, y)] : CellType.Blocked;
    public void SetTerrain(int x, int y, CellType t) { if (InBounds(x, y)) terrain[Idx(x, y)] = t; }

    public int Occupant(int x, int y) => InBounds(x, y) ? occupant[Idx(x, y)] : -1;

    public bool IsWalkable(int x, int y)
        => InBounds(x, y) && terrain[Idx(x, y)] != CellType.Blocked && occupant[Idx(x, y)] < 0;

    public bool IsEmptyForBuilding(int x, int y)
        => InBounds(x, y) && terrain[Idx(x, y)] != CellType.Blocked && occupant[Idx(x, y)] < 0;

    public void Occupy(int minX, int minY, int w, int h, int id)
    {
        for (int y = minY; y < minY + h; y++)
            for (int x = minX; x < minX + w; x++)
                if (InBounds(x, y)) occupant[Idx(x, y)] = id;
    }

    public void Release(int id)
    {
        for (int i = 0; i < occupant.Length; i++)
            if (occupant[i] == id) occupant[i] = -1;
    }

    /// <summary>矩形面积是否全部为空地</summary>
    public bool AreaEmpty(int minX, int minY, int w, int h)
    {
        for (int y = minY; y < minY + h; y++)
            for (int x = minX; x < minX + w; x++)
                if (!IsEmptyForBuilding(x, y)) return false;
        return true;
    }
}
