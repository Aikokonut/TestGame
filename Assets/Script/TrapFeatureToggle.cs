using UnityEngine;

public class TrapFeatureToggle : MonoBehaviour, ITrapModule
{
    [SerializeField] private TrapFeature feature;
    [SerializeField] private GameObject target;

    public TrapFeature Feature
    {
        get { return feature; }
    }

    public void Refresh(TrapBaseEntity trap)
    {
        if (target != null)
        {
            target.SetActive(trap.HasFeature(feature));
        }
    }
}
