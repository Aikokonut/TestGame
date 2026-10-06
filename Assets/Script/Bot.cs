using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class Bot : MonoBehaviour
{
    public static event System.Action<Vector2, float> AnyDamaged;

    [Header("Movement")]
    [SerializeField] private float moveSpeed = 4f;
    [SerializeField] private float jumpVelocity = 8f;
    [SerializeField] private float jumpCooldown = 0.15f;

    [Header("Health")]
    [SerializeField] private float maxHealth = 10f;

    [Header("Wall Sensor (Horizontal)")]
    [SerializeField] private float wallRayHeight = 0.1f;
    [SerializeField] private float wallRayStartX = 0.02f;
    [SerializeField] private float wallRayDistance = 0.25f;
    [SerializeField] private float wallLookAheadTime = 0.1f;

    [Header("Gap Sensor (Downward, Ahead)")]
    [SerializeField] private float gapRayHeight = 0.1f;
    [SerializeField] private float gapRayBaseOffset = 0.05f;
    [SerializeField] private float gapLookAheadTime = 0.08f;
    [SerializeField] private float gapRayDistance = 0.3f;

    [Header("Sensing")]
    [SerializeField] private LayerMask groundMask = 1;
    [SerializeField] private float sensorInterval = 0.08f;
    [SerializeField] private float maxGroundAngle = 50f;
    [SerializeField] private float minReactionDelay = 0f;
    [SerializeField] private float maxReactionDelay = 0.06f;

    [Header("Variation")]
    [SerializeField, Range(0f, 0.5f)] private float speedVariation = 0.08f;
    [SerializeField, Range(0f, 0.5f)] private float jumpVariation = 0.08f;
    [SerializeField, Range(0f, 0.5f)] private float sensorVariation = 0.3f;
    [SerializeField] private float anticipationTimeRange = 0.3f;
    [SerializeField, Range(0f, 0.5f)] private float jumpJitter = 0.05f;
    [SerializeField, Range(0f, 1f)] private float hesitationChance = 0.1f;
    [SerializeField] private float minHesitationDelay = 0.15f;
    [SerializeField] private float maxHesitationDelay = 0.35f;
    [SerializeField, Range(0f, 0.5f)] private float jumpDistanceVariation = 0.2f;

    [Header("Debug")]
    [SerializeField] private bool drawGizmos = true;

    [Header("References")]
    [SerializeField] private Rigidbody2D body;
    [SerializeField] private Collider2D bodyCollider;

    private static PhysicsMaterial2D noFrictionMaterial;
    private static readonly RaycastHit2D[] sensorHits = new RaycastHit2D[1];

    private Transform cachedTransform;
    private GameObject cachedGameObject;
    private ContactFilter2D groundFilter;
    private ContactFilter2D sensorFilter;
    private ContactFilter2D wallFilter;
    private float health;
    private float speed;
    private float airSpeed;
    private float jump;
    private float minJump;
    private float maxJump;
    private float hesitationDelay;
    private float wallDistance;
    private float gapAhead;
    private float reactionDelay;
    private float nextSenseTime;
    private float pendingJumpTime = -1f;
    private float brakeUntil = -1f;
    private float lastJumpTime;
    private float burnDamage;
    private float burnInterval;
    private float burnUntil;
    private float nextBurnTime;
    private float slowAmount;
    private float slowUntil;
    private float pushUntil;
    private bool wallHit;
    private bool groundAhead = true;
    private bool escaped;

    private void Reset()
    {
        body = GetComponent<Rigidbody2D>();
        bodyCollider = GetComponent<Collider2D>();
    }

    private void Awake()
    {
        if (body == null)
        {
            body = GetComponent<Rigidbody2D>();
        }
        if (bodyCollider == null)
        {
            bodyCollider = GetComponent<Collider2D>();
        }
        if (noFrictionMaterial == null)
        {
            noFrictionMaterial = new PhysicsMaterial2D("BotNoFriction");
            noFrictionMaterial.friction = 0f;
            noFrictionMaterial.bounciness = 0f;
        }
        body.sharedMaterial = noFrictionMaterial;
        cachedTransform = transform;
        cachedGameObject = gameObject;
        groundFilter = new ContactFilter2D();
        groundFilter.SetLayerMask(groundMask);
        groundFilter.SetNormalAngle(90f - maxGroundAngle, 90f + maxGroundAngle);
        sensorFilter = new ContactFilter2D();
        sensorFilter.SetLayerMask(groundMask);
        sensorFilter.useTriggers = false;
        wallFilter = new ContactFilter2D();
        wallFilter.SetLayerMask(groundMask);
        wallFilter.SetNormalAngle(90f + maxGroundAngle, 270f - maxGroundAngle);
        minJump = jumpVelocity * (1f - jumpVariation);
        maxJump = jumpVelocity * (1f + jumpVariation);
    }

    public bool IsDead
    {
        get { return health <= 0f; }
    }

    public bool HasEscaped
    {
        get { return escaped; }
    }

    public void MarkEscaped()
    {
        if (health > 0f)
        {
            escaped = true;
        }
    }

    public void TakeDamage(float amount)
    {
        if (health <= 0f)
        {
            return;
        }
        health -= amount;
        if (AnyDamaged != null && amount > 0f)
        {
            AnyDamaged(body.position, amount);
        }
        if (health <= 0f)
        {
            Deactivate();
        }
    }

    public void ApplyBurn(float tickDamage, float tickInterval, float duration, float time)
    {
        if (health <= 0f || tickDamage <= 0f || duration <= 0f)
        {
            return;
        }
        bool wasBurning = time < burnUntil;
        burnDamage = wasBurning ? Mathf.Max(burnDamage, tickDamage) : tickDamage;
        burnInterval = Mathf.Max(0.05f, tickInterval);
        burnUntil = Mathf.Max(burnUntil, time + duration);
        if (!wasBurning)
        {
            nextBurnTime = time + burnInterval;
        }
    }

    public void ApplySlow(float amount, float duration, float time)
    {
        if (health <= 0f || amount <= 0f || duration <= 0f)
        {
            return;
        }
        amount = Mathf.Clamp01(amount);
        slowAmount = time < slowUntil ? Mathf.Max(slowAmount, amount) : amount;
        slowUntil = Mathf.Max(slowUntil, time + duration);
    }

    public void ApplyPush(Vector2 velocity, float duration, float time)
    {
        if (health <= 0f)
        {
            return;
        }
        body.linearVelocity = velocity;
        pushUntil = Mathf.Max(pushUntil, time + Mathf.Max(0f, duration));
        pendingJumpTime = -1f;
    }

    public void Launch(float velocityY)
    {
        if (health <= 0f)
        {
            return;
        }
        Vector2 velocity = body.linearVelocity;
        velocity.y = velocityY;
        body.linearVelocity = velocity;
    }

    public float MaxHealth
    {
        get { return maxHealth; }
    }

    public float MoveSpeed
    {
        get { return moveSpeed; }
    }

    public void Activate(Vector2 position, float time)
    {
        Activate(position, time, maxHealth, moveSpeed);
    }

    public void Activate(Vector2 position, float time, float startHealth, float baseSpeed)
    {
        speed = baseSpeed * (1f + Random.Range(-speedVariation, speedVariation));
        airSpeed = speed;
        jump = jumpVelocity * (1f + Random.Range(-jumpVariation, jumpVariation));
        float sensorScale = 1f + Random.Range(-sensorVariation, sensorVariation);
        float anticipation = Random.Range(0f, anticipationTimeRange);
        wallDistance = (wallRayDistance + speed * (wallLookAheadTime + anticipation)) * sensorScale;
        gapAhead = (gapRayBaseOffset + speed * (gapLookAheadTime + anticipation)) * sensorScale;
        reactionDelay = Random.Range(minReactionDelay, maxReactionDelay);
        hesitationDelay = Random.Range(minHesitationDelay, maxHesitationDelay);
        nextSenseTime = time + Random.Range(0f, sensorInterval);
        pendingJumpTime = -1f;
        brakeUntil = -1f;
        lastJumpTime = time - jumpCooldown;
        wallHit = false;
        groundAhead = true;
        burnUntil = 0f;
        slowUntil = 0f;
        slowAmount = 0f;
        pushUntil = 0f;
        escaped = false;
        health = startHealth;

        cachedGameObject.SetActive(true);
        cachedTransform.position = position;
        body.position = position;
        body.linearVelocity = Vector2.zero;
        body.angularVelocity = 0f;
    }

    public void Deactivate()
    {
        pendingJumpTime = -1f;
        cachedGameObject.SetActive(false);
    }

    public bool IsBelow(float y)
    {
        return body.position.y < y;
    }

    public bool IsBeyond(float x)
    {
        return body.position.x > x;
    }

    public void Step(float time)
    {
        if (burnUntil > 0f && TickBurn(time))
        {
            return;
        }
        if (time < pushUntil)
        {
            return;
        }
        float speedScale = time < slowUntil ? 1f - slowAmount : 1f;
        Vector2 velocity = body.linearVelocity;
        velocity.x = (time < brakeUntil ? 0f : airSpeed) * speedScale;

        if (pendingJumpTime >= 0f && time >= pendingJumpTime && speedScale > 0f)
        {
            pendingJumpTime = -1f;
            if (IsGrounded(time))
            {
                velocity.y = Mathf.Clamp(jump * (1f + Random.Range(-jumpJitter, jumpJitter)), minJump, maxJump);
                airSpeed = speed * (1f + Random.Range(-jumpDistanceVariation, jumpDistanceVariation));
                velocity.x = airSpeed * speedScale;
                lastJumpTime = time;
            }
        }

        body.linearVelocity = velocity;

        if (time >= nextSenseTime)
        {
            nextSenseTime = time + sensorInterval;
            Sense(time);
        }
    }

    private bool TickBurn(float time)
    {
        while (time >= nextBurnTime && nextBurnTime <= burnUntil)
        {
            nextBurnTime += burnInterval;
            TakeDamage(burnDamage);
            if (health <= 0f)
            {
                return true;
            }
        }
        if (time >= burnUntil)
        {
            burnUntil = 0f;
        }
        return false;
    }

    private void Sense(float time)
    {
        if (pendingJumpTime >= 0f || !IsGrounded(time))
        {
            return;
        }
        airSpeed = speed;

        Bounds bounds = bodyCollider.bounds;
        float front = bounds.max.x;
        float feet = bounds.min.y;

        Vector2 wallOrigin = new Vector2(front + wallRayStartX, feet + wallRayHeight);
        wallHit = Physics2D.Raycast(wallOrigin, Vector2.right, sensorFilter, sensorHits, wallDistance) > 0 || body.IsTouching(wallFilter);

        Vector2 gapOrigin = new Vector2(front + gapAhead, feet + gapRayHeight);
        groundAhead = Physics2D.Raycast(gapOrigin, Vector2.down, sensorFilter, sensorHits, gapRayHeight + gapRayDistance) > 0;

        if (wallHit || !groundAhead)
        {
            float delay = reactionDelay;
            if (Random.value < hesitationChance)
            {
                delay += hesitationDelay;
                brakeUntil = time + delay;
            }
            pendingJumpTime = time + delay;
        }
    }

    private bool IsGrounded(float time)
    {
        return time - lastJumpTime >= jumpCooldown && body.IsTouching(groundFilter);
    }

    // private void OnDrawGizmos()
    // {
    //     if (!drawGizmos)
    //     {
    //         return;
    //     }

    //     Collider2D sensorCollider = bodyCollider != null ? bodyCollider : GetComponent<Collider2D>();
    //     if (sensorCollider == null)
    //     {
    //         return;
    //     }

    //     bool playing = Application.isPlaying;
    //     Bounds bounds = sensorCollider.bounds;
    //     float front = bounds.max.x;
    //     float feet = bounds.min.y;
    //     float wallLength = playing ? wallDistance : wallRayDistance + moveSpeed * wallLookAheadTime;
    //     float ahead = playing ? gapAhead : gapRayBaseOffset + moveSpeed * gapLookAheadTime;

    //     Vector3 wallStart = new Vector3(front + wallRayStartX, feet + wallRayHeight, 0f);
    //     Gizmos.color = playing && wallHit ? Color.red : Color.green;
    //     Gizmos.DrawLine(wallStart, wallStart + Vector3.right * wallLength);

    //     Vector3 gapStart = new Vector3(front + ahead, feet + gapRayHeight, 0f);
    //     Gizmos.color = playing && !groundAhead ? Color.red : Color.cyan;
    //     Gizmos.DrawLine(gapStart, gapStart + Vector3.down * (gapRayHeight + gapRayDistance));
    // }
}
