using UnityEngine;

public enum UpgradeTargetMode
{
    OneTrap,
    TrapsWithTag,
    TrapCategory,
    AllTraps
}

[CreateAssetMenu(menuName = "Traps/Upgrade", fileName = "Upgrade")]
public class UpgradeData : ScriptableObject
{
    [SerializeField] private string id;
    [SerializeField] private string displayName;
    [SerializeField, TextArea] private string description;
    [SerializeField] private Sprite icon;
    [SerializeField] private int cost = 10;

    [SerializeField] private UpgradeTargetMode targetMode;
    [SerializeField] private TrapDefinition targetTrap;
    [SerializeField] private string targetTag;
    [SerializeField] private TrapCategory targetCategory;

    [SerializeField] private UpgradeData[] requires = new UpgradeData[0];
    [SerializeField] private UpgradeBranch branch;
    [SerializeField] private bool isBranchRoot;
    [SerializeField] private UpgradeData[] excludes = new UpgradeData[0];

    [SerializeField] private UpgradeEffect[] effects = new UpgradeEffect[0];

    [System.NonSerialized] private string cachedDescription;

    public string Id
    {
        get { return id; }
    }

    public string DisplayName
    {
        get { return string.IsNullOrEmpty(displayName) ? name : displayName; }
    }

    public string DescriptionTemplate
    {
        get { return description; }
    }

    public string Description
    {
        get
        {
            if (cachedDescription == null)
            {
                cachedDescription = UpgradeText.Format(this);
            }
            return cachedDescription;
        }
    }

    public Sprite Icon
    {
        get { return icon; }
    }

    public int Cost
    {
        get { return Mathf.Max(0, cost); }
    }

    public UpgradeTargetMode TargetMode
    {
        get { return targetMode; }
    }

    public TrapDefinition TargetTrap
    {
        get { return targetTrap; }
    }

    public string TargetTag
    {
        get { return targetTag; }
    }

    public TrapCategory TargetCategory
    {
        get { return targetCategory; }
    }

    public int RequirementCount
    {
        get { return requires.Length; }
    }

    public UpgradeData GetRequirement(int index)
    {
        return requires[index];
    }

    public UpgradeBranch Branch
    {
        get { return branch; }
    }

    public bool IsBranchRoot
    {
        get { return branch != null && isBranchRoot; }
    }

    public int ExcludeCount
    {
        get { return excludes.Length; }
    }

    public UpgradeData GetExclude(int index)
    {
        return excludes[index];
    }

    public int EffectCount
    {
        get { return effects.Length; }
    }

    public UpgradeEffect GetEffect(int index)
    {
        return effects[index];
    }

    public bool Targets(TrapDefinition trap)
    {
        if (trap == null)
        {
            return false;
        }
        switch (targetMode)
        {
            case UpgradeTargetMode.OneTrap:
                return trap == targetTrap;
            case UpgradeTargetMode.TrapsWithTag:
                return trap.HasTag(targetTag);
            case UpgradeTargetMode.TrapCategory:
                return trap.Category == targetCategory;
            default:
                return true;
        }
    }

    public bool AppliesTo(TrapDefinition trap)
    {
        if (!Targets(trap))
        {
            return false;
        }
        for (int i = 0; i < effects.Length; i++)
        {
            if (effects[i] != null && effects[i].IsCompatibleWith(trap))
            {
                return true;
            }
        }
        return false;
    }

    public bool SharesTargetWith(UpgradeData other)
    {
        if (other == null)
        {
            return false;
        }
        if (targetMode == UpgradeTargetMode.AllTraps || other.targetMode == UpgradeTargetMode.AllTraps)
        {
            return true;
        }
        if (targetMode == other.targetMode)
        {
            switch (targetMode)
            {
                case UpgradeTargetMode.OneTrap:
                    return targetTrap != null && targetTrap == other.targetTrap;
                case UpgradeTargetMode.TrapsWithTag:
                    return !string.IsNullOrEmpty(targetTag) && string.Equals(targetTag, other.targetTag, System.StringComparison.OrdinalIgnoreCase);
                default:
                    return targetCategory == other.targetCategory;
            }
        }
        if (targetMode == UpgradeTargetMode.OneTrap)
        {
            return other.Targets(targetTrap);
        }
        if (other.targetMode == UpgradeTargetMode.OneTrap)
        {
            return Targets(other.targetTrap);
        }
        return false;
    }

    public bool Excludes(UpgradeData other)
    {
        for (int i = 0; i < excludes.Length; i++)
        {
            if (excludes[i] != null && excludes[i] == other)
            {
                return true;
            }
        }
        return false;
    }

    public void Accumulate(TrapFeature scope, TrapStat stat, ref float flat, ref float percent)
    {
        for (int i = 0; i < effects.Length; i++)
        {
            if (effects[i] != null)
            {
                effects[i].Accumulate(scope, stat, ref flat, ref percent);
            }
        }
    }

    public bool Unlocks(TrapFeature feature)
    {
        for (int i = 0; i < effects.Length; i++)
        {
            if (effects[i] != null && effects[i].Unlocks(feature))
            {
                return true;
            }
        }
        return false;
    }

    private void OnValidate()
    {
        cachedDescription = null;
    }
}
