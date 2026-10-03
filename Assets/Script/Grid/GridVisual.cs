using UnityEngine;

public class GridVisual : MonoBehaviour
{
    private static readonly int CenterId = Shader.PropertyToID("_Center");
    private static readonly int GridOriginId = Shader.PropertyToID("_GridOrigin");
    private static readonly int CellSizeId = Shader.PropertyToID("_CellSize");
    private static readonly int RadiusId = Shader.PropertyToID("_Radius");
    private static readonly int FadeStartId = Shader.PropertyToID("_FadeStart");
    private static readonly int FadeDurationId = Shader.PropertyToID("_FadeDuration");

    [SerializeField] private GridSystem grid;
    [SerializeField] private Material gridMaterial;
    [SerializeField] private Sprite cellSprite;
    [SerializeField] private int maxFootprintCells = 16;
    [SerializeField] private int cellSortingOrder = 50;
    [SerializeField] private Color validColor = new Color(0f, 1f, 0f, 0.45f);
    [SerializeField] private Color invalidColor = new Color(1f, 0f, 0f, 0.45f);
    [SerializeField] private float revealRadius = 3f;
    [SerializeField] private float fadeDuration = 0.35f;

    private SpriteRenderer[] cells;
    private Transform[] cellTransforms;
    private int activeCells;
    private SpriteRenderer overlay;
    private Material overlayMaterial;

    private void Awake()
    {
        float cellSize = grid.CellSize;
        Vector2 spriteSize = cellSprite.bounds.size;
        Vector3 cellScale = new Vector3(cellSize / spriteSize.x, cellSize / spriteSize.y, 1f);
        cells = new SpriteRenderer[maxFootprintCells];
        cellTransforms = new Transform[maxFootprintCells];
        for (int i = 0; i < maxFootprintCells; i++)
        {
            cells[i] = CreateRenderer("GridCell", cellSortingOrder);
            cellTransforms[i] = cells[i].transform;
            cellTransforms[i].localScale = cellScale;
        }

        Vector2 origin = grid.Origin;
        Vector2 size = new Vector2(grid.Width * cellSize, grid.Height * cellSize);
        overlay = CreateRenderer("GridOverlay", cellSortingOrder - 1);
        Transform overlayTransform = overlay.transform;
        overlayTransform.position = origin + size * 0.5f;
        overlayTransform.localScale = new Vector3(size.x / spriteSize.x, size.y / spriteSize.y, 1f);

        overlayMaterial = new Material(gridMaterial);
        overlayMaterial.SetVector(GridOriginId, origin);
        overlayMaterial.SetFloat(CellSizeId, cellSize);
        overlayMaterial.SetFloat(FadeDurationId, fadeDuration);
        overlay.sharedMaterial = overlayMaterial;
    }

    private void OnDestroy()
    {
        Destroy(overlayMaterial);
    }

    public void Show()
    {
        CancelInvoke(nameof(DisableOverlay));
        overlayMaterial.SetFloat(FadeStartId, float.MaxValue);
        overlay.enabled = true;
    }

    public void Hide()
    {
        if (overlay.enabled)
        {
            overlayMaterial.SetFloat(FadeStartId, Time.time);
            Invoke(nameof(DisableOverlay), fadeDuration);
        }
        SetActiveCells(0);
    }

    public void ShowFootprint(Vector2Int originCell, Vector2Int size, bool valid)
    {
        overlayMaterial.SetVector(CenterId, grid.FootprintCenter(originCell, size));
        overlayMaterial.SetFloat(RadiusId, (revealRadius + Mathf.Max(size.x, size.y) * 0.5f) * grid.CellSize);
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

    private SpriteRenderer CreateRenderer(string objectName, int sortingOrder)
    {
        GameObject child = new GameObject(objectName);
        child.transform.SetParent(transform, false);
        SpriteRenderer spriteRenderer = child.AddComponent<SpriteRenderer>();
        spriteRenderer.sprite = cellSprite;
        spriteRenderer.sortingOrder = sortingOrder;
        spriteRenderer.enabled = false;
        return spriteRenderer;
    }

    private void DisableOverlay()
    {
        overlay.enabled = false;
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
}
