using System.Collections;
using UnityEngine;

public class SwingMotion : MonoBehaviour
{
    [SerializeField] private Rigidbody2D body;
    [SerializeField] private float speed = 180f;
    [SerializeField] private float swingAngle;
    [SerializeField] private float startAngle;

    private Transform cachedTransform;
    private WaitForFixedUpdate waitForFixedUpdate;
    private float startTime;

    private void Awake()
    {
        cachedTransform = transform;
        waitForFixedUpdate = new WaitForFixedUpdate();
        if (body != null)
        {
            body.centerOfMass = Vector2.zero;
        }
    }

    private void OnEnable()
    {
        startTime = Time.fixedTime;
        float angle = Evaluate(0f);
        cachedTransform.rotation = Quaternion.Euler(0f, 0f, angle);
        if (body != null)
        {
            body.rotation = angle;
        }
        StartCoroutine(Run());
    }

    private IEnumerator Run()
    {
        while (true)
        {
            yield return waitForFixedUpdate;
            float angle = Evaluate(Time.fixedTime - startTime);
            if (body != null)
            {
                body.MoveRotation(angle);
            }
            else
            {
                cachedTransform.rotation = Quaternion.Euler(0f, 0f, angle);
            }
        }
    }

    private float Evaluate(float elapsed)
    {
        return swingAngle > 0f
            ? startAngle + swingAngle * Mathf.Sin(elapsed * speed * Mathf.Deg2Rad)
            : startAngle + elapsed * speed;
    }
}
