using System.Collections.Generic;
using UnityEngine;

public class TrapSpecials : MonoBehaviour, ITrapUpgradeReceiver
{
    [SerializeReference] private List<TrapSpecial> specials = new List<TrapSpecial>();

    private readonly List<TrapSpecial> active = new List<TrapSpecial>(4);
    private bool[] unlocked;

    public int Count
    {
        get { return specials.Count; }
    }

    public TrapSpecial Get(int index)
    {
        return specials[index];
    }

    public void ApplyUpgrades(TrapUpgradeSystem upgrades, TrapDefinition definition)
    {
        bool initialize = unlocked == null;
        if (initialize)
        {
            unlocked = new bool[specials.Count];
        }
        active.Clear();
        for (int i = 0; i < specials.Count; i++)
        {
            TrapSpecial special = specials[i];
            if (special == null)
            {
                continue;
            }
            bool isUnlocked = upgrades.HasFeature(definition, special.Feature);
            if (initialize || isUnlocked != unlocked[i])
            {
                unlocked[i] = isUnlocked;
                if (isUnlocked)
                {
                    special.OnUnlocked();
                }
                else
                {
                    special.OnLocked();
                }
            }
            if (isUnlocked)
            {
                active.Add(special);
            }
        }
    }

    public void OnHit(Bot bot)
    {
        for (int i = 0; i < active.Count; i++)
        {
            active[i].OnHit(bot);
        }
    }
}
