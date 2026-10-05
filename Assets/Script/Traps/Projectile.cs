using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class Projectile : MonoBehaviour
{
    private const string DespawnMethod = "Despawn";

    [SerializeField] private Rigidbody2D body;
    [SerializeField] private bool stopOnWalls = true;

    private TrapBaseEntity owner;
    private Transform ownerTransform;
    private GameObject cachedGameObject;
    private Transform cachedTransform;
    private Vector3 baseScale;
    private float damage;
    private bool isFlying;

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

    public void Launch(TrapBaseEntity source, Vector2 position, Vector2 direction, float speed, float hitDamage, float lifetime, float scale)
    {
        owner = source;
        ownerTransform = source != null ? source.transform : null;
        damage = hitDamage;
        isFlying = true;
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        cachedTransform.SetPositionAndRotation(position, Quaternion.Euler(0f, 0f, angle));
        cachedTransform.localScale = baseScale * scale;
        cachedGameObject.SetActive(true);
        body.position = position;
        body.rotation = angle;
        body.linearVelocity = direction * speed;
        CancelInvoke(DespawnMethod);
        Invoke(DespawnMethod, lifetime);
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
            if (bot.IsDead)
            {
                return;
            }
            bot.TakeDamage(damage);
            if (owner != null)
            {
                owner.ReportHit(bot, body.position);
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
            Despawn();
        }
    }

    private void Despawn()
    {
        CancelInvoke(DespawnMethod);
        isFlying = false;
        body.linearVelocity = Vector2.zero;
        cachedGameObject.SetActive(false);
    }
}
