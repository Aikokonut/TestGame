using UnityEngine;

public class TrapFeatureToggle : MonoBehaviour, ITrapUpgradeReceiver
{
    [SerializeField] private TrapFeature feature;
    [SerializeField] private GameObject target;

    public void ApplyUpgrades(TrapUpgradeSystem upgrades, TrapDefinition definition)
    {
        if (target != null)
        {
            target.SetActive(upgrades.HasFeature(definition, feature));
        }
    }
}
