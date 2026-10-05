using System.Collections.Generic;
using UnityEngine;

public class TrapUpgradeLayout : ScriptableObject
{
    [SerializeField] private TrapDefinition trap;
    [SerializeField] private List<UpgradeData> nodeOrder = new List<UpgradeData>();

    public TrapDefinition Trap { get { return trap; } }
    public List<UpgradeData> NodeOrder { get { return nodeOrder; } }
    public bool IsEmpty { get { return nodeOrder.Count == 0; } }

    public void Initialize(TrapDefinition value)
    {
        trap = value;
    }
}
