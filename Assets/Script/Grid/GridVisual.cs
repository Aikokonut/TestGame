using UnityEngine;

public class GridVisual : MonoBehaviour
{
    [SerializeField] private GridSystem grid;
    [SerializeField] private LineRenderer gridLines;
    [SerializeField] private Sprite cellSprite;
    [SerializeField] private int maxFootprintCells = 16;
    [SerializeField] private int cellSortingOrder = 50;
    [SerializeField] private Color validColor = new Color(0f, 1f, 0f, 0.45f);
    [SerializeField] private Color invalidColor = new Color(1f, 0f, 0f, 0.45f);

    private SpriteRenderer[] cells;
    private Transform[] cellTransforms;
    private int activeCells;

    private void Awake()
    {
        cells = new SpriteRenderer[maxFootprintCells];
        cellTransforms = new Transform[maxFootprintCells];
        float scale = 1f;
        if (cellSprite != null && cellSprite.bounds.size.x > 0f)
        {
            scale = grid.CellSize / cellSprite.bounds.size.x;
        }

        for (int i = 0; i < maxFootprintCells; i++)
        {
            GameObject cell = new GameObject("GridCell");
            Transform cellTransform = cell.transform;
            cellTransform.SetParent(transform, false);
            cellTransform.localScale = new Vector3(scale, scale, 1f);
            SpriteRenderer spriteRenderer = cell.AddComponent<SpriteRenderer>();
            spriteRenderer.sprite = cellSprite;
            spriteRenderer.sortingOrder = cellSortingOrder;
            spriteRenderer.enabled = false;
            cells[i] = spriteRenderer;
            cellTransforms[i] = cellTransform;
        }
    }

    private void Start()
    {
        BuildGridLines();
        Hide();
    }

    public void Show()
    {
        if (gridLines != null)
        {
            gridLines.enabled = true;
        }
    }

    public void Hide()
    {
        if (gridLines != null)
        {
            gridLines.enabled = false;
        }
        SetActiveCells(0);
    }

    public void ShowFootprint(Vector2Int originCell, Vector2Int size, bool valid)
    {
        Color color = valid ? validColor : invalidColor;
        int index = 0;
        for (int y = 0; y < size.y && index < maxFootprintCells; y++)
        {
            for (int x = 0; x < size.x && index < maxFootprintCells; x++)
            {
                cellTransforms[index].position = grid.CellToWorld(new Vector2Int(originCell.x + x, originCell.y + y));
                cells[index].color = color;
                index++;
            }
        }
        SetActiveCells(index);
    }

    private void SetActiveCells(int count)
    {
        for (int i = count; i < activeCells; i++)
        {
            cells[i].enabled = false;
        }
        for (int i = activeCells; i < count; i++)
        {
            cells[i].enabled = true;
        }
        activeCells = count;
    }

    private void BuildGridLines()
    {
        if (gridLines == null)
        {
            return;
        }

        int columns = grid.Width;
        int rows = grid.Height;
        float cellSize = grid.CellSize;
        Vector2 origin = grid.Origin;
        float right = origin.x + columns * cellSize;
        float top = origin.y + rows * cellSize;
        Vector3[] points = new Vector3[(rows + 1) * 2 + (columns + 1) * 2];
        int p = 0;

        for (int y = 0; y <= rows; y++)
        {
            float py = origin.y + y * cellSize;
            bool leftToRight = (y & 1) == 0;
            points[p++] = new Vector3(leftToRight ? origin.x : right, py, 0f);
            points[p++] = new Vector3(leftToRight ? right : origin.x, py, 0f);
        }

        bool startRight = (rows & 1) == 0;
        for (int i = 0; i <= columns; i++)
        {
            int x = startRight ? columns - i : i;
            float px = origin.x + x * cellSize;
            bool topToBottom = (i & 1) == 0;
            points[p++] = new Vector3(px, topToBottom ? top : origin.y, 0f);
            points[p++] = new Vector3(px, topToBottom ? origin.y : top, 0f);
        }

        gridLines.useWorldSpace = true;
        gridLines.positionCount = points.Length;
        gridLines.SetPositions(points);
    }
}
