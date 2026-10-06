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

[System.Serializable]
public struct TrapFeatureStatValue
{
    [SerializeField] private TrapFeature feature;
    [SerializeField] private TrapStat stat;
    [SerializeField] private float value;

    public TrapFeature Feature
    {
        get { return feature; }
    }

    public TrapStat Stat
    {
        get { return stat; }
    }

    public float Value
    {
        get { return value; }
    }
}

[CreateAssetMenu(menuName = "Traps/Trap Definition", fileName = "TrapDefinition")]
public class TrapDefinition : ScriptableObject
{
    [SerializeField] private string id;
    [SerializeField] private string displayName;
    [SerializeField, TextArea] private string description;
    [SerializeField] private Sprite icon;
    [SerializeField] private GameObject prefab;
    [SerializeField] private int baseCost = 10;
    [SerializeField] private TrapFootprint footprint = new TrapFootprint();
    [SerializeField] private TrapPlacementRules placementRules;
    [SerializeField] private bool canRotate;
    [SerializeField] private bool canFlip;
    [SerializeField] private TrapCategory category;
    [SerializeField] private string[] tags = new string[0];
    [SerializeField] private TrapStatValue[] baseStats = new TrapStatValue[0];
    [SerializeField] private TrapFeature[] features = new TrapFeature[0];
    [SerializeField] private TrapFeatureStatValue[] featureStats = new TrapFeatureStatValue[0];

    public string Id
    {
        get { return id; }
    }

    public string DisplayName
    {
        get { return displayName; }
    }

    public string Description
    {
        get { return description; }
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

    public int BaseStatCount
    {
        get { return baseStats != null ? baseStats.Length : 0; }
    }

    public TrapStatValue GetBaseStatAt(int index)
    {
        return baseStats[index];
    }

    public bool TryGetBaseStat(TrapStat stat, out float value)
    {
        int count = BaseStatCount;
        for (int i = 0; i < count; i++)
        {
            if (baseStats[i].Stat == stat)
            {
                value = baseStats[i].Value;
                return true;
            }
        }
        value = 0f;
        return false;
    }

    public bool HasStat(TrapStat stat)
    {
        float value;
        return TryGetBaseStat(stat, out value);
    }

    public int FeatureCount
    {
        get { return features != null ? features.Length : 0; }
    }

    public TrapFeature GetFeature(int index)
    {
        return features[index];
    }

    public bool TryGetFeatureStat(TrapFeature feature, TrapStat stat, out float value)
    {
        int count = featureStats != null ? featureStats.Length : 0;
        for (int i = 0; i < count; i++)
        {
            if (featureStats[i].Feature == feature && featureStats[i].Stat == stat)
            {
                value = featureStats[i].Value;
                return true;
            }
        }
        value = 0f;
        return false;
    }

    public bool SupportsFeature(TrapFeature feature)
    {
        if (feature == null)
        {
            return false;
        }
        int count = FeatureCount;
        for (int i = 0; i < count; i++)
        {
            if (features[i] == feature)
            {
                return true;
            }
        }
        return false;
    }

    public bool HasTag(string tag)
    {
        if (string.IsNullOrEmpty(tag) || tags == null)
        {
            return false;
        }
        for (int i = 0; i < tags.Length; i++)
        {
            if (string.Equals(tags[i], tag, System.StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }
        return false;
    }
}
