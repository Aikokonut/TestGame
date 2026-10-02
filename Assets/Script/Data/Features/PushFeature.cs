using UnityEngine;

[CreateAssetMenu(menuName = "Traps/Features/Push", fileName = "PushFeature")]
public class PushFeature : TrapFeature
{
    private static readonly TrapStat[] Stats = { TrapStat.Force, TrapStat.Duration };

    [SerializeField, Range(0f, 2f)] private float lift = 0.5f;

    public override string Behaviour
    {
        get { return "On hit: knocks the bot away from the trap with Force. The bot cannot move by itself for Duration seconds."; }
    }

    public override TrapStat[] RequiredStats
    {
        get { return Stats; }
    }

    public override float GetDefaultValue(TrapStat stat)
    {
        return stat == TrapStat.Force ? 6f : 0.3f;
    }

    public override void OnHit(TrapBaseEntity trap, Bot target, Vector2 point)
    {
        if (target.IsDead)
        {
            return;
        }
        float force = trap.GetFeatureStat(this, TrapStat.Force);
        if (force <= 0f)
        {
            return;
        }
        target.ApplyPush(GetPushVelocity(trap.transform.position, point, force, lift), trap.GetFeatureStat(this, TrapStat.Duration), Time.fixedTime);
    }

    public static Vector2 GetPushVelocity(Vector2 from, Vector2 to, float force, float lift)
    {
        float side = to.x >= from.x ? 1f : -1f;
        return new Vector2(side * force, force * lift);
    }
}
