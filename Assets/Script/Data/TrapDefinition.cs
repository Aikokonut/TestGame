using UnityEngine;

public enum TrapCategory
{
    Damage,
    Control,
    Utility
}

[System.Serializable]
public struct TrapPlacementRules
{
    [SerializeField] private bool requireSupport;

    public bool RequireSupport
    {
        get { return requireSupport; }
    }
}

[CreateAssetMenu(menuName = "Traps/Trap Definition", fileName = "TrapDefinition")]
public class TrapDefinition : ScriptableObject
{
    [SerializeField] private string id;
    [SerializeField] private string displayName;
    [SerializeField] private Sprite icon;
    [SerializeField] private GameObject prefab;
    [SerializeField] private int baseCost = 10;
    [SerializeField] private TrapFootprint footprint = new TrapFootprint();
    [SerializeField] private TrapPlacementRules placementRules;
    [SerializeField] private bool canRotate;
    [SerializeField] private bool canFlip;
    [SerializeField] private TrapCategory category;
    [SerializeField] private string[] tags = new string[0];

    public string Id
    {
        get { return id; }
    }

    public string DisplayName
    {
        get { return displayName; }
    }

    public Sprite Icon
    {
        get { return icon; }
    }

    public GameObject Prefab
    {
        get { return prefab; }
    }

    public int BaseCost
    {
        get { return baseCost; }
    }

    public TrapFootprint Footprint
    {
        get { return footprint; }
    }

    public TrapPlacementRules PlacementRules
    {
        get { return placementRules; }
    }

    public bool CanRotate
    {
        get { return canRotate; }
    }

    public bool CanFlip
    {
        get { return canFlip; }
    }

    public TrapCategory Category
    {
        get { return category; }
    }

    public string[] Tags
    {
        get { return tags; }
    }
}
