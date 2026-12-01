using UnityEngine;

public class GridSystem
{
    public readonly int Cols;
    public readonly int Rows;
    readonly bool[,] blocked;

    public GridSystem(int cols, int rows)
    {
        Cols = cols;
        Rows = rows;
        blocked = new bool[cols, rows];
    }

    public bool InBounds(int c, int r)
    {
        return c >= 0 && r >= 0 && c < Cols && r < Rows;
    }

    public Vector2Int WorldToCell(Vector3 p)
    {
        int c = Mathf.FloorToInt((p.x - GameDB.WorldMinX) / GameDB.CellSize);
        int r = Mathf.FloorToInt((p.y - GameDB.WorldMinY) / GameDB.CellSize);
        return new Vector2Int(c, r);
    }

    public Vector3 CellCenter(int c, int r)
    {
        return GameDB.CellCenter(c, r);
    }

    public Vector3 RectCenter(int c, int r, int w, int h)
    {
        return GameDB.RectCenter(c, r, w, h);
    }

    public bool IsFree(int c, int r, int w, int h)
    {
        for (int y = r; y < r + h; y++)
        {
            for (int x = c; x < c + w; x++)
            {
                if (x < 0 || y < 0 || x >= Cols || y >= Rows) return false;
                if (blocked[x, y]) return false;
            }
        }
        return true;
    }

    public bool IsOnSide(int c, int r, int w, int h, Faction f)
    {
        for (int y = r; y < r + h; y++)
        {
            for (int x = c; x < c + w; x++)
            {
                float cx = GameDB.WorldMinX + (x + 0.5f) * GameDB.CellSize;
                if (f == Faction.Player && cx >= 0f) return false;
                if (f == Faction.Enemy && cx < 0f) return false;
            }
        }
        return true;
    }

    public void SetBlocked(int c, int r, int w, int h, bool value)
    {
        for (int y = r; y < r + h; y++)
            for (int x = c; x < c + w; x++)
                if (x >= 0 && y >= 0 && x < Cols && y < Rows) blocked[x, y] = value;
    }

    public bool CanPlace(BuildingDef def, int c, int r, Faction f)
    {
        return IsFree(c, r, def.SizeX, def.SizeY) && IsOnSide(c, r, def.SizeX, def.SizeY, f);
    }

    public Vector2Int FindFreeSpot(BuildingDef def, Faction f, int cMin, int cMax, int rMin, int rMax, int attempts, System.Random rng)
    {
        for (int i = 0; i < attempts; i++)
        {
            int c = rng.Next(cMin, Mathf.Max(cMin + 1, cMax - def.SizeX + 1));
            int r = rng.Next(rMin, Mathf.Max(rMin + 1, rMax - def.SizeY + 1));
            if (CanPlace(def, c, r, f)) return new Vector2Int(c, r);
        }
        // 兜底：全区域扫描
        for (int r = rMin; r <= rMax - def.SizeY; r++)
            for (int c = cMin; c <= cMax - def.SizeX; c++)
                if (CanPlace(def, c, r, f)) return new Vector2Int(c, r);
        return new Vector2Int(-1, -1);
    }
}
