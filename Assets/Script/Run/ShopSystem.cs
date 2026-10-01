using System;
using UnityEngine;

public class ShopSystem : MonoBehaviour
{
    [SerializeField] private EconomySystem economy;
    [SerializeField] private TrapInventory inventory;
    [SerializeField] private TrapUpgradeSystem upgrades;
    [SerializeField] private UpgradeDatabase upgradeDatabase;
    [SerializeField] private ShopOffer[] offers = new ShopOffer[0];
    [SerializeField] private int restockCost;
    [SerializeField] private int slotCount = 4;
    [SerializeField] private int rerollCost = 5;

    public event Action Changed;

    private ShopOffer[] activeOffers;
    private int[] remaining;
    private int[] slots;
    private int[] pool;

    public int OfferCount
    {
        get
        {
            EnsureOffers();
            return slotCount > 0 ? Mathf.Min(slotCount, activeOffers.Length) : activeOffers.Length;
        }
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
        pool = new int[activeOffers.Length];
        FillSlots();
    }

    private void EnsureOffers()
    {
        if (activeOffers != null)
        {
            return;
        }
        int total = upgradeDatabase != null ? upgradeDatabase.Count : 0;
        UpgradeData[] eligible = new UpgradeData[total];
        int eligibleCount = 0;
        for (int i = 0; i < total; i++)
        {
            UpgradeData upgrade = upgradeDatabase.Get(i);
            if (IsLevelUpgrade(upgrade) && !ContainsUpgrade(eligible, eligibleCount, upgrade))
            {
                eligible[eligibleCount++] = upgrade;
            }
        }
        activeOffers = new ShopOffer[offers.Length + eligibleCount];
        for (int i = 0; i < offers.Length; i++)
        {
            activeOffers[i] = offers[i];
        }
        for (int i = 0; i < eligibleCount; i++)
        {
            activeOffers[offers.Length + i] = new ShopOffer(eligible[i]);
        }
    }

    private bool IsLevelUpgrade(UpgradeData upgrade)
    {
        if (upgrade == null || upgrade.TargetTrap == null || string.IsNullOrEmpty(upgrade.Id))
        {
            return false;
        }
        for (int i = 0; i < offers.Length; i++)
        {
            if (offers[i] != null && offers[i].Trap == upgrade.TargetTrap)
            {
                return true;
            }
        }
        return false;
    }

    private static bool ContainsUpgrade(UpgradeData[] list, int count, UpgradeData upgrade)
    {
        for (int i = 0; i < count; i++)
        {
            if (list[i] == upgrade || string.Equals(list[i].Id, upgrade.Id, StringComparison.Ordinal))
            {
                return true;
            }
        }
        return false;
    }

    public ShopOffer GetOffer(int index)
    {
        return activeOffers[slots[index]];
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
        ShopOffer offer = activeOffers[slots[index]];
        return IsAvailable(offer) && remaining[index] > 0 && economy.CanAfford(offer.Price);
    }

    private bool IsAvailable(ShopOffer offer)
    {
        if (offer.Type == ShopItemType.Upgrade)
        {
            return offer.Upgrade != null && !upgrades.Has(offer.Upgrade);
        }
        return offer.Trap != null;
    }

    public bool TryBuy(int index)
    {
        if (!CanBuy(index))
        {
            return false;
        }
        ShopOffer offer = activeOffers[slots[index]];
        if (!economy.TrySpend(offer.Price))
        {
            return false;
        }
        remaining[index]--;
        if (offer.Type == ShopItemType.Upgrade)
        {
            upgrades.Purchase(offer.Upgrade);
        }
        else
        {
            inventory.Add(offer.Trap, 1);
        }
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
            remaining[i] = activeOffers[slots[i]].Quantity;
        }
        NotifyChanged();
    }

    private void FillSlots()
    {
        int available = 0;
        int unavailable = pool.Length;
        for (int i = 0; i < activeOffers.Length; i++)
        {
            if (IsAvailable(activeOffers[i]))
            {
                pool[available++] = i;
            }
            else
            {
                pool[--unavailable] = i;
            }
        }
        for (int i = 0; i < slots.Length; i++)
        {
            int pick = UnityEngine.Random.Range(i, i < available ? available : pool.Length);
            int temp = pool[i];
            pool[i] = pool[pick];
            pool[pick] = temp;
            slots[i] = pool[i];
            remaining[i] = activeOffers[slots[i]].Quantity;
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
