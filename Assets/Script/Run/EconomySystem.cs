using System;
using UnityEngine;

public class EconomySystem : MonoBehaviour
{
    [SerializeField] private EconomyData data;
    [SerializeField] private int currentMoney;

    [Header("Debug")]
    [SerializeField] private int debugMoney = 1000;

    public event Action<int> MoneyChanged;
    public event Action<RewardData, int> RewardGranted;

    private int lastNotifiedMoney;
    private bool initialized;

    public int CurrentMoney
    {
        get { return currentMoney; }
    }

    public EconomyData Data
    {
        get { return data; }
    }

    private void Awake()
    {
        ResetRun();
    }

    public void ResetRun()
    {
        SetMoney(data != null ? data.StartingMoney : 0);
    }

    public void SetMoney(int value)
    {
        currentMoney = Mathf.Clamp(value, 0, data != null ? data.MaxMoney : int.MaxValue);
        if (initialized && currentMoney == lastNotifiedMoney)
        {
            return;
        }
        initialized = true;
        lastNotifiedMoney = currentMoney;
        if (MoneyChanged != null)
        {
            MoneyChanged(currentMoney);
        }
    }

    public bool CanAfford(int cost)
    {
        return cost >= 0 && currentMoney >= cost;
    }

    public bool TrySpend(int cost)
    {
        if (!CanAfford(cost))
        {
            return false;
        }
        SetMoney(currentMoney - cost);
        return true;
    }

    public int Grant(RewardData reward)
    {
        if (data == null || reward.Amount <= 0)
        {
            return 0;
        }

        float scaled = reward.Amount * reward.Multiplier * data.GetMultiplier(reward.Type);
        if (reward.Type != RewardType.Refund)
        {
            scaled *= data.GlobalRewardMultiplier;
        }

        int before = currentMoney;
        SetMoney(currentMoney + Mathf.Max(0, Mathf.RoundToInt(scaled)));
        int granted = currentMoney - before;
        if (RewardGranted != null)
        {
            RewardGranted(reward, granted);
        }
        return granted;
    }

    public int GrantHeroKill(UnityEngine.Object source)
    {
        return GrantConfigured(RewardType.HeroKill, source);
    }

    public int GrantWaveClear(UnityEngine.Object source)
    {
        return GrantConfigured(RewardType.WaveClear, source);
    }

    public int GrantSurvival(UnityEngine.Object source)
    {
        return GrantConfigured(RewardType.Survival, source);
    }

    public int GrantBonus(UnityEngine.Object source)
    {
        return GrantConfigured(RewardType.Bonus, source);
    }

    public int Refund(int cost, UnityEngine.Object source)
    {
        if (data == null)
        {
            return 0;
        }
        return Grant(new RewardData(RewardType.Refund, Mathf.RoundToInt(cost * data.SellRefundPercent * 0.01f), source, 1f));
    }

    private int GrantConfigured(RewardType type, UnityEngine.Object source)
    {
        if (data == null)
        {
            return 0;
        }
        return Grant(new RewardData(type, data.GetBaseReward(type), source, 1f));
    }

    [ContextMenu("Debug/Set Money")]
    private void DebugSetMoney()
    {
        SetMoney(debugMoney);
    }

    [ContextMenu("Debug/Reset To Starting Money")]
    private void DebugResetMoney()
    {
        ResetRun();
    }

    private void OnValidate()
    {
        if (Application.isPlaying && initialized)
        {
            SetMoney(currentMoney);
        }
    }
}
