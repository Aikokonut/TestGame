using UnityEngine;

public enum UpgradeEffectType
{
    ModifyStat,
    UnlockFeature
}

[System.Serializable]
public class UpgradeEffect
{
    [SerializeField] private UpgradeEffectType type;
    [SerializeField] private TrapFeature feature;
    [SerializeField] private TrapStat stat;
    [SerializeField] private StatModifierMode mode = StatModifierMode.Percent;
    [SerializeField] private float value;

    public UpgradeEffectType Type
    {
        get { return type; }
    }

    public TrapFeature Feature
    {
        get { return feature; }
    }

    public TrapStat Stat
    {
        get { return stat; }
    }

    public StatModifierMode Mode
    {
        get { return mode; }
    }

    public float Value
    {
        get { return value; }
    }

    public void Accumulate(TrapFeature scope, TrapStat target, ref float flat, ref float percent)
    {
        if (type != UpgradeEffectType.ModifyStat || stat != target || feature != scope)
        {
            return;
        }
        if (mode == StatModifierMode.Percent)
        {
            percent += value;
        }
        else
        {
            flat += value;
        }
    }

    public bool Unlocks(TrapFeature target)
    {
        return type == UpgradeEffectType.UnlockFeature && feature != null && feature == target;
    }

    public bool IsCompatibleWith(TrapDefinition trap)
    {
        if (trap == null)
        {
            return false;
        }
        if (feature == null)
        {
            return type == UpgradeEffectType.ModifyStat;
        }
        return trap.SupportsFeature(feature);
    }
}
