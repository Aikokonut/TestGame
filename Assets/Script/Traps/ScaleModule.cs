using System;
using UnityEngine;

public class ScaleModule : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private float size = 1f;

    private TrapBaseEntity owner;
    private Action<TrapBaseEntity> onRefreshed;

    private void Awake()
    {
        owner = GetComponentInParent<TrapBaseEntity>();
        onRefreshed = Refresh;
    }

    private void OnEnable()
    {
        if (owner != null)
        {
            owner.Refreshed += onRefreshed;
            Refresh(owner);
        }
    }

    private void OnDisable()
    {
        if (owner != null)
        {
            owner.Refreshed -= onRefreshed;
        }
    }

    private void Refresh(TrapBaseEntity trap)
    {
        Transform scaled = target != null ? target : transform;
        float scale = size * Mathf.Max(0.1f, trap.GetStat(TrapStat.Scale, 1f));
        scaled.localScale = new Vector3(scale, scale, 1f);
    }
}
