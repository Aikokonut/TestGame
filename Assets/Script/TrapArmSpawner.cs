using System.Collections.Generic;
using UnityEngine;

public class TrapArmSpawner : MonoBehaviour, ITrapModule
{
    [SerializeField] private Transform template;
    [SerializeField] private int baseCount = 1;
    [SerializeField] private int maxCount = 8;

    private readonly List<Transform> arms = new List<Transform>(8);
    private readonly List<ITrapModule> armModules = new List<ITrapModule>(8);
    private readonly List<ITrapModule> moduleBuffer = new List<ITrapModule>(4);
    private Vector3 templatePosition;
    private Quaternion templateRotation;

    public void Refresh(TrapBaseEntity trap)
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

        int count = trap.GetCount(TrapStat.SpikeCount, baseCount, 1, maxCount);
        Transform parent = template.parent;
        while (arms.Count < count)
        {
            Transform arm = Instantiate(template, parent);
            arms.Add(arm);
            arm.GetComponentsInChildren(true, moduleBuffer);
            for (int i = 0; i < moduleBuffer.Count; i++)
            {
                armModules.Add(moduleBuffer[i]);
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

        for (int i = 0; i < armModules.Count; i++)
        {
            armModules[i].Refresh(trap);
        }
    }
}
