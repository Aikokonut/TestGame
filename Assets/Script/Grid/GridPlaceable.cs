using UnityEngine;

public class GridPlaceable : MonoBehaviour
{
    [SerializeField] private TrapDefinition definition;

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
        get { return definition != null ? definition.Footprint.Size : Vector2Int.one; }
    }

    public void Initialize(TrapDefinition trapDefinition, Vector2Int origin)
    {
        definition = trapDefinition;
        originCell = origin;
    }

    public void SetOrigin(Vector2Int origin)
    {
        originCell = origin;
    }

    public void ApplyUpgrades(TrapUpgradeSystem upgrades)
    {
        if (entity == null && !TryGetComponent(out entity))
        {
            entity = gameObject.AddComponent<HazardTrap>();
        }
        entity.Refresh(definition, upgrades);
    }

    public PlacedTrapData ToData()
    {
        return new PlacedTrapData(definition != null ? definition.Id : null, originCell, rotation, flip);
    }
}
