using UnityEngine;

public class GridPlaceable : MonoBehaviour
{
    [SerializeField] private TrapDefinition definition;
    [SerializeField] private bool useGroundPoint;
    [SerializeField] private Vector2 groundPoint;

    private Vector2Int originCell;
    private int rotation;
    private bool flip;
    private TrapBaseEntity entity;

    public TrapDefinition Definition
    {
        get { return definition; }
    }

    public TrapBaseEntity Entity
    {
        get { return entity; }
    }

    public Vector2Int OriginCell
    {
        get { return originCell; }
    }

    public Vector2Int Size
    {
        get
        {
            if (definition == null)
            {
                return Vector2Int.one;
            }
            Vector2Int size = definition.Footprint.Size;
            return (rotation & 1) == 1 ? new Vector2Int(size.y, size.x) : size;
        }
    }

    public int Rotation
    {
        get { return rotation; }
    }

    public bool UseGroundPoint
    {
        get { return useGroundPoint; }
    }

    public Vector2 GroundPoint
    {
        get { return groundPoint; }
    }

    public Vector2 GetPlacementOffset(Vector2Int footprintSize, float cellSize, int rotationSteps, Vector2 scale)
    {
        if (!useGroundPoint)
        {
            return Vector2.zero;
        }
        Vector3 local = new Vector3(-groundPoint.x * scale.x, -footprintSize.y * cellSize * 0.5f - groundPoint.y * scale.y, 0f);
        return Quaternion.Euler(0f, 0f, rotationSteps * 90f) * local;
    }

    public void Initialize(TrapDefinition trapDefinition, Vector2Int origin)
    {
        definition = trapDefinition;
        originCell = origin;
    }

    public void SetRotation(int value)
    {
        rotation = value & 3;
    }

    public void SetOrigin(Vector2Int origin)
    {
        originCell = origin;
    }

    public void ApplyUpgrades(TrapUpgradeSystem upgrades)
    {
        if (entity == null && !TryGetComponent(out entity))
        {
            entity = gameObject.AddComponent<StaticTrap>();
        }
        entity.Refresh(definition, upgrades);
    }

    public PlacedTrapData ToData()
    {
        return new PlacedTrapData(definition != null ? definition.Id : null, originCell, rotation, flip);
    }
}
