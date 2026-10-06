using System;
using UnityEngine;

public class Castle : MonoBehaviour
{
    [SerializeField] private BotSpawner spawner;
    [SerializeField, Min(1f)] private float maxHealth = 100f;
    [SerializeField, Min(0f)] private float damagePerBot = 5f;

    public event Action<float, float> HealthChanged;
    public event Action Destroyed;

    private Action<Bot> onBotEscaped;
    private float health;

    public float Health
    {
        get { return health; }
    }

    public float MaxHealth
    {
        get { return maxHealth; }
    }

    public bool IsDestroyed
    {
        get { return health <= 0f; }
    }

    private void Awake()
    {
        onBotEscaped = OnBotEscaped;
        health = maxHealth;
    }

    private void OnEnable()
    {
        spawner.BotEscaped += onBotEscaped;
    }

    private void OnDisable()
    {
        spawner.BotEscaped -= onBotEscaped;
    }

    public void ResetHealth()
    {
        health = maxHealth;
        RaiseHealthChanged();
    }

    public void TakeDamage(float amount)
    {
        if (amount <= 0f || health <= 0f)
        {
            return;
        }
        health = Mathf.Max(0f, health - amount);
        RaiseHealthChanged();
        if (health <= 0f && Destroyed != null)
        {
            Destroyed();
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        HandleContact(other);
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        HandleContact(collision.collider);
    }

    private void HandleContact(Collider2D other)
    {
        Rigidbody2D otherBody = other.attachedRigidbody;
        Bot bot;
        if (otherBody != null && otherBody.TryGetComponent(out bot))
        {
            bot.MarkEscaped();
        }
    }

    private void OnBotEscaped(Bot bot)
    {
        TakeDamage(damagePerBot);
    }

    private void RaiseHealthChanged()
    {
        if (HealthChanged != null)
        {
            HealthChanged(health, maxHealth);
        }
    }
}
