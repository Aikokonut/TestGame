using UnityEngine;

public class TimedHazard : MonoBehaviour
{
    private const string HideMethod = "Hide";

    [SerializeField] private Collider2D area;
    [SerializeField] private Renderer view;

    private Transform cachedTransform;
    private TrapBaseEntity owner;
    private TrapFeature effect;

    private void Awake()
    {
        cachedTransform = transform;
        Hide();
    }

    private void OnDisable()
    {
        CancelInvoke(HideMethod);
        Hide();
    }

    public void Show(TrapBaseEntity trap, TrapFeature touchEffect, Vector2 localPosition, float duration)
    {
        if (duration <= 0f)
        {
            return;
        }
        owner = trap;
        effect = touchEffect;
        cachedTransform.localPosition = localPosition;
        if (area != null)
        {
            area.enabled = true;
        }
        if (view != null)
        {
            view.enabled = true;
        }
        CancelInvoke(HideMethod);
        Invoke(HideMethod, duration);
    }

    private void Hide()
    {
        if (area != null)
        {
            area.enabled = false;
        }
        if (view != null)
        {
            view.enabled = false;
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (effect == null || owner == null)
        {
            return;
        }
        Rigidbody2D otherBody = other.attachedRigidbody;
        Bot bot;
        if (otherBody != null && otherBody.TryGetComponent(out bot) && !bot.IsDead)
        {
            effect.OnHit(owner, bot, otherBody.position);
        }
    }
}
