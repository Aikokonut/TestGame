using UnityEngine;

[CreateAssetMenu(menuName = "Traps/Upgrade Database", fileName = "UpgradeDatabase")]
public class UpgradeDatabase : ScriptableObject
{
    [SerializeField] private UpgradeData[] upgrades = new UpgradeData[0];

    public int Count
    {
        get { return upgrades.Length; }
    }

    public UpgradeData Get(int index)
    {
        return upgrades[index];
    }

    public UpgradeData Find(string id)
    {
        if (string.IsNullOrEmpty(id))
        {
            return null;
        }
        for (int i = 0; i < upgrades.Length; i++)
        {
            UpgradeData upgrade = upgrades[i];
            if (upgrade != null && string.Equals(upgrade.Id, id, System.StringComparison.Ordinal))
            {
                return upgrade;
            }
        }
        return null;
    }
}
