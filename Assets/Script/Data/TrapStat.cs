using UnityEngine;

public enum TrapStat
{
    Damage,
    Speed,
    Range,
    Radius,
    Duration,
    Cooldown,
    SpikeCount,
    AmmoCount,
    ProjectileSpeed,
    TickDamage,
    TickInterval,
    Slow,
    Chance,
    Force,
    Scale
}

public enum StatModifierMode
{
    Flat,
    Percent
}

[System.Serializable]
public struct TrapStatValue
{
    [SerializeField] private TrapStat stat;
    [SerializeField] private float value;

    public TrapStatValue(TrapStat stat, float value)
    {
        this.stat = stat;
        this.value = value;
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

[System.Serializable]
public struct TrapStatModifier
{
    [SerializeField] private TrapStat stat;
    [SerializeField] private StatModifierMode mode;
    [SerializeField] private float value;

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

    public void Accumulate(TrapStat target, ref float flat, ref float percent)
    {
        if (stat != target)
        {
            return;
        }
        if (mode == StatModifierMode.Flat)
        {
            flat += value;
        }
        else
        {
            percent += value;
        }
    }
}

public struct ShotPattern
{
    public int Count;
    public float Damage;
    public float Spread;
    public float Scale;
    public bool Pierce;
    public bool ExplodeAtEnd;
}
