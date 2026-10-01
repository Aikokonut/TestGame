using System.Collections.Generic;
using UnityEngine;

public class TrapArmSpawner : MonoBehaviour, ITrapUpgradeReceiver
{
    [SerializeField] private Transform template;
    [SerializeField] private int baseCount = 1;
    [SerializeField] private int maxCount = 8;

    private readonly List<Transform> arms = new List<Transform>(8);
    private readonly List<ITrapUpgradeReceiver> armReceivers = new List<ITrapUpgradeReceiver>(8);
    private readonly List<ITrapUpgradeReceiver> receiverBuffer = new List<ITrapUpgradeReceiver>(4);
    private Vector3 templatePosition;
    private Quaternion templateRotation;

    public void ApplyUpgrades(TrapUpgradeSystem upgrades, TrapDefinition definition)
    {
        if (template == null)
        {
            return;
        }
        if (arms.Count == 0)
        {
            arms.Add(template);
            templatePosition = template.localPosition;
            templateRotation = template.localRotation;
        }

        int count = Mathf.Clamp(Mathf.RoundToInt(upgrades.GetStat(definition, TrapStat.Count, baseCount)), 1, Mathf.Max(1, maxCount));
        Transform parent = template.parent;
        while (arms.Count < count)
        {
            Transform arm = Instantiate(template, parent);
            arms.Add(arm);
            arm.GetComponentsInChildren(true, receiverBuffer);
            for (int i = 0; i < receiverBuffer.Count; i++)
            {
                armReceivers.Add(receiverBuffer[i]);
            }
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

        for (int i = 0; i < armReceivers.Count; i++)
        {
            armReceivers[i].ApplyUpgrades(upgrades, definition);
        }
    }
}
