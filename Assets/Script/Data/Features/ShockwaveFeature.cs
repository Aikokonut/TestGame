using UnityEngine;

[CreateAssetMenu(menuName = "Traps/Features/Shockwave", fileName = "ShockwaveFeature")]
public class ShockwaveFeature : TrapFeature
{
    private static readonly TrapStat[] Stats = { TrapStat.Radius, TrapStat.Force, TrapStat.Duration, TrapStat.Damage };
    private static readonly Collider2D[] Hits = new Collider2D[32];
    private static readonly Bot[] Pushed = new Bot[32];

    [SerializeField] private LayerMask targetMask = ~0;
    [SerializeField, Range(0f, 2f)] private float lift = 0.6f;

    public override string Behaviour
    {
        get { return "When the trap slams the ground: pushes every bot within Radius away with Force and deals Damage. Pushed bots cannot move by themselves for Duration seconds."; }
    }

    public override TrapStat[] RequiredStats
    {
        get { return Stats; }
    }

    public override float GetDefaultValue(TrapStat stat)
    {
        switch (stat)
        {
            case TrapStat.Radius: return 2f;
            case TrapStat.Force: return 7f;
            case TrapStat.Duration: return 0.4f;
            default: return 0f;
        }
    }

    public override void OnImpact(TrapBaseEntity trap, Vector2 point)
    {
        float radius = trap.GetFeatureStat(this, TrapStat.Radius);
        float force = trap.GetFeatureStat(this, TrapStat.Force);
        if (radius <= 0f)
        {
            return;
        }
        float duration = trap.GetFeatureStat(this, TrapStat.Duration);
        float damage = trap.GetFeatureStat(this, TrapStat.Damage);
        float time = Time.fixedTime;
        ContactFilter2D filter = new ContactFilter2D();
        filter.SetLayerMask(targetMask);
        filter.useTriggers = false;
        int count = Physics2D.OverlapCircle(point, radius, filter, Hits);
        int pushedCount = 0;
        for (int i = 0; i < count; i++)
        {
            Rigidbody2D body = Hits[i].attachedRigidbody;
            Hits[i] = null;
            Bot bot;
            if (body == null || !body.TryGetComponent(out bot) || bot.IsDead || Contains(pushedCount, bot) || pushedCount >= Pushed.Length)
            {
                continue;
            }
            Pushed[pushedCount++] = bot;
            if (damage > 0f)
            {
                bot.TakeDamage(damage);
            }
            if (force > 0f)
            {
                bot.ApplyPush(PushFeature.GetPushVelocity(point, body.position, force, lift), duration, time);
            }
        }
        for (int i = 0; i < pushedCount; i++)
        {
            Pushed[i] = null;
        }
    }

    private static bool Contains(int count, Bot bot)
    {
        for (int i = 0; i < count; i++)
        {
            if (Pushed[i] == bot)
            {
                return true;
            }
        }
        return false;
    }
}
