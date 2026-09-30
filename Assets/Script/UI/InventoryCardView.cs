using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class InventoryCardView : MonoBehaviour, IPointerDownHandler
{
    [SerializeField] private Text label;
    [SerializeField] private Image icon;
    [SerializeField] private Graphic background;
    [SerializeField] private Color availableColor = new Color(0.2f, 0.25f, 0.3f, 0.9f);
    [SerializeField] private Color emptyColor = new Color(0.2f, 0.2f, 0.2f, 0.4f);

    private ShopUI owner;
    private TrapDefinition trap;

    public TrapDefinition Trap
    {
        get { return trap; }
    }

    public void Bind(ShopUI shopUI, TrapDefinition definition)
    {
        owner = shopUI;
        trap = definition;
        if (icon != null)
        {
            icon.sprite = definition != null ? definition.Icon : null;
            icon.enabled = icon.sprite != null;
        }
    }

    public void Refresh(string text, bool available)
    {
        label.text = text;
        if (background != null)
        {
            background.color = available ? availableColor : emptyColor;
        }
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (owner == null || trap == null)
        {
            return;
        }
        if (eventData.button == PointerEventData.InputButton.Left)
        {
            owner.BeginCardPlacement(trap);
        }
        else if (eventData.button == PointerEventData.InputButton.Right)
        {
            owner.SellCard(trap);
        }
    }
}
