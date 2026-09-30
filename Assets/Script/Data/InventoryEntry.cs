using UnityEngine;

[System.Serializable]
public class InventoryEntry
{
    [SerializeField] private string trapId;
    [SerializeField] private int quantity;

    public InventoryEntry(string trapId, int quantity)
    {
        this.trapId = trapId;
        this.quantity = Mathf.Max(0, quantity);
    }

    public string TrapId
    {
        get { return trapId; }
    }

    public int Quantity
    {
        get { return quantity; }
    }

    public void Add(int amount)
    {
        quantity = Mathf.Max(0, quantity + amount);
    }
}
