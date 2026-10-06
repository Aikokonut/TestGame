using UnityEngine;

[System.Serializable]
public class WaveSpawnEntry
{
    [SerializeField] private EnemyType enemy;
    [SerializeField, Min(0)] private int count = 10;
    [SerializeField, Min(0f), Tooltip("Enemies per second. 0 = all at once.")] private float rate = 5f;
    [SerializeField, Min(1), Tooltip("Spawn gate number (1 = first gate in the Bot Spawner).")] private int gate = 1;

    public EnemyType Enemy
    {
        get { return enemy; }
    }

    public int Count
    {
        get { return count; }
    }

    public float Rate
    {
        get { return rate; }
    }

    public int Gate
    {
        get { return gate; }
    }
}

[System.Serializable]
public class SmallWaveData
{
    [SerializeField, Min(0f), Tooltip("Seconds to wait after the previous small wave finished spawning.")] private float startDelay;
    [SerializeField] private WaveSpawnEntry[] entries = new WaveSpawnEntry[0];

    public float StartDelay
    {
        get { return startDelay; }
    }

    public int EntryCount
    {
        get { return entries != null ? entries.Length : 0; }
    }

    public WaveSpawnEntry GetEntry(int index)
    {
        return entries[index];
    }
}

[System.Serializable]
public class WaveData
{
    [SerializeField] private SmallWaveData[] smallWaves = new SmallWaveData[0];

    public int SmallWaveCount
    {
        get { return smallWaves != null ? smallWaves.Length : 0; }
    }

    public SmallWaveData GetSmallWave(int index)
    {
        return smallWaves[index];
    }

    public int TotalCount
    {
        get
        {
            int total = 0;
            for (int i = 0; i < SmallWaveCount; i++)
            {
                SmallWaveData small = smallWaves[i];
                if (small == null)
                {
                    continue;
                }
                for (int e = 0; e < small.EntryCount; e++)
                {
                    WaveSpawnEntry entry = small.GetEntry(e);
                    if (entry != null)
                    {
                        total += entry.Count;
                    }
                }
            }
            return total;
        }
    }
}
