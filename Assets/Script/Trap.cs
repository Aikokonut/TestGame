using UnityEngine;

public class Trap : MonoBehaviour
{
    [SerializeField] private float damage = 5f;

    private void OnTriggerEnter2D(Collider2D other)
    {
        Rigidbody2D otherBody = other.attachedRigidbody;
        if (otherBody != null && otherBody.TryGetComponent(out Bot bot))
        {
            bot.TakeDamage(damage);
        }
    }
}
