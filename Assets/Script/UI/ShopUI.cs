using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class ShopUI : MonoBehaviour
{
    private static readonly string[] PhaseNames = { "SHOP", "BUILD", "WAVE", "RESULT" };

    [SerializeField] private RunFlow run;
    [SerializeField] private EconomySystem economy;
    [SerializeField] private ShopSystem shop;
    [SerializeField] private TrapInventory inventory;
    [SerializeField] private GridPlacementController placement;
    [SerializeField] private TrapDatabase database;

    [Header("Panels")]
    [SerializeField] private GameObject shopPanel;
    [SerializeField] private GameObject buildPanel;
    [SerializeField] private GameObject resultPanel;
    [SerializeField] private GameObject inventoryPanel;

    [Header("Texts")]
    [SerializeField] private Text moneyText;
    [SerializeField] private Text phaseText;
    [SerializeField] private Text resultText;

    [Header("Buttons")]
    [SerializeField] private Button buildButton;
    [SerializeField] private Button waveButton;
    [SerializeField] private Button nextButton;
    [SerializeField] private Button restartButton;
    [SerializeField] private Button restockButton;
    [SerializeField] private Button rerollButton;

    [Header("Templates")]
    [SerializeField] private ShopOfferView offerTemplate;
    [SerializeField] private Transform offerRoot;
    [SerializeField] private InventoryCardView cardTemplate;
    [SerializeField] private Transform cardRoot;

    private ShopOfferView[] offerViews;
    private InventoryCardView[] cardViews;
    private Action<int> onMoneyChanged;
    private Action onShopChanged;
    private Action onInventoryChanged;
    private Action<RunPhase> onPhaseChanged;
    private UnityAction onBuild;
    private UnityAction onWave;
    private UnityAction onNext;
    private UnityAction onRestart;
    private UnityAction onRestock;
    private UnityAction onReroll;

    private void Awake()
    {
        onRestock = RestockShop;
        onReroll = RerollShop;
        onMoneyChanged = OnMoneyChanged;
        onShopChanged = RefreshOffers;
        onInventoryChanged = RefreshCards;
        onPhaseChanged = OnPhaseChanged;
        onBuild = run.EnterBuild;
        onWave = run.StartWave;
        onNext = run.NextRound;
        onRestart = run.StartRun;

        offerTemplate.gameObject.SetActive(false);
        offerViews = new ShopOfferView[shop.OfferCount];
        for (int i = 0; i < offerViews.Length; i++)
        {
            ShopOfferView view = Instantiate(offerTemplate, offerRoot);
            view.gameObject.SetActive(true);
            view.Bind(this, i, null);
            offerViews[i] = view;
        }

        cardTemplate.gameObject.SetActive(false);
        cardViews = new InventoryCardView[database.Count];
        for (int i = 0; i < cardViews.Length; i++)
        {
            InventoryCardView view = Instantiate(cardTemplate, cardRoot);
            view.gameObject.SetActive(true);
            view.Bind(this, database.Get(i));
            cardViews[i] = view;
        }
    }

    private void OnEnable()
    {
        economy.MoneyChanged += onMoneyChanged;
        shop.Changed += onShopChanged;
        inventory.Changed += onInventoryChanged;
        run.PhaseChanged += onPhaseChanged;
        buildButton.onClick.AddListener(onBuild);
        waveButton.onClick.AddListener(onWave);
        nextButton.onClick.AddListener(onNext);
        restartButton.onClick.AddListener(onRestart);
        restockButton.onClick.AddListener(onRestock);
        rerollButton.onClick.AddListener(onReroll);
    }

    private void OnDisable()
    {
        economy.MoneyChanged -= onMoneyChanged;
        shop.Changed -= onShopChanged;
        inventory.Changed -= onInventoryChanged;
        run.PhaseChanged -= onPhaseChanged;
        buildButton.onClick.RemoveListener(onBuild);
        waveButton.onClick.RemoveListener(onWave);
        nextButton.onClick.RemoveListener(onNext);
        restartButton.onClick.RemoveListener(onRestart);
        restockButton.onClick.RemoveListener(onRestock);
        rerollButton.onClick.RemoveListener(onReroll);
    }

    public void BuyOffer(int index)
    {
        if (run.Phase == RunPhase.Shop)
        {
            shop.TryBuy(index);
        }
    }

    public void BeginCardPlacement(TrapDefinition trap)
    {
        if (run.Phase == RunPhase.Build && inventory.GetQuantity(trap) > 0)
        {
            placement.BeginPlacement(trap);
        }
    }

    public void RestockShop()
    {
        if (run.Phase == RunPhase.Shop)
        {
            shop.TryRestock();
        }
    }

    public void RerollShop()
    {
        if (run.Phase == RunPhase.Shop)
        {
            shop.TryReroll();
        }
    }

    public void SellCard(TrapDefinition trap)
    {
        if (run.Phase == RunPhase.Shop)
        {
            shop.TrySell(trap);
        }
    }

    private void OnMoneyChanged(int money)
    {
        RefreshMoney();
        RefreshOffers();
    }

    private void OnPhaseChanged(RunPhase phase)
    {
        shopPanel.SetActive(phase == RunPhase.Shop);
        buildPanel.SetActive(phase == RunPhase.Build);
        resultPanel.SetActive(phase == RunPhase.Result);
        inventoryPanel.SetActive(phase == RunPhase.Shop || phase == RunPhase.Build);
        phaseText.text = PhaseNames[(int)phase];

        if (phase == RunPhase.Result)
        {
            resultText.text = "Wave " + run.WaveNumber + " cleared\nHeroes: " + run.LastWaveSpawned + "  Killed: " + run.LastWaveKills + "  Escaped: " + run.LastWaveEscapes + "\nEarned: $" + run.LastWaveEarned;
        }

        RefreshMoney();
        RefreshOffers();
        RefreshCards();
    }

    private void RefreshMoney()
    {
        if (run.Phase != RunPhase.Wave)
        {
            moneyText.text = "$" + economy.CurrentMoney;
        }
    }

    private void RefreshOffers()
    {
        if (run.Phase != RunPhase.Shop)
        {
            return;
        }
        for (int i = 0; i < offerViews.Length; i++)
        {
            ShopOffer offer = shop.GetOffer(i);
            offerViews[i].Bind(this, i, offer.Icon);
            string description = offer.Description;
            string title = string.IsNullOrEmpty(description) ? offer.DisplayName : offer.DisplayName + "\n" + description;
            offerViews[i].Refresh(title + "\n$" + offer.Price + "  x" + shop.GetRemaining(i), shop.CanBuy(i));
        }
    }

    private void RefreshCards()
    {
        if (run.Phase != RunPhase.Shop && run.Phase != RunPhase.Build)
        {
            return;
        }
        for (int i = 0; i < cardViews.Length; i++)
        {
            TrapDefinition trap = cardViews[i].Trap;
            int quantity = inventory.GetQuantity(trap);
            bool owned = quantity > 0;
            cardViews[i].gameObject.SetActive(owned);
            if (!owned)
            {
                continue;
            }
            string name = trap != null ? trap.DisplayName : "-";
            cardViews[i].Refresh(name + "  x" + quantity, true);
        }
    }
}
