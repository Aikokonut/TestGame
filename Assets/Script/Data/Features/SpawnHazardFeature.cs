using UnityEngine;

[CreateAssetMenu(menuName = "Traps/Features/Spawn Hazard Block (Fire Block, Ice Block)", fileName = "SpawnHazardFeature")]
public class SpawnHazardFeature : TrapFeature
{
    private static readonly TrapStat[] Stats = { TrapStat.Chance, TrapStat.Duration };

    [SerializeField] private TrapFeature touchEffect;
    [SerializeField] private Vector2 offset = new Vector2(-1f, 0f);

    public override string Behaviour
    {
        get { return "On hit: Chance % to place the Attachment (needs a Timed Hazard) on the tile at Offset for Duration seconds. Bots touching it get the Touch Effect (e.g. Fire or Ice)."; }
    }

    public override TrapStat[] RequiredStats
    {
        get { return Stats; }
    }

    public TrapFeature TouchEffect
    {
        get { return touchEffect; }
    }

    public override float GetDefaultValue(TrapStat stat)
    {
        return stat == TrapStat.Chance ? 30f : 3f;
    }

    public override void OnHit(TrapBaseEntity trap, Bot target, Vector2 point)
    {
        float chance = trap.GetFeatureStat(this, TrapStat.Chance);
        if (chance <= 0f || (chance < 100f && Random.value * 100f >= chance))
        {
            return;
        }
        GameObject attachment = trap.GetAttachment(this);
        TimedHazard hazard;
        if (attachment == null || !attachment.TryGetComponent(out hazard))
        {
            return;
        }
        hazard.Show(trap, touchEffect, offset, trap.GetFeatureStat(this, TrapStat.Duration));
    }
}
