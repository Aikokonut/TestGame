using UnityEngine;

[CreateAssetMenu(menuName = "Enemies/Level Data", fileName = "LevelData")]
public class LevelData : ScriptableObject
{
    [SerializeField] private WaveData[] waves = new WaveData[0];

    public int WaveCount
    {
        get { return waves != null ? waves.Length : 0; }
    }

    public WaveData GetWave(int index)
    {
        return waves[index];
    }
}
