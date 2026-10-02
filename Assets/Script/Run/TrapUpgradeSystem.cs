using System;
using System.Collections.Generic;
using UnityEngine;

public enum UpgradeStatus
{
    Available,
    Owned,
    MissingRequirement,
    NeedsBranchRoot,
    BranchLocked,
    Excluded,
    Invalid
}

public class TrapUpgradeSystem : MonoBehaviour
{
    [SerializeField] private UpgradeDatabase database;
    [SerializeField] private List<string> purchasedIds = new List<string>();

    private readonly List<UpgradeData> purchased = new List<UpgradeData>(16);

    public event Action Changed;

    public int Count
    {
        get { return purchased.Count; }
    }

    private void Awake()
    {
        Rebuild();
    }

    public UpgradeData Get(int index)
    {
        return purchased[index];
    }

    public bool Has(UpgradeData upgrade)
    {
        return upgrade != null && IndexOf(upgrade.Id) >= 0;
    }

    public UpgradeStatus GetStatus(UpgradeData upgrade)
    {
        if (upgrade == null || string.IsNullOrEmpty(upgrade.Id))
        {
            return UpgradeStatus.Invalid;
        }
        if (Has(upgrade))
        {
            return UpgradeStatus.Owned;
        }
        for (int i = 0; i < upgrade.RequirementCount; i++)
        {
            UpgradeData requirement = upgrade.GetRequirement(i);
            if (requirement != null && !Has(requirement))
            {
                return UpgradeStatus.MissingRequirement;
            }
        }
        for (int i = 0; i < purchased.Count; i++)
        {
            if (upgrade.Excludes(purchased[i]) || purchased[i].Excludes(upgrade))
            {
                return UpgradeStatus.Excluded;
            }
        }
        return GetBranchStatus(upgrade);
    }

    public bool CanPurchase(UpgradeData upgrade)
    {
        return GetStatus(upgrade) == UpgradeStatus.Available;
    }

    public bool Purchase(UpgradeData upgrade)
    {
        if (!CanPurchase(upgrade))
        {
            return false;
        }
        purchasedIds.Add(upgrade.Id);
        purchased.Add(upgrade);
        NotifyChanged();
        return true;
    }

    public UpgradeBranch GetChosenBranch(TrapDefinition trap)
    {
        for (int i = 0; i < purchased.Count; i++)
        {
            UpgradeData upgrade = purchased[i];
            if (upgrade.IsBranchRoot && upgrade.Targets(trap))
            {
                return upgrade.Branch;
            }
        }
        return null;
    }

    public float GetStat(TrapDefinition trap, TrapFeature feature, TrapStat stat, float baseValue)
    {
        float flat = 0f;
        float percent = 0f;
        if (trap != null)
        {
            for (int i = 0; i < purchased.Count; i++)
            {
                if (purchased[i].Targets(trap))
                {
                    purchased[i].Accumulate(feature, stat, ref flat, ref percent);
                }
            }
        }
        return (baseValue + flat) * (1f + percent * 0.01f);
    }

    public bool HasFeature(TrapDefinition trap, TrapFeature feature)
    {
        if (trap == null || !trap.SupportsFeature(feature))
        {
            return false;
        }
        for (int i = 0; i < purchased.Count; i++)
        {
            if (purchased[i].Targets(trap) && purchased[i].Unlocks(feature))
            {
                return true;
            }
        }
        return false;
    }

    public void CollectData(List<string> results)
    {
        results.Clear();
        for (int i = 0; i < purchasedIds.Count; i++)
        {
            results.Add(purchasedIds[i]);
        }
    }

    public int Restore(List<string> ids)
    {
        purchasedIds.Clear();
        for (int i = 0; i < ids.Count; i++)
        {
            string id = ids[i];
            if (!string.IsNullOrEmpty(id) && IndexOf(id) < 0)
            {
                purchasedIds.Add(id);
            }
        }
        Rebuild();
        NotifyChanged();
        return purchased.Count;
    }

    public void Clear()
    {
        if (purchasedIds.Count == 0 && purchased.Count == 0)
        {
            return;
        }
        purchasedIds.Clear();
        purchased.Clear();
        NotifyChanged();
    }

    private UpgradeStatus GetBranchStatus(UpgradeData upgrade)
    {
        UpgradeBranch branch = upgrade.Branch;
        if (branch == null)
        {
            return UpgradeStatus.Available;
        }
        bool insideBranch = false;
        for (int i = 0; i < purchased.Count; i++)
        {
            UpgradeData owned = purchased[i];
            if (!owned.IsBranchRoot || !owned.SharesTargetWith(upgrade))
            {
                continue;
            }
            if (owned.Branch != branch)
            {
                return UpgradeStatus.BranchLocked;
            }
            insideBranch = true;
        }
        return insideBranch || upgrade.IsBranchRoot ? UpgradeStatus.Available : UpgradeStatus.NeedsBranchRoot;
    }

    private void Rebuild()
    {
        purchased.Clear();
        if (database == null)
        {
            return;
        }
        for (int i = 0; i < purchasedIds.Count; i++)
        {
            UpgradeData upgrade = database.Find(purchasedIds[i]);
            if (upgrade != null)
            {
                purchased.Add(upgrade);
            }
        }
    }

    private int IndexOf(string id)
    {
        for (int i = 0; i < purchasedIds.Count; i++)
        {
            if (string.Equals(purchasedIds[i], id, StringComparison.Ordinal))
            {
                return i;
            }
        }
        return -1;
    }

    private void NotifyChanged()
    {
        if (Changed != null)
        {
            Changed();
        }
    }
}
