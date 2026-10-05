using System;
using UnityEngine;

public enum RunPhase
{
    Shop,
    Build,
    Wave,
    Result
}

public class RunFlow : MonoBehaviour
{
    [SerializeField] private EconomySystem economy;
    [SerializeField] private ShopSystem shop;
    [SerializeField] private TrapInventory inventory;
    [SerializeField] private TrapUpgradeSystem upgrades;
    [SerializeField] private TrapBoard board;
    [SerializeField] private GridPlacementController placement;
    [SerializeField] private BotSpawner spawner;

    [Header("Waves")]
    [SerializeField] private int firstWaveHeroes = 20;
    [SerializeField] private int heroesAddedPerWave = 10;
    [SerializeField] private int maxEscapesForSurvival = 5;
    [SerializeField] private bool bonusOnPerfectWave = true;

    public event Action<RunPhase> PhaseChanged;

    private Action<Bot> onBotKilled;
    private Action<Bot> onBotEscaped;
    private Action onWaveCleared;
    private Action<GridPlaceable> onTrapPlaced;
    private Action<GridPlaceable> onTrapSold;
    private Action<RewardData, int> onRewardGranted;
    private RunPhase phase;
    private int waveNumber;
    private int waveSpawned;
    private int waveKills;
    private int waveEscapes;
    private int waveEarned;

    public RunPhase Phase
    {
        get { return phase; }
    }

    public int WaveNumber
    {
        get { return waveNumber; }
    }

    public int LastWaveSpawned
    {
        get { return waveSpawned; }
    }

    public int LastWaveKills
    {
        get { return waveKills; }
    }

    public int LastWaveEscapes
    {
        get { return waveEscapes; }
    }

    public int LastWaveEarned
    {
        get { return waveEarned; }
    }

    private void Awake()
    {
        onBotKilled = OnBotKilled;
        onBotEscaped = OnBotEscaped;
        onWaveCleared = OnWaveCleared;
        onTrapPlaced = OnTrapPlaced;
        onTrapSold = OnTrapSold;
        onRewardGranted = OnRewardGranted;
    }

    private void OnEnable()
    {
        spawner.BotKilled += onBotKilled;
        spawner.BotEscaped += onBotEscaped;
        spawner.WaveCleared += onWaveCleared;
        placement.Placed += onTrapPlaced;
        placement.Sold += onTrapSold;
        economy.RewardGranted += onRewardGranted;
    }

    private void OnDisable()
    {
        spawner.BotKilled -= onBotKilled;
        spawner.BotEscaped -= onBotEscaped;
        spawner.WaveCleared -= onWaveCleared;
        placement.Placed -= onTrapPlaced;
        placement.Sold -= onTrapSold;
        economy.RewardGranted -= onRewardGranted;
    }

    private void Start()
    {
        StartRun();
    }

    [ContextMenu("Debug/Restart Run")]
    public void StartRun()
    {
        placement.SetInteractable(false);
        spawner.Clear();
        board.ClearAll();
        inventory.Clear();
        upgrades.Clear();
        economy.ResetRun();
        shop.Restock();
        waveNumber = 0;
        ResetWaveStats();
        SetPhase(RunPhase.Shop);
    }

    public void EnterBuild()
    {
        if (phase != RunPhase.Shop)
        {
            return;
        }
        placement.SetInteractable(true);
        SetPhase(RunPhase.Build);
    }

    public void StartWave()
    {
        if (phase != RunPhase.Build)
        {
            return;
        }
        placement.SetInteractable(false);
        ResetWaveStats();
        waveNumber++;
        waveSpawned = Mathf.Max(0, firstWaveHeroes + heroesAddedPerWave * (waveNumber - 1));
        SetPhase(RunPhase.Wave);
        if (waveSpawned > 0)
        {
            spawner.Spawn(waveSpawned);
        }
        else
        {
            EndWave();
        }
    }

    public void NextRound()
    {
        if (phase != RunPhase.Result)
        {
            return;
        }
        shop.Restock();
        SetPhase(RunPhase.Shop);
    }

    [ContextMenu("Debug/Grant Objective Bonus")]
    public void GrantObjectiveBonus()
    {
        if (phase == RunPhase.Wave)
        {
            economy.GrantBonus(this);
        }
    }

    private void OnBotKilled(Bot bot)
    {
        if (phase != RunPhase.Wave)
        {
            return;
        }
        waveKills++;
        economy.GrantHeroKill(bot);
    }

    private void OnBotEscaped(Bot bot)
    {
        if (phase == RunPhase.Wave)
        {
            waveEscapes++;
        }
    }

    private void OnWaveCleared()
    {
        if (phase == RunPhase.Wave)
        {
            EndWave();
        }
    }

    private void OnTrapPlaced(GridPlaceable placeable)
    {
        inventory.TryConsume(placeable.Definition);
    }

    private void OnTrapSold(GridPlaceable placeable)
    {
        economy.Refund(placeable.Definition.BaseCost, this);
    }

    private void OnRewardGranted(RewardData reward, int granted)
    {
        if (phase == RunPhase.Wave)
        {
            waveEarned += granted;
        }
    }

    private void EndWave()
    {
        board.ResetForWave();
        economy.GrantWaveClear(this);
        if (waveEscapes <= maxEscapesForSurvival)
        {
            economy.GrantSurvival(this);
        }
        if (bonusOnPerfectWave && waveEscapes == 0)
        {
            economy.GrantBonus(this);
        }
        SetPhase(RunPhase.Result);
    }

    private void ResetWaveStats()
    {
        waveSpawned = 0;
        waveKills = 0;
        waveEscapes = 0;
        waveEarned = 0;
    }

    private void SetPhase(RunPhase value)
    {
        phase = value;
        if (PhaseChanged != null)
        {
            PhaseChanged(phase);
        }
    }
}
