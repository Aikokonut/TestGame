using UnityEngine;

[CreateAssetMenu(menuName = "Traps/Trap Database", fileName = "TrapDatabase")]
public class TrapDatabase : ScriptableObject
{
    [SerializeField] private TrapDefinition[] traps = new TrapDefinition[0];

    public int Count
    {
        get { return traps.Length; }
    }

    public TrapDefinition Get(int index)
    {
        return traps[index];
    }

    public TrapDefinition Find(string id)
    {
        for (int i = 0; i < traps.Length; i++)
        {
            TrapDefinition trap = traps[i];
            if (trap != null && string.Equals(trap.Id, id, System.StringComparison.Ordinal))
            {
                return trap;
            }
        }
        return null;
    }
}
