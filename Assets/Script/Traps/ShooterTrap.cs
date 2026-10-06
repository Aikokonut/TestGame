using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ShooterTrap : TrapBaseEntity
{
    private const int MaxShots = 24;
    private static readonly Collider2D[] Targets = new Collider2D[16];

    [SerializeField] private Projectile projectilePrefab;
    [SerializeField] private Transform firePoint;
    [SerializeField] private bool autoAim;
    [SerializeField] private Transform aimPivot;
    [SerializeField] private LayerMask targetMask = ~0;
    [SerializeField] private float cooldown = 1.5f;
    [SerializeField] private float damage = 5f;
    [SerializeField] private int ammoCount = 1;
    [SerializeField] private int maxAmmoCount = 8;
    [SerializeField] private float projectileSpeed = 8f;
    [SerializeField] private float range = 12f;
    [SerializeField] private float angleBetweenShots = 12f;

    private readonly List<Projectile> pool = new List<Projectile>(8);
    private Transform origin;
    private WaitForSeconds wait;
    private float currentCooldown;
    private float currentDamage;
    private float currentSpeed;
    private float currentRange;
    private int currentAmmo;

    private void Awake()
    {
        origin = firePoint != null ? firePoint : transform;
        currentCooldown = Mathf.Max(0.05f, cooldown);
        currentDamage = damage;
        currentSpeed = Mathf.Max(0.1f, projectileSpeed);
        currentRange = Mathf.Max(0.1f, range);
        currentAmmo = Mathf.Clamp(ammoCount, 1, Mathf.Max(1, maxAmmoCount));
        wait = new WaitForSeconds(currentCooldown);
    }

    private void OnEnable()
    {
        StartCoroutine(FireLoop());
    }

    private void OnDestroy()
    {
        for (int i = 0; i < pool.Count; i++)
        {
            if (pool[i] != null)
            {
                Destroy(pool[i].gameObject);
            }
        }
        pool.Clear();
    }

    protected override void OnRefresh()
    {
        float newCooldown = Mathf.Max(0.05f, GetStat(TrapStat.Cooldown, cooldown));
        if (!Mathf.Approximately(newCooldown, currentCooldown))
        {
            currentCooldown = newCooldown;
            wait = new WaitForSeconds(currentCooldown);
        }
        currentDamage = GetStat(TrapStat.Damage, damage);
        currentAmmo = GetCount(TrapStat.AmmoCount, ammoCount, 1, maxAmmoCount);
        currentSpeed = Mathf.Max(0.1f, GetStat(TrapStat.ProjectileSpeed, projectileSpeed));
        currentRange = Mathf.Max(0.1f, GetStat(TrapStat.Range, range));
    }

    private IEnumerator FireLoop()
    {
        while (true)
        {
            yield return wait;
            Fire();
        }
    }

    private void Fire()
    {
        if (projectilePrefab == null)
        {
            return;
        }
        Vector2 position = origin.position;
        float baseAngle = origin.eulerAngles.z;
        if (autoAim && !TryAim(position, ref baseAngle))
        {
            return;
        }
        ShotPattern shot;
        shot.Count = currentAmmo;
        shot.Damage = currentDamage;
        shot.Spread = angleBetweenShots;
        shot.Scale = 1f;
        shot.Pierce = false;
        shot.ExplodeAtEnd = false;
        ModifyShot(ref shot);
        int count = Mathf.Clamp(shot.Count, 1, MaxShots);
        float firstOffset = -shot.Spread * (count - 1) * 0.5f;
        float lifetime = currentRange / currentSpeed;
        for (int i = 0; i < count; i++)
        {
            float angle = (baseAngle + firstOffset + shot.Spread * i) * Mathf.Deg2Rad;
            Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            GetProjectile().Launch(this, position, direction, currentSpeed, shot.Damage, lifetime, shot.Scale, shot.Pierce, shot.ExplodeAtEnd);
        }
    }

    private bool TryAim(Vector2 position, ref float angle)
    {
        ContactFilter2D filter = new ContactFilter2D();
        filter.SetLayerMask(targetMask);
        filter.useTriggers = false;
        int count = Physics2D.OverlapCircle(position, currentRange, filter, Targets);
        float bestDistance = float.MaxValue;
        Vector2 bestOffset = Vector2.zero;
        for (int i = 0; i < count; i++)
        {
            Rigidbody2D body = Targets[i].attachedRigidbody;
            Targets[i] = null;
            Bot bot;
            if (body == null || !body.TryGetComponent(out bot) || bot.IsDead)
            {
                continue;
            }
            Vector2 offset = body.position - position;
            float distance = offset.sqrMagnitude;
            if (distance < bestDistance)
            {
                bestDistance = distance;
                bestOffset = offset;
            }
        }
        if (bestDistance == float.MaxValue)
        {
            return false;
        }
        angle = Mathf.Atan2(bestOffset.y, bestOffset.x) * Mathf.Rad2Deg;
        if (aimPivot != null)
        {
            aimPivot.rotation = Quaternion.Euler(0f, 0f, angle);
        }
        return true;
    }

    private Projectile GetProjectile()
    {
        for (int i = 0; i < pool.Count; i++)
        {
            if (!pool[i].IsFlying)
            {
                return pool[i];
            }
        }
        Projectile projectile = Instantiate(projectilePrefab);
        pool.Add(projectile);
        return projectile;
    }
}
