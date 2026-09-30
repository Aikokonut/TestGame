using System;
using UnityEngine;

public class ShopSystem : MonoBehaviour
{
    [SerializeField] private EconomySystem economy;
    [SerializeField] private TrapInventory inventory;
    [SerializeField] private ShopOffer[] offers = new ShopOffer[0];
    [SerializeField] private int restockCost;
    [SerializeField] private int slotCount = 4;
    [SerializeField] private int rerollCost = 5;

    public event Action Changed;

    private int[] remaining;
    private int[] slots;
    private int[] pool;

    public int OfferCount
    {
        get { return slotCount > 0 ? Mathf.Min(slotCount, offers.Length) : offers.Length; }
    }

    public int RestockCost
    {
        get { return restockCost; }
    }

    public int RerollCost
    {
        get { return rerollCost; }
    }

    private void Awake()
    {
        int count = OfferCount;
        remaining = new int[count];
        slots = new int[count];
        pool = new int[offers.Length];
        for (int i = 0; i < pool.Length; i++)
        {
            pool[i] = i;
        }
        FillSlots();
    }

    public ShopOffer GetOffer(int index)
    {
        return offers[slots[index]];
    }

    public int GetRemaining(int index)
    {
        return remaining[index];
    }

    public bool CanBuy(int index)
    {
        if (index < 0 || index >= slots.Length)
        {
            return false;
        }
        ShopOffer offer = offers[slots[index]];
        return offer.Trap != null && remaining[index] > 0 && economy.CanAfford(offer.Price);
    }

    public bool TryBuy(int index)
    {
        if (!CanBuy(index))
        {
            return false;
        }
        ShopOffer offer = offers[slots[index]];
        if (!economy.TrySpend(offer.Price))
        {
            return false;
        }
        remaining[index]--;
        inventory.Add(offer.Trap, 1);
        NotifyChanged();
        return true;
    }

    public bool TrySell(TrapDefinition trap)
    {
        if (trap == null || !inventory.TryConsume(trap))
        {
            return false;
        }
        economy.Refund(trap.BaseCost, this);
        NotifyChanged();
        return true;
    }

    public bool TryRestock()
    {
        if (!economy.TrySpend(Mathf.Max(0, restockCost)))
        {
            return false;
        }
        Restock();
        return true;
    }

    public bool TryReroll()
    {
        if (!economy.TrySpend(Mathf.Max(0, rerollCost)))
        {
            return false;
        }
        FillSlots();
        NotifyChanged();
        return true;
    }

    public void Restock()
    {
        for (int i = 0; i < slots.Length; i++)
        {
            remaining[i] = offers[slots[i]].Quantity;
        }
        NotifyChanged();
    }

    private void FillSlots()
    {
        for (int i = 0; i < slots.Length; i++)
        {
            int pick = UnityEngine.Random.Range(i, pool.Length);
            int temp = pool[i];
            pool[i] = pool[pick];
            pool[pick] = temp;
            slots[i] = pool[i];
            remaining[i] = offers[slots[i]].Quantity;
        }
    }

    private void NotifyChanged()
    {
        if (Changed != null)
        {
            Changed();
        }
    }
}
