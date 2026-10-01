using UnityEngine;

public enum UpgradeEffectType
{
    ModifyStat,
    UnlockFeature
}

public enum TrapStat
{
    Damage,
    Speed,
    Count
}

public enum StatModifierMode
{
    Flat,
    Percent
}

[System.Serializable]
public class UpgradeEffect
{
    [SerializeField] private UpgradeEffectType type;
    [SerializeField] private TrapStat stat;
    [SerializeField] private StatModifierMode mode;
    [SerializeField] private float value;
    [SerializeField] private TrapFeature feature;

    public UpgradeEffectType Type
    {
        get { return type; }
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

    public TrapFeature Feature
    {
        get { return feature; }
    }

    public void Accumulate(TrapStat target, ref float flat, ref float percent)
    {
        if (type != UpgradeEffectType.ModifyStat || stat != target)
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
}
