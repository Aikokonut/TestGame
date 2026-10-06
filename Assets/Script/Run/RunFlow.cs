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
    [SerializeField] private Castle castle;

    [Header("Waves")]
    [SerializeField] private int firstWaveHeroes = 20;
    [SerializeField] private int heroesAddedPerWave = 10;
    [SerializeField, Tooltip("Bot count per wave. Past the end, the last value repeats. Empty = First Wave Heroes + Heroes Added Per Wave.")] private int[] waveBotCounts = new int[0];
    [SerializeField] private int maxEscapesForSurvival = 5;
    [SerializeField] private bool bonusOnPerfectWave = true;

    [Header("Levels")]
    [SerializeField] private LevelData[] levels = new LevelData[0];
    [SerializeField] private EnemyDatabase enemies;
    [SerializeField] private float waveHealthGrowth = 1.1f;
    [SerializeField] private float levelHealthGrowth = 1.1f;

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
    private int levelIndex;
    private int levelWave;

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
        if (castle != null)
        {
            castle.ResetHealth();
        }
        shop.Restock();
        waveNumber = 0;
        levelIndex = 0;
        levelWave = 0;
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
        WaveData wave = GetCurrentWave();
        if (wave != null)
        {
            waveSpawned = wave.TotalCount;
            SetPhase(RunPhase.Wave);
            if (waveSpawned > 0)
            {
                spawner.SpawnWave(wave, enemies, GetHealthMultiplier());
            }
            else
            {
                EndWave();
            }
            return;
        }
        if (waveBotCounts != null && waveBotCounts.Length > 0)
        {
            waveSpawned = Mathf.Max(0, waveBotCounts[Mathf.Min(waveNumber - 1, waveBotCounts.Length - 1)]);
        }
        else
        {
            waveSpawned = Mathf.Max(0, firstWaveHeroes + heroesAddedPerWave * (waveNumber - 1));
        }
        SetPhase(RunPhase.Wave);
        if (waveSpawned > 0)
        {
            spawner.Spawn(waveSpawned, Mathf.Pow(waveHealthGrowth, waveNumber - 1));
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
        AdvanceLevelWave();
        SetPhase(RunPhase.Result);
    }

    private LevelData GetCurrentLevel()
    {
        if (levels == null || levels.Length == 0)
        {
            return null;
        }
        return levels[Mathf.Min(levelIndex, levels.Length - 1)];
    }

    private WaveData GetCurrentWave()
    {
        LevelData level = GetCurrentLevel();
        if (level == null || level.WaveCount == 0)
        {
            return null;
        }
        return level.GetWave(Mathf.Min(levelWave, level.WaveCount - 1));
    }

    private float GetHealthMultiplier()
    {
        return Mathf.Pow(levelHealthGrowth, levelIndex) * Mathf.Pow(waveHealthGrowth, levelWave);
    }

    private void AdvanceLevelWave()
    {
        LevelData level = GetCurrentLevel();
        if (level == null)
        {
            return;
        }
        levelWave++;
        if (levelWave >= level.WaveCount)
        {
            levelIndex++;
            levelWave = 0;
        }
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
