using UnityEngine;

[CreateAssetMenu(menuName = "Traps/Features/Explosion", fileName = "ExplosionFeature")]
public class ExplosionFeature : TrapFeature
{
    private static readonly TrapStat[] Stats = { TrapStat.Radius, TrapStat.Damage };
    private static readonly Collider2D[] Hits = new Collider2D[32];
    private static readonly Bot[] Damaged = new Bot[32];

    [SerializeField] private LayerMask targetMask = ~0;

    public override string Behaviour
    {
        get { return "On hit: explodes and deals Damage to every bot within Radius."; }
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
