using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class Projectile : MonoBehaviour
{
    private const string ExpireMethod = "Expire";
    private const int MaxPiercedBots = 16;

    [SerializeField] private Rigidbody2D body;
    [SerializeField] private bool stopOnWalls = true;

    private TrapBaseEntity owner;
    private Transform ownerTransform;
    private GameObject cachedGameObject;
    private Transform cachedTransform;
    private Vector3 baseScale;
    private float damage;
    private bool isFlying;
    private bool pierce;
    private bool explodeAtEnd;
    private readonly Bot[] piercedBots = new Bot[MaxPiercedBots];
    private int piercedCount;

    public bool IsFlying
    {
        get { return isFlying; }
    }

    private void Awake()
    {
        cachedGameObject = gameObject;
        cachedTransform = transform;
        baseScale = cachedTransform.localScale;
        if (body == null)
        {
            body = GetComponent<Rigidbody2D>();
        }
        // body.bodyType = RigidbodyType2D.Kinematic;
        // body.useFullKinematicContacts = true;
        // body.gravityScale = 0f;
    }

    public void Launch(TrapBaseEntity source, Vector2 position, Vector2 direction, float speed, float hitDamage, float lifetime, float scale, bool piercing, bool explodeOnEnd)
    {
        owner = source;
        ownerTransform = source != null ? source.transform : null;
        damage = hitDamage;
        pierce = piercing;
        explodeAtEnd = explodeOnEnd;
        ClearPierced();
        isFlying = true;
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        cachedTransform.SetPositionAndRotation(position, Quaternion.Euler(0f, 0f, angle));
        cachedTransform.localScale = baseScale * scale;
        cachedGameObject.SetActive(true);
        body.position = position;
        body.rotation = angle;
        body.linearVelocity = direction * speed;
        CancelInvoke(ExpireMethod);
        Invoke(ExpireMethod, lifetime);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!isFlying)
        {
            return;
        }
        Rigidbody2D otherBody = other.attachedRigidbody;
        Bot bot;
        if (otherBody != null && otherBody.TryGetComponent(out bot))
        {
            if (bot.IsDead || (pierce && WasPierced(bot)))
            {
                return;
            }
            bot.TakeDamage(damage);
            if (owner != null)
            {
                owner.ReportHit(bot, body.position);
            }
            if (pierce)
            {
                piercedBots[piercedCount % MaxPiercedBots] = bot;
                piercedCount++;
                return;
            }
            Despawn();
            return;
        }
        if (stopOnWalls && !other.isTrigger && (ownerTransform == null || !other.transform.IsChildOf(ownerTransform)))
        {
            if (owner != null)
            {
                owner.ReportImpact(body.position);
            }
            Expire();
        }
    }

    private void Expire()
    {
        if (explodeAtEnd && owner != null)
        {
            owner.ReportExpire(body.position);
        }
        Despawn();
    }

    private bool WasPierced(Bot bot)
    {
        int count = Mathf.Min(piercedCount, MaxPiercedBots);
        for (int i = 0; i < count; i++)
        {
            if (piercedBots[i] == bot)
            {
                return true;
            }
        }
        return false;
    }

    private void ClearPierced()
    {
        for (int i = 0; i < MaxPiercedBots; i++)
        {
            piercedBots[i] = null;
        }
        piercedCount = 0;
    }

    private void Despawn()
    {
        CancelInvoke(ExpireMethod);
        ClearPierced();
        isFlying = false;
        body.linearVelocity = Vector2.zero;
        cachedGameObject.SetActive(false);
    }
}
