using UnityEngine;

[CreateAssetMenu(menuName = "Traps/Features/Slow or Freeze", fileName = "SlowFeature")]
public class SlowFeature : TrapFeature
{
    private static readonly TrapStat[] Stats = { TrapStat.Slow, TrapStat.Duration };

    public override string Behaviour
    {
        get { return "On hit: slows the bot by Slow % for Duration seconds. Slow 100 = frozen (cannot move or jump)."; }
    }

    public override TrapStat[] RequiredStats
    {
        get { return Stats; }
    }

    public override float GetDefaultValue(TrapStat stat)
    {
        return stat == TrapStat.Slow ? 40f : 2f;
    }

    public override void OnHit(TrapBaseEntity trap, Bot target, Vector2 point)
    {
        if (target.IsDead)
        {
            return;
        }
        target.ApplySlow(
            trap.GetFeatureStat(this, TrapStat.Slow) * 0.01f,
            trap.GetFeatureStat(this, TrapStat.Duration),
            Time.fixedTime);
    }
}
