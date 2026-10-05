using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class ShopOfferView : MonoBehaviour, IPointerDownHandler
{
    [SerializeField] private Button button;
    [SerializeField] private Text label;
    [SerializeField] private Text priceText;
    [SerializeField] private Image icon;

    private ShopUI owner;
    private int index;
    private UnityAction onClick;

    public void Bind(ShopUI shopUI, int offerIndex, Sprite sprite)
    {
        owner = shopUI;
        index = offerIndex;
        if (onClick == null)
        {
            onClick = OnClicked;
            button.onClick.AddListener(onClick);
        }
        if (icon != null)
        {
            icon.sprite = sprite;
            icon.enabled = sprite != null;
        }
    }

    public void Refresh(string text, string price, bool interactable)
    {
        label.text = text;
        if (priceText != null)
        {
            priceText.text = price;
        }
        button.interactable = interactable;
    }

    private void OnClicked()
    {
        owner.BuyOffer(index);
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (owner != null && eventData.button == PointerEventData.InputButton.Left)
        {
            owner.BeginOfferPlacement(index);
        }
    }
}
