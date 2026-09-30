using UnityEngine;

[System.Serializable]
public struct PlacedTrapData
{
    [SerializeField] private string trapId;
    [SerializeField] private Vector2Int originCell;
    [SerializeField] private int rotation;
    [SerializeField] private bool flip;

    public PlacedTrapData(string trapId, Vector2Int originCell, int rotation, bool flip)
    {
        this.trapId = trapId;
        this.originCell = originCell;
        this.rotation = rotation;
        this.flip = flip;
    }

    public string TrapId
    {
        get { return trapId; }
    }

    public Vector2Int OriginCell
    {
        get { return originCell; }
    }

    public int Rotation
    {
        get { return rotation; }
    }

    public bool Flip
    {
        get { return flip; }
    }
}
