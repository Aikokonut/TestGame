using UnityEngine;

[CreateAssetMenu(menuName = "Traps/Features/Explosion", fileName = "ExplosionFeature")]
public class ExplosionFeature : TrapFeature
{
    private static readonly TrapStat[] Stats = { TrapStat.Radius, TrapStat.Damage };
    private static readonly Collider2D[] Hits = new Collider2D[32];
    private static readonly Bot[] Damaged = new Bot[32];

    [SerializeField] private LayerMask targetMask = ~0;
    [SerializeField] private bool explodeOnBreak;
    [SerializeField] private bool explodeAtEnd;

    public override string Behaviour
    {
        get { return GetTrigger() + " If the trap has Fire, every bot in the area burns. If it has Ice, every bot in the area is slowed."; }
    }

    private string GetTrigger()
    {
        if (explodeOnBreak)
        {
            return "On break: explodes and deals Damage to every bot within Radius.";
        }
        if (explodeAtEnd)
        {
            return "Mine: the bullet hits bots normally and keeps rolling, then explodes when it ends, dealing Damage to every bot within Radius.";
        }
        return "On hit or impact: explodes and deals Damage to every bot within Radius.";
    }

    public override TrapStat[] RequiredStats
    {
        get { return Stats; }
    }

    public override float GetDefaultValue(TrapStat stat)
    {
        return stat == TrapStat.Radius ? 1.5f : 5f;
    }

    public override void OnHit(TrapBaseEntity trap, Bot target, Vector2 point)
    {
        if (!explodeOnBreak && !explodeAtEnd)
        {
            Explode(trap, point);
        }
    }

    public override void OnImpact(TrapBaseEntity trap, Vector2 point)
    {
        if (!explodeOnBreak && !explodeAtEnd)
        {
            Explode(trap, point);
        }
    }

    public override void OnExpire(TrapBaseEntity trap, Vector2 point)
    {
        if (explodeAtEnd)
        {
            Explode(trap, point);
        }
    }

    public override void ModifyShot(TrapBaseEntity trap, ref ShotPattern shot)
    {
        if (explodeAtEnd)
        {
            shot.Pierce = true;
            shot.ExplodeAtEnd = true;
        }
    }

    public override void OnBreak(TrapBaseEntity trap, Vector2 point)
    {
        if (explodeOnBreak)
        {
            Explode(trap, point);
        }
    }

    private void Explode(TrapBaseEntity trap, Vector2 point)
    {
        float radius = trap.GetFeatureStat(this, TrapStat.Radius);
        float damage = trap.GetFeatureStat(this, TrapStat.Damage);
        if (radius <= 0f || damage <= 0f)
        {
            return;
        }
        ContactFilter2D filter = new ContactFilter2D();
        filter.SetLayerMask(targetMask);
        filter.useTriggers = false;
        int count = Physics2D.OverlapCircle(point, radius, filter, Hits);
        int damagedCount = 0;
        BurnFeature burn = trap.FindActiveFeature<BurnFeature>();
        SlowFeature slow = trap.FindActiveFeature<SlowFeature>();
        for (int i = 0; i < count; i++)
        {
            Rigidbody2D body = Hits[i].attachedRigidbody;
            Hits[i] = null;
            Bot bot;
            if (body == null || !body.TryGetComponent(out bot) || bot.IsDead || Contains(damagedCount, bot) || damagedCount >= Damaged.Length)
            {
                continue;
            }
            Damaged[damagedCount++] = bot;
            bot.TakeDamage(damage);
            if (burn != null)
            {
                burn.OnHit(trap, bot, point);
            }
            if (slow != null)
            {
                slow.OnHit(trap, bot, point);
            }
        }
        for (int i = 0; i < damagedCount; i++)
        {
            Damaged[i] = null;
        }
    }

    private static bool Contains(int count, Bot bot)
    {
        for (int i = 0; i < count; i++)
        {
            if (Damaged[i] == bot)
            {
                return true;
            }
        }
        return false;
    }
}
