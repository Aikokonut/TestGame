using UnityEngine;

[CreateAssetMenu(menuName = "Traps/Features/Stat Boost (Extra Arm, Big and Slow)", fileName = "StatBoostFeature")]
public class StatBoostFeature : TrapFeature
{
    [SerializeField] private TrapStatModifier[] modifiers = new TrapStatModifier[0];

    public override string Behaviour
    {
        get { return "While unlocked: changes the trap's own stats using the Modifiers list (e.g. Spike Count +1 adds an arm, Scale +60% makes it bigger, Speed -40% makes it slower)."; }
    }

    public int ModifierCount
    {
        get { return modifiers.Length; }
    }

    public TrapStatModifier GetModifier(int index)
    {
        return modifiers[index];
    }

    public override void ModifyStat(TrapStat stat, ref float flat, ref float percent)
    {
        for (int i = 0; i < modifiers.Length; i++)
        {
            modifiers[i].Accumulate(stat, ref flat, ref percent);
        }
    }
}
