using UnityEngine;

[DefaultExecutionOrder(-100)]
public class GridSystem : MonoBehaviour
{
    [SerializeField] private Grid tileGrid;
    [SerializeField] private float cellSize = 0.5f;
    [SerializeField] private int width = 40;
    [SerializeField] private int height = 20;
    [SerializeField] private LayerMask blockedMask;
    [SerializeField] private float blockedCheckInset = 0.02f;
    [SerializeField] private Color gizmoColor = new Color(1f, 1f, 1f, 0.25f);

    private Object[] occupants;
    private Transform cachedTransform;

    public float CellSize
    {
        get { return cellSize; }
    }

    public int Width
    {
        get { return width; }
    }

    public int Height
    {
        get { return height; }
    }

    public Vector2 Origin
    {
        get { return cachedTransform.position; }
    }

    private void Awake()
    {
        cachedTransform = transform;
        if (tileGrid != null)
        {
            cellSize = tileGrid.cellSize.x;
            cachedTransform.position = tileGrid.CellToWorld(tileGrid.WorldToCell(cachedTransform.position));
        }
        occupants = new Object[width * height];
    }

    public Vector2Int WorldToCell(Vector2 world)
    {
        Vector2 origin = cachedTransform.position;
        return new Vector2Int(Mathf.FloorToInt((world.x - origin.x) / cellSize), Mathf.FloorToInt((world.y - origin.y) / cellSize));
    }

    public Vector2 CellToWorld(Vector2Int cell)
    {
        Vector2 origin = cachedTransform.position;
        return new Vector2(origin.x + (cell.x + 0.5f) * cellSize, origin.y + (cell.y + 0.5f) * cellSize);
    }

    public Vector2Int SnapOrigin(Vector2 world, Vector2Int size)
    {
        Vector2 offset = new Vector2((size.x - 1) * 0.5f * cellSize, (size.y - 1) * 0.5f * cellSize);
        return WorldToCell(world - offset);
    }

    public Vector2 FootprintCenter(Vector2Int originCell, Vector2Int size)
    {
        Vector2 origin = cachedTransform.position;
        return new Vector2(origin.x + (originCell.x + size.x * 0.5f) * cellSize, origin.y + (originCell.y + size.y * 0.5f) * cellSize);
    }

    public bool IsInside(Vector2Int cell)
    {
        return cell.x >= 0 && cell.y >= 0 && cell.x < width && cell.y < height;
    }

    public bool IsOccupied(Vector2Int cell)
    {
        return IsInside(cell) && occupants[cell.y * width + cell.x] != null;
    }

    public Object GetOccupant(Vector2Int cell)
    {
        return IsInside(cell) ? occupants[cell.y * width + cell.x] : null;
    }

    public bool CanPlace(Vector2Int originCell, Vector2Int size)
    {
        if (size.x <= 0 || size.y <= 0)
        {
            return false;
        }

        for (int y = 0; y < size.y; y++)
        {
            int cy = originCell.y + y;
            if (cy < 0 || cy >= height)
            {
                return false;
            }
            for (int x = 0; x < size.x; x++)
            {
                int cx = originCell.x + x;
                if (cx < 0 || cx >= width || occupants[cy * width + cx] != null)
                {
                    return false;
                }
            }
        }

        if (blockedMask.value != 0)
        {
            Vector2 boxSize = new Vector2(size.x * cellSize - blockedCheckInset * 2f, size.y * cellSize - blockedCheckInset * 2f);
            if (Physics2D.OverlapBox(FootprintCenter(originCell, size), boxSize, 0f, blockedMask) != null)
            {
                return false;
            }
        }

        return true;
    }

    public bool HasSupport(Vector2Int originCell, Vector2Int size)
    {
        if (blockedMask.value == 0)
        {
            return true;
        }
        Vector2 center = FootprintCenter(originCell, size);
        Vector2 boxCenter = new Vector2(center.x, center.y - size.y * cellSize * 0.5f - cellSize * 0.25f);
        Vector2 boxSize = new Vector2(size.x * cellSize - blockedCheckInset * 2f, cellSize * 0.5f - blockedCheckInset);
        return Physics2D.OverlapBox(boxCenter, boxSize, 0f, blockedMask) != null;
    }

    public bool TryOccupy(Vector2Int originCell, Vector2Int size)
    {
        return TryOccupy(originCell, size, this);
    }

    public bool TryOccupy(Vector2Int originCell, Vector2Int size, Object occupant)
    {
        if (occupant == null || !CanPlace(originCell, size))
        {
            return false;
        }
        SetOccupied(originCell, size, occupant);
        return true;
    }

    public void Release(Vector2Int originCell, Vector2Int size)
    {
        SetOccupied(originCell, size, null);
    }

    public void ClearAll()
    {
        System.Array.Clear(occupants, 0, occupants.Length);
    }

    private void SetOccupied(Vector2Int originCell, Vector2Int size, Object value)
    {
        int minX = Mathf.Max(originCell.x, 0);
        int minY = Mathf.Max(originCell.y, 0);
        int maxX = Mathf.Min(originCell.x + size.x, width);
        int maxY = Mathf.Min(originCell.y + size.y, height);
        for (int y = minY; y < maxY; y++)
        {
            for (int x = minX; x < maxX; x++)
            {
                occupants[y * width + x] = value;
            }
        }
    }

    private void OnDrawGizmosSelected()
    {
        Vector3 origin = transform.position;
        Gizmos.color = gizmoColor;
        float w = width * cellSize;
        float h = height * cellSize;
        for (int x = 0; x <= width; x++)
        {
            float px = origin.x + x * cellSize;
            Gizmos.DrawLine(new Vector3(px, origin.y, 0f), new Vector3(px, origin.y + h, 0f));
        }
        for (int y = 0; y <= height; y++)
        {
            float py = origin.y + y * cellSize;
            Gizmos.DrawLine(new Vector3(origin.x, py, 0f), new Vector3(origin.x + w, py, 0f));
        }
    }
}
