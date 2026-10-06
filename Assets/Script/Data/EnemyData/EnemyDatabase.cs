using UnityEngine;

[System.Serializable]
public struct EnemyStats
{
    [SerializeField] private EnemyType type;
    [SerializeField] private float maxHealth;
    [SerializeField] private float moveSpeed;

    public EnemyType Type
    {
        get { return type; }
    }

    public float MaxHealth
    {
        get { return maxHealth; }
    }

    public float MoveSpeed
    {
        get { return moveSpeed; }
    }
}

[CreateAssetMenu(menuName = "Enemies/Enemy Database", fileName = "EnemyDatabase")]
public class EnemyDatabase : ScriptableObject
{
    [SerializeField] private EnemyStats[] enemies = new EnemyStats[0];

    public bool TryGet(EnemyType type, out EnemyStats stats)
    {
        for (int i = 0; i < enemies.Length; i++)
        {
            if (enemies[i].Type == type)
            {
                stats = enemies[i];
                return true;
            }
        }
        stats = default(EnemyStats);
        return false;
    }
}
