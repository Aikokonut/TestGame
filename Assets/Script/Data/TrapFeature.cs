using UnityEngine;

[CreateAssetMenu(menuName = "Traps/Features/Visual Part Only", fileName = "Feature")]
public class TrapFeature : ScriptableObject
{
    private static readonly TrapStat[] NoStats = new TrapStat[0];

    [SerializeField] private string displayName;
    [SerializeField, TextArea] private string description;
    [SerializeField] private Sprite icon;
    [SerializeField] private TrapStatValue[] baseStats = new TrapStatValue[0];
    [SerializeField] private GameObject attachment;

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

    public GameObject Attachment
    {
        get { return attachment; }
    }

    public virtual string Behaviour
    {
        get { return "No hit behaviour. Only shows the Attachment while unlocked."; }
    }

    public virtual TrapStat[] RequiredStats
    {
        get { return NoStats; }
    }

    public int BaseStatCount
    {
        get { return baseStats.Length; }
    }

    public TrapStatValue GetBaseStatAt(int index)
    {
        return baseStats[index];
    }

    public bool TryGetBaseStat(TrapStat stat, out float value)
    {
        for (int i = 0; i < baseStats.Length; i++)
        {
            if (baseStats[i].Stat == stat)
            {
                value = baseStats[i].Value;
                return true;
            }
        }
        value = 0f;
        return false;
    }

    public float GetBaseStat(TrapStat stat)
    {
        float value;
        TryGetBaseStat(stat, out value);
        return value;
    }

    public virtual float GetDefaultValue(TrapStat stat)
    {
        return 1f;
    }

    public virtual void OnHit(TrapBaseEntity trap, Bot target, Vector2 point)
    {
    }

    public virtual void OnImpact(TrapBaseEntity trap, Vector2 point)
    {
    }

    public virtual void OnBreak(TrapBaseEntity trap, Vector2 point)
    {
    }

    public virtual void OnExpire(TrapBaseEntity trap, Vector2 point)
    {
    }

    public virtual void ModifyStat(TrapStat stat, ref float flat, ref float percent)
    {
    }

    public virtual void ModifyShot(TrapBaseEntity trap, ref ShotPattern shot)
    {
    }
}
