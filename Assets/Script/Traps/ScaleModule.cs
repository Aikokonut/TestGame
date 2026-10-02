using UnityEngine;

public class ScaleModule : MonoBehaviour, ITrapModule
{
    [SerializeField] private Transform target;
    [SerializeField] private float size = 1f;

    public void Refresh(TrapBaseEntity trap)
    {
        Transform scaled = target != null ? target : transform;
        float scale = size * Mathf.Max(0.1f, trap.GetStat(TrapStat.Scale, 1f));
        scaled.localScale = new Vector3(scale, scale, 1f);
    }
}
