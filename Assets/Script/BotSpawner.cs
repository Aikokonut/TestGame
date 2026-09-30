using System;
using System.Collections;
using UnityEngine;
using Random = UnityEngine.Random;

public class BotSpawner : MonoBehaviour
{
    [SerializeField] private Bot botPrefab;
    [SerializeField] private Transform spawnPoint;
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
    private WaitForFixedUpdate waitForFixedUpdate;

    public int ActiveCount
    {
        get { return activeCount; }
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
        if (botPrefab == null || count <= 0 || bots == null)
        {
            return;
        }

        pendingSpawn += count;
        EnsureCapacity(activeCount + pendingSpawn);
        waveActive = true;
        if (spawnPerStep <= 0)
        {
            SpawnPending(pendingSpawn);
        }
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
            bots[activeCount].Activate(origin + offset, time);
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
                if (bot.IsBeyond(goalX))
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

            if (waveActive && activeCount == 0 && pendingSpawn == 0)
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
