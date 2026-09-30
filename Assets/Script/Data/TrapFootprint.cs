using UnityEngine;

[System.Serializable]
public class TrapFootprint
{
    [SerializeField] private Vector2Int size = Vector2Int.one;
    [SerializeField] private Vector2Int anchor = Vector2Int.zero;
    [SerializeField] private Vector2Int[] occupiedCells = new Vector2Int[0];

    public Vector2Int Size
    {
        get { return new Vector2Int(Mathf.Max(1, size.x), Mathf.Max(1, size.y)); }
    }

    public Vector2Int Anchor
    {
        get
        {
            Vector2Int clampedSize = Size;
            return new Vector2Int(Mathf.Clamp(anchor.x, 0, clampedSize.x - 1), Mathf.Clamp(anchor.y, 0, clampedSize.y - 1));
        }
    }

    public Vector2Int[] OccupiedCells
    {
        get { return occupiedCells; }
    }

    public bool IsRectangular
    {
        get { return occupiedCells == null || occupiedCells.Length == 0; }
    }
}
