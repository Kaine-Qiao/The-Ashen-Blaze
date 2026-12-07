using UnityEngine;

/// <summary>在背景墙前面画网格线（XY 平面）。</summary>
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class GridRenderer : MonoBehaviour
{
    public GridMap map;
    [Tooltip("线条比墙面略微靠前，避免 z-fighting")]
    public float lineOffset = 0.02f;
    public Color lineColor = new Color(1f, 1f, 1f, 0.16f);
    public Color axisColor = new Color(1f, 0.75f, 0.35f, 0.45f);

    void Start()
    {
        Rebuild();
    }

    /// <summary>让场景里所有网格线按当前 GridMap 重画（换关卡地图尺寸时调用）</summary>
    public static void RebuildAll()
    {
        var all = Object.FindObjectsOfType<GridRenderer>(true);
        for (int i = 0; i < all.Length; i++)
        {
            all[i].map = GridMap.I;
            all[i].Rebuild();
        }
    }

    public void Rebuild()
    {
        if (map == null) map = GridMap.I;
        if (map == null) { enabled = false; return; }

        float z = map.origin.z - lineOffset;
        int w = map.Width + 1, h = map.Height + 1;
        var verts = new Vector3[(w + h) * 2];
        var colors = new Color[verts.Length];
        var indices = new int[verts.Length];
        int v = 0, i = 0, midX = map.Width / 2;

        float x0 = map.origin.x, y0 = map.origin.y;
        float x1 = x0 + map.Width * map.CellSize;
        float y1 = y0 + map.Height * map.CellSize;

        // 竖线
        for (int x = 0; x < w; x++)
        {
            float wx = x0 + x * map.CellSize;
            verts[v] = new Vector3(wx, y0, z);
            verts[v + 1] = new Vector3(wx, y1, z);
            Color c = (x == midX) ? axisColor : lineColor;
            colors[v] = c; colors[v + 1] = c;
            indices[i] = v; indices[i + 1] = v + 1;
            v += 2; i += 2;
        }
        // 横线
        for (int y = 0; y < h; y++)
        {
            float wy = y0 + y * map.CellSize;
            verts[v] = new Vector3(x0, wy, z);
            verts[v + 1] = new Vector3(x1, wy, z);
            colors[v] = lineColor; colors[v + 1] = lineColor;
            indices[i] = v; indices[i + 1] = v + 1;
            v += 2; i += 2;
        }

        var mesh = new Mesh { name = "GridMesh" };
        mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        mesh.SetVertices(verts);
        mesh.SetColors(colors);
        mesh.SetIndices(indices, MeshTopology.Lines, 0);
        mesh.RecalculateBounds();

        var mf = GetComponent<MeshFilter>();
        if (mf.sharedMesh != null) Object.Destroy(mf.sharedMesh);
        mf.mesh = mesh;

        var shader = Shader.Find("Sprites/Default");
        if (shader == null) shader = Shader.Find("Unlit/Color");
        GetComponent<MeshRenderer>().sharedMaterial = new Material(shader);
    }
}
