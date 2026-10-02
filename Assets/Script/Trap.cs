using UnityEngine;

public class Trap : MonoBehaviour, ITrapModule
{
    [SerializeField] private float damage = 5f;

    private TrapBaseEntity owner;
    private float currentDamage;

    private void Awake()
    {
        currentDamage = damage;
    }

    public void Refresh(TrapBaseEntity trap)
    {
        owner = trap;
        currentDamage = trap.GetStat(TrapStat.Damage, damage);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        Rigidbody2D otherBody = other.attachedRigidbody;
        if (otherBody != null && otherBody.TryGetComponent(out Bot bot))
        {
            bot.TakeDamage(currentDamage);
            if (owner != null)
            {
                owner.ReportHit(bot, otherBody.position);
            }
        }
    }
}
