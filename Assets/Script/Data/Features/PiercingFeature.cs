using UnityEngine;

[CreateAssetMenu(menuName = "Traps/Features/Piercing Rounds", fileName = "PiercingFeature")]
public class PiercingFeature : TrapFeature
{
    private static readonly TrapStat[] Stats = { TrapStat.Damage };

    public override string Behaviour
    {
        get { return "Gun traps only. Bullets pass through every bot until they hit a wall or reach their range. Damage = bullet damage change in % (-40 = 40% less damage)."; }
    }

    public override TrapStat[] RequiredStats
    {
        get { return Stats; }
    }

    public override float GetDefaultValue(TrapStat stat)
    {
        return -40f;
    }

    public override void ModifyShot(TrapBaseEntity trap, ref ShotPattern shot)
    {
        shot.Pierce = true;
        shot.Damage *= Mathf.Max(0f, 1f + trap.GetFeatureStat(this, TrapStat.Damage) * 0.01f);
    }
}
