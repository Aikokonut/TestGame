using UnityEngine;

public class BrickTrap : TrapBaseEntity
{
    [SerializeField] private int maxHits = 3;
    [SerializeField] private float hitCooldown = 0.2f;
    [SerializeField, Range(0f, 1f)] private float maxSideNormalY = 0.5f;
    [SerializeField] private Collider2D[] colliders;
    [SerializeField] private Renderer[] renderers;

    private Transform cachedTransform;
    private int hits;
    private float nextHitTime;
    private bool broken;

    public int MaxHits
    {
        get { return maxHits; }
    }

    private void Reset()
    {
        colliders = GetComponentsInChildren<Collider2D>(true);
        renderers = GetComponentsInChildren<Renderer>(true);
    }

    private void Awake()
    {
        cachedTransform = transform;
    }

    protected override void OnRefresh()
    {
    }

    public override void ResetForWave()
    {
        hits = 0;
        nextHitTime = 0f;
        if (broken)
        {
            broken = false;
            SetVisible(true);
        }
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (broken || Time.time < nextHitTime)
        {
            return;
        }
        Rigidbody2D otherBody = collision.rigidbody;
        Bot bot;
        if (otherBody == null || !otherBody.TryGetComponent(out bot) || bot.IsDead)
        {
            return;
        }
        ContactPoint2D contact = collision.GetContact(0);
        if (Mathf.Abs(contact.normal.y) > maxSideNormalY)
        {
            return;
        }
        nextHitTime = Time.time + hitCooldown;
        Hit(bot, contact.point);
        hits++;
        if (hits >= maxHits)
        {
            broken = true;
            SetVisible(false);
            ReportBreak(cachedTransform.position);
        }
    }

    private void SetVisible(bool value)
    {
        for (int i = 0; i < colliders.Length; i++)
        {
            colliders[i].enabled = value;
        }
        for (int i = 0; i < renderers.Length; i++)
        {
            renderers[i].enabled = value;
        }
    }
}
