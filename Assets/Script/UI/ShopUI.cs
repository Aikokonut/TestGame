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
    [SerializeField] private GridPlacementController placement;

    [Header("Panels")]
    [SerializeField] private GameObject shopPanel;
    [SerializeField] private GameObject buildPanel;
    [SerializeField] private GameObject resultPanel;
    [SerializeField] private GameObject sellZonesRoot;
    [SerializeField] private UISlidePanel shopSlide;
    [SerializeField] private UISlidePanel actionBarSlide;

    [Header("Texts")]
    [SerializeField] private Text moneyText;
    [SerializeField] private Text phaseText;
    [SerializeField] private Text resultText;

    [Header("Buttons")]
    [SerializeField] private Button buildButton;
    [SerializeField] private Button waveButton;
    [SerializeField] private Button nextButton;
    [SerializeField] private Button restartButton;
    [SerializeField] private Button rerollButton;
    [SerializeField] private Button confirmButton;
    [SerializeField] private Button rotateButton;
    [SerializeField] private Button cancelButton;

    [Header("Templates")]
    [SerializeField] private ShopOfferView offerTemplate;
    [SerializeField] private Transform offerRoot;

    private ShopOfferView[] offerViews;
    private Action<int> onMoneyChanged;
    private Action onShopChanged;
    private Action<RunPhase> onPhaseChanged;
    private Action onPlacementStateChanged;
    private UnityAction onBuild;
    private UnityAction onWave;
    private UnityAction onNext;
    private UnityAction onRestart;
    private UnityAction onReroll;
    private UnityAction onConfirm;
    private UnityAction onRotate;
    private UnityAction onCancel;
    private int pendingOffer = -1;

    private void Awake()
    {
        onReroll = RerollShop;
        onMoneyChanged = OnMoneyChanged;
        onShopChanged = RefreshOffers;
        onPhaseChanged = OnPhaseChanged;
        onPlacementStateChanged = OnPlacementStateChanged;
        onBuild = StartFromShop;
        onWave = run.StartWave;
        onNext = run.NextRound;
        onRestart = run.StartRun;
        onConfirm = ConfirmPlacement;
        onRotate = placement.RotatePlacement;
        onCancel = placement.CancelPlacement;

        offerTemplate.gameObject.SetActive(false);
        offerViews = new ShopOfferView[shop.OfferCount];
        for (int i = 0; i < offerViews.Length; i++)
        {
            ShopOfferView view = Instantiate(offerTemplate, offerRoot);
            view.gameObject.SetActive(true);
            view.Bind(this, i, null);
            offerViews[i] = view;
        }
    }

    private void OnEnable()
    {
        economy.MoneyChanged += onMoneyChanged;
        shop.Changed += onShopChanged;
        run.PhaseChanged += onPhaseChanged;
        placement.StateChanged += onPlacementStateChanged;
        buildButton.onClick.AddListener(onBuild);
        waveButton.onClick.AddListener(onWave);
        nextButton.onClick.AddListener(onNext);
        restartButton.onClick.AddListener(onRestart);
        rerollButton.onClick.AddListener(onReroll);
        confirmButton.onClick.AddListener(onConfirm);
        rotateButton.onClick.AddListener(onRotate);
        cancelButton.onClick.AddListener(onCancel);
    }

    private void OnDisable()
    {
        economy.MoneyChanged -= onMoneyChanged;
        shop.Changed -= onShopChanged;
        run.PhaseChanged -= onPhaseChanged;
        placement.StateChanged -= onPlacementStateChanged;
        buildButton.onClick.RemoveListener(onBuild);
        waveButton.onClick.RemoveListener(onWave);
        nextButton.onClick.RemoveListener(onNext);
        restartButton.onClick.RemoveListener(onRestart);
        rerollButton.onClick.RemoveListener(onReroll);
        confirmButton.onClick.RemoveListener(onConfirm);
        rotateButton.onClick.RemoveListener(onRotate);
        cancelButton.onClick.RemoveListener(onCancel);
    }

    public void BuyOffer(int index)
    {
        if (run.Phase == RunPhase.Shop && shop.GetOffer(index).Type == ShopItemType.Upgrade)
        {
            shop.TryBuy(index);
        }
    }

    public void BeginOfferPlacement(int index)
    {
        if (run.Phase != RunPhase.Shop || !shop.CanBuy(index))
        {
            return;
        }
        ShopOffer offer = shop.GetOffer(index);
        if (offer.Type == ShopItemType.Trap && placement.BeginPlacement(offer.Trap))
        {
            pendingOffer = index;
        }
    }

    private void ConfirmPlacement()
    {
        if (pendingOffer < 0 || !placement.CanConfirm)
        {
            return;
        }
        if (shop.TryBuy(pendingOffer))
        {
            placement.ConfirmPlacement();
        }
    }

    private void StartFromShop()
    {
        run.EnterBuild();
        run.StartWave();
    }

    public void RerollShop()
    {
        if (run.Phase == RunPhase.Shop)
        {
            shop.TryReroll();
        }
    }

    private void OnMoneyChanged(int money)
    {
        RefreshMoney();
        RefreshOffers();
    }

    private void OnPlacementStateChanged()
    {
        bool placing = placement.IsPlacing;
        if (!placing)
        {
            pendingOffer = -1;
        }
        shopSlide.SetShown(!placing);
        actionBarSlide.SetShown(placing && !placement.IsMoving);
        confirmButton.interactable = placement.CanConfirm;
        sellZonesRoot.SetActive(placement.IsMoving);
    }

    private void OnPhaseChanged(RunPhase phase)
    {
        shopPanel.SetActive(phase == RunPhase.Shop);
        buildPanel.SetActive(phase == RunPhase.Build);
        resultPanel.SetActive(phase == RunPhase.Result);
        phaseText.text = PhaseNames[(int)phase];
        placement.SetInteractable(phase == RunPhase.Shop || phase == RunPhase.Build);

        if (phase == RunPhase.Result)
        {
            resultText.text = "Wave " + run.WaveNumber + " cleared\nHeroes: " + run.LastWaveSpawned + "  Killed: " + run.LastWaveKills + "  Escaped: " + run.LastWaveEscapes + "\nEarned: $" + run.LastWaveEarned;
        }

        RefreshMoney();
        RefreshOffers();
        OnPlacementStateChanged();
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
            offerViews[i].Refresh(BuildDescription(offer), "$" + offer.Price, shop.CanBuy(i));
        }
    }

    private static string BuildDescription(ShopOffer offer)
    {
        string text = offer.DisplayName;
        if (offer.Type == ShopItemType.Upgrade)
        {
            string description = offer.Description;
            return string.IsNullOrEmpty(description) ? text : text + "\n" + description;
        }
        TrapDefinition trap = offer.Trap;
        if (trap == null)
        {
            return text;
        }
        if (!string.IsNullOrEmpty(trap.Description))
        {
            text += "\n" + trap.Description;
        }
        float damage;
        if (trap.TryGetBaseStat(TrapStat.Damage, out damage))
        {
            text += "\nDMG: " + damage.ToString("0.##");
        }
        BrickTrap brick;
        if (trap.Prefab != null && trap.Prefab.TryGetComponent(out brick))
        {
            text += "\nHP: " + brick.MaxHits;
        }
        return text;
    }
}
