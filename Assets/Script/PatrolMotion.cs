using System.Collections;
using UnityEngine;

public class PatrolMotion : MonoBehaviour, ITrapUpgradeReceiver
{
    [SerializeField] private Rigidbody2D mover;
    [SerializeField] private LineRenderer track;
    [SerializeField] private Vector2 direction = Vector2.right;
    [SerializeField] private float distance = 1.5f;
    [SerializeField] private float speed = 2f;
    [SerializeField] private float spinSpeed = -540f;

    private Transform root;
    private Transform moverTransform;
    private WaitForFixedUpdate waitForFixedUpdate;
    private Vector2 axis;
    private float startTime;
    private float upgradedSpeed;
    private bool isUpgraded;

    private float CurrentSpeed
    {
        get { return isUpgraded ? upgradedSpeed : speed; }
    }

    public void ApplyUpgrades(TrapUpgradeSystem upgrades, TrapDefinition definition)
    {
        float previousSpeed = CurrentSpeed;
        upgradedSpeed = upgrades.GetStat(definition, TrapStat.Speed, speed);
        isUpgraded = true;
        if (upgradedSpeed != 0f)
        {
            float now = Time.fixedTime;
            startTime = now - (now - startTime) * previousSpeed / upgradedSpeed;
        }
    }

    private void Awake()
    {
        root = transform;
        moverTransform = mover.transform;
        waitForFixedUpdate = new WaitForFixedUpdate();
        axis = direction.sqrMagnitude > 0f ? direction.normalized : Vector2.right;
    }

    private void OnEnable()
    {
        startTime = Time.fixedTime;
        Vector2 origin = root.position;
        Vector2 halfSpan = axis * (distance * 0.5f);
        if (track != null)
        {
            track.SetPosition(0, origin - halfSpan);
            track.SetPosition(1, origin + halfSpan);
        }
        Vector2 position = Evaluate(0f);
        moverTransform.position = position;
        mover.position = position;
        StartCoroutine(Run());
    }

    private IEnumerator Run()
    {
        while (true)
        {
            yield return waitForFixedUpdate;
            float elapsed = Time.fixedTime - startTime;
            mover.MovePosition(Evaluate(elapsed));
            mover.MoveRotation(spinSpeed * elapsed);
        }
    }

    private Vector2 Evaluate(float elapsed)
    {
        float travel = distance > 0f ? Mathf.PingPong(elapsed * CurrentSpeed, distance) : 0f;
        return (Vector2)root.position + axis * (travel - distance * 0.5f);
    }
}
