using UnityEngine;

public class Trap : MonoBehaviour, ITrapUpgradeReceiver
{
    [SerializeField] private float damage = 5f;

    private float upgradedDamage;
    private bool isUpgraded;
    private TrapSpecials specials;

    private void Awake()
    {
        specials = GetComponentInParent<TrapSpecials>();
    }

    public void ApplyUpgrades(TrapUpgradeSystem upgrades, TrapDefinition definition)
    {
        upgradedDamage = upgrades.GetStat(definition, TrapStat.Damage, damage);
        isUpgraded = true;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        Rigidbody2D otherBody = other.attachedRigidbody;
        if (otherBody != null && otherBody.TryGetComponent(out Bot bot))
        {
            bot.TakeDamage(isUpgraded ? upgradedDamage : damage);
            if (specials != null && !bot.IsDead)
            {
                specials.OnHit(bot);
            }
        }
    }
}
