using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SpinTrap : TrapBaseEntity
{
    [SerializeField] private Transform spinner;
    [SerializeField] private Rigidbody2D body;
    [SerializeField] private float speed = 180f;
    [SerializeField] private float swingAngle;
    [SerializeField] private float startAngle;
    [SerializeField] private Transform armTemplate;
    [SerializeField] private int baseCount = 1;
    [SerializeField] private int maxCount = 8;

    private readonly List<Transform> arms = new List<Transform>(8);
    private WaitForFixedUpdate waitForFixedUpdate;
    private Vector3 templatePosition;
    private Quaternion templateRotation;
    private float startTime;
    private float currentSpeed;

    private void Awake()
    {
        waitForFixedUpdate = new WaitForFixedUpdate();
        currentSpeed = speed;
        if (body != null)
        {
            body.centerOfMass = Vector2.zero;
        }
        if (armTemplate != null)
        {
            arms.Add(armTemplate);
            templatePosition = armTemplate.localPosition;
            templateRotation = armTemplate.localRotation;
        }
    }

    private void OnEnable()
    {
        startTime = Time.fixedTime;
        float angle = Evaluate(0f);
        spinner.rotation = Quaternion.Euler(0f, 0f, angle);
        if (body != null)
        {
            body.rotation = angle;
        }
        StartCoroutine(Run());
    }

    protected override void OnRefresh()
    {
        float previousSpeed = currentSpeed;
        currentSpeed = GetStat(TrapStat.Speed, speed);
        if (currentSpeed != 0f)
        {
            float now = Time.fixedTime;
            startTime = now - (now - startTime) * previousSpeed / currentSpeed;
        }
        RefreshArms();
    }

    private void RefreshArms()
    {
        if (armTemplate == null)
        {
            return;
        }
        int count = GetCount(TrapStat.SpikeCount, baseCount, 1, maxCount);
        Transform parent = armTemplate.parent;
        while (arms.Count < count)
        {
            arms.Add(Instantiate(armTemplate, parent));
        }
        for (int i = 0; i < arms.Count; i++)
        {
            Transform arm = arms[i];
            bool active = i < count;
            arm.gameObject.SetActive(active);
            if (active)
            {
                Quaternion step = Quaternion.Euler(0f, 0f, 360f * i / count);
                arm.localPosition = step * templatePosition;
                arm.localRotation = step * templateRotation;
            }
        }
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
                spinner.rotation = Quaternion.Euler(0f, 0f, angle);
            }
        }
    }

    private float Evaluate(float elapsed)
    {
        return swingAngle > 0f
            ? startAngle + swingAngle * Mathf.Sin(elapsed * currentSpeed * Mathf.Deg2Rad)
            : startAngle + elapsed * currentSpeed;
    }
}
