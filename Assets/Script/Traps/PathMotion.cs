using System.Collections;
using UnityEngine;

public class PathMotion : MonoBehaviour, ITrapModule
{
    private const int MaxPoints = 16;

    [SerializeField] private Rigidbody2D mover;
    [SerializeField] private LineRenderer track;
    [SerializeField] private Vector2[] points = { new Vector2(-1f, 0f), new Vector2(1f, 0f) };
    [SerializeField] private bool loop;
    [SerializeField] private float speed = 2f;
    [SerializeField] private float spinSpeed = -540f;

    private readonly Vector2[] path = new Vector2[MaxPoints];
    private readonly float[] distances = new float[MaxPoints + 1];
    private Transform root;
    private Transform moverTransform;
    private WaitForFixedUpdate waitForFixedUpdate;
    private PathFeature currentVariant;
    private int pointCount;
    private int segmentCount;
    private float totalLength;
    private float startTime;
    private float currentSpeed;
    private bool isLooping;

    private void Awake()
    {
        root = transform;
        moverTransform = mover.transform;
        waitForFixedUpdate = new WaitForFixedUpdate();
        currentSpeed = speed;
        BuildPath(null);
    }

    private void OnEnable()
    {
        startTime = Time.fixedTime;
        UpdateTrack();
        Vector2 position = Evaluate(0f);
        moverTransform.position = position;
        mover.position = position;
        StartCoroutine(Run());
    }

    public void Refresh(TrapBaseEntity trap)
    {
        PathFeature variant = trap.FindActiveFeature<PathFeature>();
        if (variant != currentVariant)
        {
            BuildPath(variant);
            startTime = Time.fixedTime;
            UpdateTrack();
        }
        float previousSpeed = currentSpeed;
        currentSpeed = trap.GetStat(TrapStat.Speed, speed);
        if (currentSpeed != 0f)
        {
            float now = Time.fixedTime;
            startTime = now - (now - startTime) * previousSpeed / currentSpeed;
        }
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

    private void BuildPath(PathFeature variant)
    {
        currentVariant = variant;
        int count = variant != null ? variant.PointCount : points.Length;
        pointCount = Mathf.Min(count, MaxPoints);
        isLooping = variant != null ? variant.Loop : loop;
        for (int i = 0; i < pointCount; i++)
        {
            path[i] = variant != null ? variant.GetPoint(i) : points[i];
        }
        segmentCount = pointCount < 2 ? 0 : (isLooping ? pointCount : pointCount - 1);
        distances[0] = 0f;
        for (int i = 0; i < segmentCount; i++)
        {
            distances[i + 1] = distances[i] + Vector2.Distance(path[i], path[(i + 1) % pointCount]);
        }
        totalLength = distances[segmentCount];
    }

    private Vector2 Evaluate(float elapsed)
    {
        Vector2 origin = root.position;
        if (pointCount == 0)
        {
            return origin;
        }
        if (totalLength <= 0f)
        {
            return origin + path[0];
        }
        float travel = elapsed * currentSpeed;
        travel = isLooping ? Mathf.Repeat(travel, totalLength) : Mathf.PingPong(travel, totalLength);
        int segment = 0;
        while (segment < segmentCount - 1 && travel > distances[segment + 1])
        {
            segment++;
        }
        float length = distances[segment + 1] - distances[segment];
        float t = length > 0f ? (travel - distances[segment]) / length : 0f;
        return origin + Vector2.Lerp(path[segment], path[(segment + 1) % pointCount], t);
    }

    private void UpdateTrack()
    {
        if (track == null || root == null)
        {
            return;
        }
        Vector2 origin = track.useWorldSpace ? (Vector2)root.position : Vector2.zero;
        track.loop = isLooping;
        track.positionCount = pointCount;
        for (int i = 0; i < pointCount; i++)
        {
            track.SetPosition(i, origin + path[i]);
        }
    }
}
