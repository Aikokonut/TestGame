using System.Globalization;
using System.Text;

public static class UpgradeText
{
    private static readonly StringBuilder Builder = new StringBuilder(128);

    public static string GetStatName(TrapStat stat)
    {
        string raw = stat.ToString();
        Builder.Length = 0;
        for (int i = 0; i < raw.Length; i++)
        {
            char c = raw[i];
            if (i > 0 && char.IsUpper(c))
            {
                Builder.Append(' ');
            }
            Builder.Append(c);
        }
        return Builder.ToString();
    }

    public static string GetStatHint(TrapStat stat)
    {
        switch (stat)
        {
            case TrapStat.Damage: return "Damage dealt per hit.";
            case TrapStat.Speed: return "How fast the trap moves or spins.";
            case TrapStat.Range: return "How far projectiles fly before disappearing.";
            case TrapStat.Radius: return "Size of an area effect, e.g. explosion radius.";
            case TrapStat.Duration: return "How many seconds an effect lasts.";
            case TrapStat.Cooldown: return "Seconds between shots. Lower = shoots faster (use a negative value to speed up).";
            case TrapStat.SpikeCount: return "Number of arms (spikes, fire lines, flail heads). Extra arms are really spawned and spread evenly.";
            case TrapStat.AmmoCount: return "Projectiles fired per shot (2 = double shot).";
            case TrapStat.ProjectileSpeed: return "How fast projectiles fly.";
            case TrapStat.TickDamage: return "Damage per burn tick.";
            case TrapStat.TickInterval: return "Seconds between burn ticks. Lower = burns faster.";
            case TrapStat.Slow: return "Slow amount in %. 100 = frozen.";
            case TrapStat.Chance: return "Chance in % (0-100) for the effect to happen.";
            case TrapStat.Force: return "How hard bots are pushed.";
            case TrapStat.Scale: return "Size multiplier. 1 = normal, 1.5 = 50% bigger.";
            default: return string.Empty;
        }
    }

    public static bool IsWholeNumber(TrapStat stat)
    {
        return stat == TrapStat.SpikeCount || stat == TrapStat.AmmoCount;
    }

    public static string GetFeatureName(TrapFeature feature)
    {
        if (feature == null)
        {
            return "(none)";
        }
        return string.IsNullOrEmpty(feature.DisplayName) ? feature.name : feature.DisplayName;
    }

    public static string GetTrapName(TrapDefinition trap)
    {
        if (trap == null)
        {
            return "(no trap)";
        }
        return string.IsNullOrEmpty(trap.DisplayName) ? trap.name : trap.DisplayName;
    }

    public static string GetBranchName(UpgradeBranch branch)
    {
        return branch != null ? branch.DisplayName : "(none)";
    }

    public static string FormatValue(float value)
    {
        return value.ToString("0.##", CultureInfo.InvariantCulture);
    }

    public static string DescribeTarget(UpgradeData upgrade)
    {
        switch (upgrade.TargetMode)
        {
            case UpgradeTargetMode.OneTrap:
                return GetTrapName(upgrade.TargetTrap);
            case UpgradeTargetMode.TrapsWithTag:
                return "traps tagged '" + upgrade.TargetTag + "'";
            case UpgradeTargetMode.TrapCategory:
                return upgrade.TargetCategory + " traps";
            default:
                return "all traps";
        }
    }

    public static string Describe(UpgradeEffect effect)
    {
        if (effect == null)
        {
            return string.Empty;
        }
        if (effect.Type == UpgradeEffectType.UnlockFeature)
        {
            return "Unlock " + GetFeatureName(effect.Feature);
        }
        string sign = effect.Value >= 0f ? "+" : string.Empty;
        string unit = effect.Mode == StatModifierMode.Percent ? "%" : string.Empty;
        string owner = effect.Feature != null ? GetFeatureName(effect.Feature) + " " : string.Empty;
        return owner + GetStatName(effect.Stat) + " " + sign + FormatValue(effect.Value) + unit;
    }

    public static string Summarize(UpgradeData upgrade)
    {
        StringBuilder builder = new StringBuilder(64);
        for (int i = 0; i < upgrade.EffectCount; i++)
        {
            UpgradeEffect effect = upgrade.GetEffect(i);
            if (effect == null)
            {
                continue;
            }
            if (builder.Length > 0)
            {
                builder.Append(", ");
            }
            builder.Append(Describe(effect));
        }
        return builder.ToString();
    }

    public static string Format(UpgradeData upgrade)
    {
        string template = upgrade.DescriptionTemplate;
        if (string.IsNullOrEmpty(template))
        {
            return Summarize(upgrade);
        }
        string text = template.Replace("{target}", DescribeTarget(upgrade));
        for (int i = 0; i < upgrade.EffectCount; i++)
        {
            UpgradeEffect effect = upgrade.GetEffect(i);
            if (effect == null)
            {
                continue;
            }
            string value = FormatValue(effect.Value);
            string stat = GetStatName(effect.Stat);
            string feature = GetFeatureName(effect.Feature);
            string index = (i + 1).ToString(CultureInfo.InvariantCulture);
            text = text.Replace("{value" + index + "}", value).Replace("{stat" + index + "}", stat).Replace("{feature" + index + "}", feature);
            if (i == 0)
            {
                text = text.Replace("{value}", value).Replace("{stat}", stat).Replace("{feature}", feature);
            }
        }
        return text;
    }
}
