using UnityEngine;

public enum RewardType
{
    HeroKill,
    WaveClear,
    Survival,
    Bonus,
    Refund
}

[System.Serializable]
public struct RewardData
{
    [SerializeField] private RewardType type;
    [SerializeField] private int amount;
    [SerializeField] private Object source;
    [SerializeField] private float multiplier;

    public RewardData(RewardType type, int amount, Object source, float multiplier)
    {
        this.type = type;
        this.amount = amount;
        this.source = source;
        this.multiplier = multiplier;
    }

    public RewardType Type
    {
        get { return type; }
    }

    public int Amount
    {
        get { return amount; }
    }

    public Object Source
    {
        get { return source; }
    }

    public float Multiplier
    {
        get { return multiplier > 0f ? multiplier : 1f; }
    }
}
