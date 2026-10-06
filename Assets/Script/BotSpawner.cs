using System;
using System.Collections;
using UnityEngine;
using Random = UnityEngine.Random;

public class BotSpawner : MonoBehaviour
{
    [SerializeField] private Bot botPrefab;
    [SerializeField] private Transform spawnPoint;
    [SerializeField, Tooltip("Gate 1, Gate 2, ... used by Level Data. Empty = Spawn Point.")] private Transform[] gates = new Transform[0];
    [SerializeField] private int botCount = 100;
    [SerializeField] private Vector2 spawnSpread = new Vector2(1.5f, 0.5f);
    [SerializeField] private int initialCapacity = 500;
    [SerializeField] private int spawnPerStep = 4;
    [SerializeField] private float despawnY = -30f;
    [SerializeField] private float goalX = 10f;
    [SerializeField] private string botLayerName = "Bot";
    [SerializeField] private Transform poolRoot;

    public event Action<Bot> BotKilled;
    public event Action<Bot> BotEscaped;
    public event Action WaveCleared;

    private Bot[] bots;
    private int activeCount;
    private int createdCount;
    private int botLayer = -1;
    private bool waveActive;
    private int pendingSpawn;
    private float pendingHealthMultiplier = 1f;
    private WaitForFixedUpdate waitForFixedUpdate;
    private readonly WaveSchedule schedule = new WaveSchedule();

    public int ActiveCount
    {
        get { return activeCount; }
    }

    public float DefaultHealth
    {
        get { return botPrefab != null ? botPrefab.MaxHealth : 1f; }
    }

    public float DefaultSpeed
    {
        get { return botPrefab != null ? botPrefab.MoveSpeed : 1f; }
    }

    private void Awake()
    {
        bots = new Bot[initialCapacity > 0 ? initialCapacity : 1];
        waitForFixedUpdate = new WaitForFixedUpdate();
        botLayer = LayerMask.NameToLayer(botLayerName);
        if (botLayer >= 0)
        {
            Physics2D.IgnoreLayerCollision(botLayer, botLayer, true);
        }
        if (poolRoot == null)
        {
            poolRoot = transform;
        }
    }

    private void OnEnable()
    {
        StartCoroutine(Run());
    }

    public void Spawn()
    {
        Spawn(botCount);
    }

    public void Spawn(int count)
    {
        Spawn(count, 1f);
    }

    public void Spawn(int count, float healthMultiplier)
    {
        if (botPrefab == null || count <= 0 || bots == null)
        {
            return;
        }

        pendingHealthMultiplier = healthMultiplier;
        pendingSpawn += count;
        EnsureCapacity(activeCount + pendingSpawn);
        waveActive = true;
        if (spawnPerStep <= 0)
        {
            SpawnPending(pendingSpawn);
        }
    }

    public void SpawnWave(WaveData wave, EnemyDatabase enemies, float healthMultiplier)
    {
        if (botPrefab == null || wave == null || bots == null)
        {
            return;
        }
        EnsureCapacity(activeCount + pendingSpawn + wave.TotalCount);
        schedule.Begin(wave, enemies, healthMultiplier, Time.fixedTime);
        waveActive = true;
    }

    public void SpawnEnemy(int gate, float health, float speed)
    {
        EnsureCapacity(activeCount + 1);
        if (activeCount == createdCount)
        {
            bots[createdCount] = CreateBot();
            createdCount++;
        }
        Vector2 offset = new Vector2(Random.Range(-spawnSpread.x, spawnSpread.x), Random.Range(-spawnSpread.y, spawnSpread.y));
        bots[activeCount].Activate(GetGatePosition(gate) + offset, Time.fixedTime, health, speed);
        activeCount++;
    }

    private Vector2 GetGatePosition(int gate)
    {
        int index = gate - 1;
        if (gates != null && index >= 0 && index < gates.Length && gates[index] != null)
        {
            return gates[index].position;
        }
        return spawnPoint != null ? (Vector2)spawnPoint.position : (Vector2)transform.position;
    }

    private void SpawnPending(int count)
    {
        Vector2 origin = spawnPoint != null ? (Vector2)spawnPoint.position : (Vector2)transform.position;
        float time = Time.fixedTime;
        pendingSpawn -= count;

        for (int i = 0; i < count; i++)
        {
            if (activeCount == createdCount)
            {
                bots[createdCount] = CreateBot();
                createdCount++;
            }

            Vector2 offset = new Vector2(Random.Range(-spawnSpread.x, spawnSpread.x), Random.Range(-spawnSpread.y, spawnSpread.y));
            bots[activeCount].Activate(origin + offset, time, DefaultHealth * pendingHealthMultiplier, DefaultSpeed);
            activeCount++;
        }
    }

    public void Clear()
    {
        for (int i = 0; i < activeCount; i++)
        {
            bots[i].Deactivate();
        }
        activeCount = 0;
        pendingSpawn = 0;
        schedule.Stop();
        waveActive = false;
    }

    private IEnumerator Run()
    {
        while (true)
        {
            yield return waitForFixedUpdate;
            if (pendingSpawn > 0)
            {
                SpawnPending(spawnPerStep > 0 ? Mathf.Min(pendingSpawn, spawnPerStep) : pendingSpawn);
            }
            float time = Time.fixedTime;
            schedule.Tick(time, this);
            for (int i = activeCount - 1; i >= 0; i--)
            {
                Bot bot = bots[i];
                if (bot.IsDead || bot.IsBelow(despawnY))
                {
                    Despawn(i);
                    if (BotKilled != null)
                    {
                        BotKilled(bot);
                    }
                    continue;
                }
                if (bot.HasEscaped || bot.IsBeyond(goalX))
                {
                    Despawn(i);
                    if (BotEscaped != null)
                    {
                        BotEscaped(bot);
                    }
                    continue;
                }
                bot.Step(time);
            }

            if (waveActive && activeCount == 0 && pendingSpawn == 0 && !schedule.IsRunning)
            {
                waveActive = false;
                if (WaveCleared != null)
                {
                    WaveCleared();
                }
            }
        }
    }

    private void Despawn(int index)
    {
        Bot bot = bots[index];
        bot.Deactivate();
        activeCount--;
        bots[index] = bots[activeCount];
        bots[activeCount] = bot;
    }

    private Bot CreateBot()
    {
        Bot bot = Instantiate(botPrefab, poolRoot);
        if (botLayer >= 0)
        {
            bot.gameObject.layer = botLayer;
        }
        return bot;
    }

    private void EnsureCapacity(int capacity)
    {
        if (capacity <= bots.Length)
        {
            return;
        }
        int size = bots.Length * 2;
        if (size < capacity)
        {
            size = capacity;
        }
        System.Array.Resize(ref bots, size);
    }
}
