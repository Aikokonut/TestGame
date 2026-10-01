using System;
using System.Collections.Generic;
using UnityEngine;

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

    public bool Purchase(UpgradeData upgrade)
    {
        if (upgrade == null || string.IsNullOrEmpty(upgrade.Id) || IndexOf(upgrade.Id) >= 0)
        {
            return false;
        }
        purchasedIds.Add(upgrade.Id);
        purchased.Add(upgrade);
        NotifyChanged();
        return true;
    }

    public float GetStat(TrapDefinition trap, TrapStat stat, float baseValue)
    {
        float flat = 0f;
        float percent = 0f;
        if (trap != null)
        {
            for (int i = 0; i < purchased.Count; i++)
            {
                if (purchased[i].TargetTrap == trap)
                {
                    purchased[i].Accumulate(stat, ref flat, ref percent);
                }
            }
        }
        return (baseValue + flat) * (1f + percent * 0.01f);
    }

    public bool HasFeature(TrapDefinition trap, TrapFeature feature)
    {
        if (trap == null || feature == null)
        {
            return false;
        }
        for (int i = 0; i < purchased.Count; i++)
        {
            if (purchased[i].TargetTrap == trap && purchased[i].Unlocks(feature))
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
