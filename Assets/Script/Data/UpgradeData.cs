using UnityEngine;

[CreateAssetMenu(menuName = "Traps/Upgrade Data", fileName = "UpgradeData")]
public class UpgradeData : ScriptableObject
{
    [SerializeField] private string id;
    [SerializeField] private string displayName;
    [SerializeField, TextArea] private string description;
    [SerializeField] private Sprite icon;
    [SerializeField] private TrapDefinition targetTrap;
    [SerializeField] private int cost = 10;
    [SerializeField] private UpgradeEffect[] effects = new UpgradeEffect[0];

    public string Id
    {
        get { return id; }
    }

    public string DisplayName
    {
        get { return displayName; }
    }

    public string Description
    {
        get { return description; }
    }

    public Sprite Icon
    {
        get { return icon; }
    }

    public TrapDefinition TargetTrap
    {
        get { return targetTrap; }
    }

    public int Cost
    {
        get { return Mathf.Max(0, cost); }
    }

    public int EffectCount
    {
        get { return effects.Length; }
    }

    public UpgradeEffect GetEffect(int index)
    {
        return effects[index];
    }

    public void Accumulate(TrapStat stat, ref float flat, ref float percent)
    {
        for (int i = 0; i < effects.Length; i++)
        {
            if (effects[i] != null)
            {
                effects[i].Accumulate(stat, ref flat, ref percent);
            }
        }
    }

    public bool Unlocks(TrapFeature feature)
    {
        for (int i = 0; i < effects.Length; i++)
        {
            if (effects[i] != null && effects[i].Unlocks(feature))
            {
                return true;
            }
        }
        return false;
    }
}
