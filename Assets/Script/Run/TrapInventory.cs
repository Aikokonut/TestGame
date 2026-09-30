using System;
using System.Collections.Generic;
using UnityEngine;

public class TrapInventory : MonoBehaviour
{
    [SerializeField] private List<InventoryEntry> entries = new List<InventoryEntry>();

    public event Action Changed;

    public int EntryCount
    {
        get { return entries.Count; }
    }

    public InventoryEntry GetEntry(int index)
    {
        return entries[index];
    }

    public int GetQuantity(TrapDefinition trap)
    {
        if (trap == null)
        {
            return 0;
        }
        int index = IndexOf(trap.Id);
        return index >= 0 ? entries[index].Quantity : 0;
    }

    public void Add(TrapDefinition trap, int amount)
    {
        if (trap == null || amount <= 0)
        {
            return;
        }
        int index = IndexOf(trap.Id);
        if (index >= 0)
        {
            entries[index].Add(amount);
        }
        else
        {
            entries.Add(new InventoryEntry(trap.Id, amount));
        }
        NotifyChanged();
    }

    public bool TryConsume(TrapDefinition trap)
    {
        if (trap == null)
        {
            return false;
        }
        int index = IndexOf(trap.Id);
        if (index < 0 || entries[index].Quantity <= 0)
        {
            return false;
        }
        entries[index].Add(-1);
        NotifyChanged();
        return true;
    }

    public void Clear()
    {
        entries.Clear();
        NotifyChanged();
    }

    private int IndexOf(string trapId)
    {
        for (int i = 0; i < entries.Count; i++)
        {
            if (string.Equals(entries[i].TrapId, trapId, StringComparison.Ordinal))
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
