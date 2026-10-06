using UnityEngine;

public class WaveSchedule
{
    private WaveData wave;
    private EnemyDatabase enemies;
    private float healthMultiplier = 1f;
    private int smallIndex;
    private float smallStartTime;
    private int[] spawned = new int[4];
    private float[] nextTimes = new float[4];
    private bool running;

    public bool IsRunning
    {
        get { return running; }
    }

    public void Begin(WaveData value, EnemyDatabase database, float multiplier, float time)
    {
        wave = value;
        enemies = database;
        healthMultiplier = multiplier;
        smallIndex = 0;
        running = wave != null && wave.SmallWaveCount > 0;
        if (running)
        {
            StartSmallWave(time);
        }
    }

    public void Stop()
    {
        running = false;
        wave = null;
    }

    public void Tick(float time, BotSpawner spawner)
    {
        if (!running || time < smallStartTime)
        {
            return;
        }
        SmallWaveData small = wave.GetSmallWave(smallIndex);
        bool done = true;
        int count = small != null ? small.EntryCount : 0;
        for (int i = 0; i < count; i++)
        {
            WaveSpawnEntry entry = small.GetEntry(i);
            if (entry == null)
            {
                continue;
            }
            float interval = entry.Rate > 0f ? 1f / entry.Rate : 0f;
            while (spawned[i] < entry.Count && time >= nextTimes[i])
            {
                Spawn(entry, spawner);
                spawned[i]++;
                nextTimes[i] += interval;
            }
            if (spawned[i] < entry.Count)
            {
                done = false;
            }
        }
        if (!done)
        {
            return;
        }
        smallIndex++;
        if (smallIndex >= wave.SmallWaveCount)
        {
            Stop();
            return;
        }
        StartSmallWave(time);
    }

    private void StartSmallWave(float time)
    {
        SmallWaveData small = wave.GetSmallWave(smallIndex);
        smallStartTime = time + (small != null ? Mathf.Max(0f, small.StartDelay) : 0f);
        int count = small != null ? small.EntryCount : 0;
        if (spawned.Length < count)
        {
            spawned = new int[count];
            nextTimes = new float[count];
        }
        for (int i = 0; i < count; i++)
        {
            spawned[i] = 0;
            nextTimes[i] = smallStartTime;
        }
    }

    private void Spawn(WaveSpawnEntry entry, BotSpawner spawner)
    {
        float health = spawner.DefaultHealth;
        float speed = spawner.DefaultSpeed;
        EnemyStats stats;
        if (enemies != null && enemies.TryGet(entry.Enemy, out stats))
        {
            health = stats.MaxHealth;
            speed = stats.MoveSpeed;
        }
        spawner.SpawnEnemy(entry.Gate, health * healthMultiplier, speed);
    }
}
