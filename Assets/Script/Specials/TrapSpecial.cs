using UnityEngine;

[System.Serializable]
public abstract class TrapSpecial
{
    [SerializeField] private TrapFeature feature;

    public TrapFeature Feature
    {
        get { return feature; }
    }

    public virtual void OnUnlocked()
    {
    }

    public virtual void OnLocked()
    {
    }

    public virtual void OnHit(Bot bot)
    {
    }
}
