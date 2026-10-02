using UnityEngine;

[CreateAssetMenu(menuName = "Traps/Features/Burn or Bleed (Damage Over Time)", fileName = "BurnFeature")]
public class BurnFeature : TrapFeature
{
    private static readonly TrapStat[] Stats = { TrapStat.TickDamage, TrapStat.TickInterval, TrapStat.Duration };

    public override string Behaviour
    {
        get { return "On hit: sets the bot on fire. It takes Tick Damage every Tick Interval seconds for Duration seconds."; }
    }

    public override TrapStat[] RequiredStats
    {
        get { return Stats; }
    }

    public override float GetDefaultValue(TrapStat stat)
    {
        if (stat == TrapStat.TickDamage)
        {
            return 1f;
        }
        return stat == TrapStat.TickInterval ? 0.5f : 3f;
    }

    public override void OnHit(TrapBaseEntity trap, Bot target, Vector2 point)
    {
        if (target.IsDead)
        {
            return;
        }
        target.ApplyBurn(
            trap.GetFeatureStat(this, TrapStat.TickDamage),
            trap.GetFeatureStat(this, TrapStat.TickInterval),
            trap.GetFeatureStat(this, TrapStat.Duration),
            Time.fixedTime);
    }
}
