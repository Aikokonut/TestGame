using UnityEngine;

[System.Serializable]
public class ToggleObjectSpecial : TrapSpecial
{
    [SerializeField] private GameObject target;

    public override void OnUnlocked()
    {
        if (target != null)
        {
            target.SetActive(true);
        }
    }

    public override void OnLocked()
    {
        if (target != null)
        {
            target.SetActive(false);
        }
    }
}
