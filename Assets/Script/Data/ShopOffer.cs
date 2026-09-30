using UnityEngine;

[System.Serializable]
public class ShopOffer
{
    [SerializeField] private TrapDefinition trap;
    [SerializeField] private bool overridePrice;
    [SerializeField] private int priceOverride;
    [SerializeField] private int quantity = 5;

    public TrapDefinition Trap
    {
        get { return trap; }
    }

    public int Price
    {
        get
        {
            if (overridePrice)
            {
                return Mathf.Max(0, priceOverride);
            }
            return trap != null ? trap.BaseCost : 0;
        }
    }

    public int Quantity
    {
        get { return quantity; }
    }
}
