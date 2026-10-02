using System.Collections;
using UnityEngine;

public class StampMotion : MonoBehaviour, ITrapModule
{
    private static readonly RaycastHit2D[] GroundHits = new RaycastHit2D[1];

    [SerializeField] private Rigidbody2D head;
    [SerializeField] private LayerMask groundMask = 65;
    [SerializeField] private float footOffset = 0.75f;
    [SerializeField] private float maxDrop = 6f;
    [SerializeField] private float speed = 12f;
    [SerializeField] private float riseSpeed = 2f;
    [SerializeField] private float cooldown = 1.5f;
    [SerializeField] private float groundWait = 0.4f;

    private TrapBaseEntity owner;
    private Transform root;
    private Transform headTransform;
    private WaitForFixedUpdate waitForFixedUpdate;
    private ContactFilter2D groundFilter;
    private Vector3 homeLocal;
    private float currentSpeed;
    private float currentCooldown;

    private void Awake()
    {
        root = transform;
        headTransform = head.transform;
        homeLocal = headTransform.localPosition;
        waitForFixedUpdate = new WaitForFixedUpdate();
        groundFilter = new ContactFilter2D();
        groundFilter.SetLayerMask(groundMask);
        groundFilter.useTriggers = false;
        currentSpeed = speed;
        currentCooldown = cooldown;
    }

    private void OnEnable()
    {
        headTransform.localPosition = homeLocal;
        head.position = headTransform.position;
        StartCoroutine(Run());
    }

    public void Refresh(TrapBaseEntity trap)
    {
        owner = trap;
        currentSpeed = Mathf.Max(0.1f, trap.GetStat(TrapStat.Speed, speed));
        currentCooldown = Mathf.Max(0.05f, trap.GetStat(TrapStat.Cooldown, cooldown));
    }

    private IEnumerator Run()
    {
        while (true)
        {
            float resumeTime = Time.fixedTime + currentCooldown;
            while (Time.fixedTime < resumeTime)
            {
                yield return waitForFixedUpdate;
            }

            Vector2 home = root.TransformPoint(homeLocal);
            float drop = maxDrop;
            if (Physics2D.Raycast(home + Vector2.down * footOffset, Vector2.down, groundFilter, GroundHits, maxDrop) > 0)
            {
                drop = GroundHits[0].distance;
            }
            GroundHits[0] = default(RaycastHit2D);

            float targetY = home.y - drop;
            Vector2 position = home;
            while (position.y > targetY)
            {
                yield return waitForFixedUpdate;
                position.y = Mathf.Max(targetY, position.y - currentSpeed * Time.fixedDeltaTime);
                head.MovePosition(position);
            }
            if (owner != null && drop > 0.01f)
            {
                owner.ReportImpact(new Vector2(position.x, targetY - footOffset));
            }

            resumeTime = Time.fixedTime + groundWait;
            while (Time.fixedTime < resumeTime)
            {
                yield return waitForFixedUpdate;
            }

            while (position.y < home.y)
            {
                yield return waitForFixedUpdate;
                position.y = Mathf.Min(home.y, position.y + riseSpeed * Time.fixedDeltaTime);
                head.MovePosition(position);
            }
        }
    }
}
