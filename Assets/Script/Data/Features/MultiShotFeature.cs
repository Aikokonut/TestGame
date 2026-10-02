using UnityEngine;

[CreateAssetMenu(menuName = "Traps/Features/Multi Shot (Shotgun, Double Shot)", fileName = "MultiShotFeature")]
public class MultiShotFeature : TrapFeature
{
    private static readonly TrapStat[] Stats = { TrapStat.Chance, TrapStat.AmmoCount, TrapStat.Scale };

    [SerializeField] private bool splitDamage;
    [SerializeField] private float spreadAngle;

    public override string Behaviour
    {
        get { return "Gun traps only. Each shot has Chance % to fire Ammo Count times more bullets. Scale changes bullet size. Split Damage shares the damage between the bullets. Spread Angle > 0 overrides the angle between bullets."; }
    }

    public override TrapStat[] RequiredStats
    {
        get { return Stats; }
    }

    public override float GetDefaultValue(TrapStat stat)
    {
        switch (stat)
        {
            case TrapStat.Chance: return 100f;
            case TrapStat.AmmoCount: return 2f;
            default: return 1f;
        }
    }

    public override void ModifyShot(TrapBaseEntity trap, ref ShotPattern shot)
    {
        float chance = trap.GetFeatureStat(this, TrapStat.Chance);
        if (chance < 100f && Random.value * 100f >= chance)
        {
            return;
        }
        int multiplier = Mathf.Max(1, Mathf.RoundToInt(trap.GetFeatureStat(this, TrapStat.AmmoCount)));
        shot.Count *= multiplier;
        if (splitDamage)
        {
            shot.Damage /= multiplier;
        }
        shot.Scale *= Mathf.Max(0.1f, trap.GetFeatureStat(this, TrapStat.Scale));
        if (spreadAngle > 0f)
        {
            shot.Spread = spreadAngle;
        }
    }
}
