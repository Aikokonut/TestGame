using UnityEngine;

public enum ShopItemType
{
    Trap,
    Upgrade
}

[System.Serializable]
public class ShopOffer
{
    [SerializeField] private TrapDefinition trap;
    [SerializeField] private bool overridePrice;
    [SerializeField] private int priceOverride;
    [SerializeField] private int quantity = 5;

    private ShopItemType type;
    private UpgradeData upgrade;

    public ShopOffer()
    {
    }

    public ShopOffer(UpgradeData upgrade)
    {
        type = ShopItemType.Upgrade;
        this.upgrade = upgrade;
        quantity = 1;
    }

    public ShopItemType Type
    {
        get { return type; }
    }

    public TrapDefinition Trap
    {
        get { return trap; }
    }

    public UpgradeData Upgrade
    {
        get { return upgrade; }
    }

    public string DisplayName
    {
        get
        {
            if (type == ShopItemType.Upgrade)
            {
                return upgrade != null ? upgrade.DisplayName : "-";
            }
            return trap != null ? trap.DisplayName : "-";
        }
    }

    public string Description
    {
        get
        {
            if (type == ShopItemType.Upgrade)
            {
                return upgrade != null ? upgrade.Description : null;
            }
            return trap != null ? trap.Description : null;
        }
    }

    public Sprite Icon
    {
        get
        {
            if (type == ShopItemType.Upgrade)
            {
                return upgrade != null ? upgrade.Icon : null;
            }
            return trap != null ? trap.Icon : null;
        }
    }

    public int Price
    {
        get
        {
            if (overridePrice)
            {
                return Mathf.Max(0, priceOverride);
            }
            if (type == ShopItemType.Upgrade)
            {
                return upgrade != null ? upgrade.Cost : 0;
            }
            return trap != null ? trap.BaseCost : 0;
        }
    }

    public int Quantity
    {
        get { return quantity; }
    }
}
