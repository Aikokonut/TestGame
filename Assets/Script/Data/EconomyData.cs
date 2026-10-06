using UnityEngine;

[CreateAssetMenu(menuName = "Economy/Economy Data", fileName = "EconomyData")]
public class EconomyData : ScriptableObject
{
    [Header("Money")]
    [SerializeField] private int startingMoney = 10000;
    [SerializeField] private int maxMoney = 9999;

    [Header("Rewards")]
    [SerializeField] private int waveClearReward = 50;
    [SerializeField] private int heroKillReward = 2;
    [SerializeField] private int survivalReward = 25;
    [SerializeField] private int bonusReward = 30;

    [Header("Selling")]
    [SerializeField, Range(0, 100)] private int sellRefundPercent = 50;

    [Header("Multipliers")]
    [SerializeField] private float globalRewardMultiplier = 1f;
    [SerializeField] private float heroKillMultiplier = 1f;
    [SerializeField] private float waveClearMultiplier = 1f;
    [SerializeField] private float survivalMultiplier = 1f;
    [SerializeField] private float bonusMultiplier = 1f;

    public int StartingMoney
    {
        get { return startingMoney; }
    }

    public int MaxMoney
    {
        get { return maxMoney; }
    }

    public int WaveClearReward
    {
        get { return waveClearReward; }
    }

    public int HeroKillReward
    {
        get { return heroKillReward; }
    }

    public int SurvivalReward
    {
        get { return survivalReward; }
    }

    public int BonusReward
    {
        get { return bonusReward; }
    }

    public int SellRefundPercent
    {
        get { return sellRefundPercent; }
    }

    public float GlobalRewardMultiplier
    {
        get { return globalRewardMultiplier; }
    }

    public int GetBaseReward(RewardType type)
    {
        switch (type)
        {
            case RewardType.HeroKill: return heroKillReward;
            case RewardType.WaveClear: return waveClearReward;
            case RewardType.Survival: return survivalReward;
            case RewardType.Bonus: return bonusReward;
            default: return 0;
        }
    }

    public float GetMultiplier(RewardType type)
    {
        switch (type)
        {
            case RewardType.HeroKill: return heroKillMultiplier;
            case RewardType.WaveClear: return waveClearMultiplier;
            case RewardType.Survival: return survivalMultiplier;
            case RewardType.Bonus: return bonusMultiplier;
            default: return 1f;
        }
    }
}
