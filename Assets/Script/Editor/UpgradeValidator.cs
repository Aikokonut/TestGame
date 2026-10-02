using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public enum UpgradeFix
{
    None,
    AutoId,
    AddToDatabase,
    AddFeatureToTrap,
    AddStatToTrap,
    AddUnlockRequirement,
    AddFeatureStats
}

public class UpgradeIssue
{
    private readonly MessageType type;
    private readonly string text;
    private readonly UpgradeFix fix;
    private readonly TrapDefinition trap;
    private readonly TrapFeature feature;
    private readonly TrapStat stat;
    private readonly UpgradeData other;

    public UpgradeIssue(MessageType type, string text, UpgradeFix fix, TrapDefinition trap, TrapFeature feature, TrapStat stat, UpgradeData other)
    {
        this.type = type;
        this.text = text;
        this.fix = fix;
        this.trap = trap;
        this.feature = feature;
        this.stat = stat;
        this.other = other;
    }

    public MessageType Type
    {
        get { return type; }
    }

    public string Text
    {
        get { return text; }
    }

    public UpgradeFix Fix
    {
        get { return fix; }
    }

    public TrapDefinition Trap
    {
        get { return trap; }
    }

    public TrapFeature Feature
    {
        get { return feature; }
    }

    public TrapStat Stat
    {
        get { return stat; }
    }

    public UpgradeData Other
    {
        get { return other; }
    }
}

public static class UpgradeValidator
{
    private static readonly List<TrapDefinition> Targets = new List<TrapDefinition>();
    private static readonly List<TrapDefinition> Missing = new List<TrapDefinition>();
    private static readonly List<UpgradeIssue> Buffer = new List<UpgradeIssue>();

    public static int CountProblems(UpgradeData upgrade)
    {
        Collect(upgrade, Buffer);
        int count = 0;
        for (int i = 0; i < Buffer.Count; i++)
        {
            if (Buffer[i].Type == MessageType.Error || Buffer[i].Type == MessageType.Warning)
            {
                count++;
            }
        }
        return count;
    }

    public static bool HasErrors(UpgradeData upgrade)
    {
        Collect(upgrade, Buffer);
        for (int i = 0; i < Buffer.Count; i++)
        {
            if (Buffer[i].Type == MessageType.Error)
            {
                return true;
            }
        }
        return false;
    }

    public static void Collect(UpgradeData upgrade, List<UpgradeIssue> results)
    {
        results.Clear();
        if (upgrade == null)
        {
            return;
        }
        TrapEditorUtility.CollectTargets(upgrade, Targets);
        CheckBasics(upgrade, results);
        CheckTarget(upgrade, results);
        CheckEffects(upgrade, results);
        CheckPath(upgrade, results);
    }

    public static bool DrawIssues(UpgradeData upgrade, List<UpgradeIssue> issues)
    {
        if (issues.Count == 0)
        {
            EditorGUILayout.HelpBox("Everything looks good. This upgrade is ready for the shop.", MessageType.Info);
            return false;
        }
        for (int i = 0; i < issues.Count; i++)
        {
            UpgradeIssue issue = issues[i];
            EditorGUILayout.HelpBox(issue.Text, issue.Type);
            if (issue.Fix != UpgradeFix.None && GUILayout.Button(GetFixLabel(issue)))
            {
                ApplyFix(upgrade, issue);
                return true;
            }
        }
        return false;
    }

    private static void CheckBasics(UpgradeData upgrade, List<UpgradeIssue> results)
    {
        UpgradeData other;
        if (string.IsNullOrEmpty(upgrade.Id))
        {
            Add(results, MessageType.Error, "ID is empty. The shop ignores upgrades without an ID.", UpgradeFix.AutoId);
        }
        else if (TrapEditorUtility.IsIdTaken(upgrade.Id, upgrade, out other))
        {
            Add(results, MessageType.Error, "ID '" + upgrade.Id + "' is also used by '" + other.DisplayName + "'. Every upgrade needs its own ID.", UpgradeFix.AutoId);
        }
        if (TrapEditorUtility.Databases.Count == 0)
        {
            Add(results, MessageType.Warning, "There is no Upgrade Database yet. Create one: Create > Traps > Upgrade Database.", UpgradeFix.None);
        }
        else if (!TrapEditorUtility.IsInAnyDatabase(upgrade))
        {
            Add(results, MessageType.Warning, "Not in the Upgrade Database, so it never shows up in the shop.", UpgradeFix.AddToDatabase);
        }
    }

    private static void CheckTarget(UpgradeData upgrade, List<UpgradeIssue> results)
    {
        if (upgrade.TargetMode == UpgradeTargetMode.OneTrap && upgrade.TargetTrap == null)
        {
            Add(results, MessageType.Error, "Pick the trap this upgrade is for (step 2).", UpgradeFix.None);
            return;
        }
        if (upgrade.TargetMode == UpgradeTargetMode.TrapsWithTag && string.IsNullOrEmpty(upgrade.TargetTag))
        {
            Add(results, MessageType.Error, "Type the tag this upgrade looks for, e.g. 'spike' (step 2).", UpgradeFix.None);
            return;
        }
        if (Targets.Count == 0)
        {
            Add(results, MessageType.Warning, "No trap matches this target, so it is never sold.", UpgradeFix.None);
        }
    }

    private static void CheckEffects(UpgradeData upgrade, List<UpgradeIssue> results)
    {
        if (upgrade.EffectCount == 0)
        {
            Add(results, MessageType.Warning, "No effects yet. Buying it does nothing (step 3).", UpgradeFix.None);
            return;
        }
        for (int i = 0; i < upgrade.EffectCount; i++)
        {
            UpgradeEffect effect = upgrade.GetEffect(i);
            if (effect == null)
            {
                continue;
            }
            string label = "Effect " + (i + 1) + " (" + UpgradeText.Describe(effect) + "): ";
            if (effect.Type == UpgradeEffectType.UnlockFeature)
            {
                CheckUnlock(upgrade, effect, label, results);
            }
            else
            {
                CheckStat(upgrade, effect, label, results);
            }
        }
    }

    private static void CheckUnlock(UpgradeData upgrade, UpgradeEffect effect, string label, List<UpgradeIssue> results)
    {
        TrapFeature feature = effect.Feature;
        if (feature == null)
        {
            Add(results, MessageType.Error, label + "choose which feature to unlock.", UpgradeFix.None);
            return;
        }
        CheckFeatureSupport(feature, label, results);
        if (TrapEditorUtility.CountMissingFeatureStats(feature) > 0)
        {
            results.Add(new UpgradeIssue(MessageType.Warning, label + "'" + UpgradeText.GetFeatureName(feature) + "' is missing some of the stats it needs.", UpgradeFix.AddFeatureStats, null, feature, TrapStat.Damage, null));
        }
    }

    private static void CheckStat(UpgradeData upgrade, UpgradeEffect effect, string label, List<UpgradeIssue> results)
    {
        if (Mathf.Approximately(effect.Value, 0f))
        {
            Add(results, MessageType.Warning, label + "the amount is 0, so it changes nothing.", UpgradeFix.None);
        }
        TrapFeature feature = effect.Feature;
        if (feature == null)
        {
            Missing.Clear();
            for (int i = 0; i < Targets.Count; i++)
            {
                if (!TrapEditorUtility.UsesStat(Targets[i], effect.Stat))
                {
                    Missing.Add(Targets[i]);
                }
            }
            string statName = UpgradeText.GetStatName(effect.Stat);
            if (Missing.Count > 0 && Missing.Count == Targets.Count)
            {
                TrapDefinition fixTrap = Targets.Count == 1 ? Targets[0] : null;
                results.Add(new UpgradeIssue(MessageType.Warning, label + "no target trap uses " + statName + ". Add it to the trap's Base Stats, or pick another stat.", fixTrap != null ? UpgradeFix.AddStatToTrap : UpgradeFix.None, fixTrap, null, effect.Stat, null));
            }
            else if (Missing.Count > 0)
            {
                Add(results, MessageType.Info, label + "ignored by " + TrapEditorUtility.JoinTrapNames(Missing) + " (they do not use " + statName + ").", UpgradeFix.None);
            }
        }
        else
        {
            if (!CheckFeatureSupport(feature, label, results))
            {
                return;
            }
            float baseValue;
            if (!feature.TryGetBaseStat(effect.Stat, out baseValue) && effect.Mode == StatModifierMode.Percent)
            {
                Add(results, MessageType.Warning, label + "'" + UpgradeText.GetFeatureName(feature) + "' has no " + UpgradeText.GetStatName(effect.Stat) + " stat, so a % bonus does nothing. Use Flat, or add the stat to the feature.", UpgradeFix.None);
            }
            if (!TrapEditorUtility.IsUnlockedByChain(upgrade, feature, 0))
            {
                UpgradeData unlocker = TrapEditorUtility.FindUnlocker(feature, upgrade);
                string hint = unlocker != null ? " ('" + unlocker.DisplayName + "' unlocks it)" : " (no upgrade unlocks it yet)";
                results.Add(new UpgradeIssue(MessageType.Warning, label + "'" + UpgradeText.GetFeatureName(feature) + "' must be unlocked first. Add its unlock upgrade to Requires" + hint + ".", unlocker != null ? UpgradeFix.AddUnlockRequirement : UpgradeFix.None, null, feature, effect.Stat, unlocker));
            }
        }
        if (UpgradeText.IsWholeNumber(effect.Stat) && effect.Mode == StatModifierMode.Percent)
        {
            Add(results, MessageType.Info, label + UpgradeText.GetStatName(effect.Stat) + " is a whole number. The result is rounded, so prefer Flat (+1).", UpgradeFix.None);
        }
        if ((effect.Stat == TrapStat.Cooldown || effect.Stat == TrapStat.TickInterval) && effect.Value > 0f)
        {
            Add(results, MessageType.Info, label + "a positive " + UpgradeText.GetStatName(effect.Stat) + " makes it SLOWER. Use a negative value to make it faster.", UpgradeFix.None);
        }
    }

    private static bool CheckFeatureSupport(TrapFeature feature, string label, List<UpgradeIssue> results)
    {
        Missing.Clear();
        for (int i = 0; i < Targets.Count; i++)
        {
            if (!Targets[i].SupportsFeature(feature))
            {
                Missing.Add(Targets[i]);
            }
        }
        string featureName = UpgradeText.GetFeatureName(feature);
        if (Targets.Count > 0 && Missing.Count == Targets.Count)
        {
            TrapDefinition fixTrap = Targets.Count == 1 ? Targets[0] : null;
            results.Add(new UpgradeIssue(MessageType.Error, label + "no target trap supports '" + featureName + "'. Add it to the trap's Supported Features.", fixTrap != null ? UpgradeFix.AddFeatureToTrap : UpgradeFix.None, fixTrap, feature, TrapStat.Damage, null));
            return false;
        }
        if (Missing.Count > 0)
        {
            Add(results, MessageType.Info, label + "only works on traps that support '" + featureName + "'. Ignored by: " + TrapEditorUtility.JoinTrapNames(Missing) + ".", UpgradeFix.None);
        }
        return true;
    }

    private static void CheckPath(UpgradeData upgrade, List<UpgradeIssue> results)
    {
        UpgradeBranch branch = upgrade.Branch;
        for (int i = 0; i < upgrade.RequirementCount; i++)
        {
            UpgradeData requirement = upgrade.GetRequirement(i);
            string label = "Requires " + (i + 1) + ": ";
            if (requirement == null)
            {
                Add(results, MessageType.Warning, label + "empty slot. Remove it or pick an upgrade.", UpgradeFix.None);
                continue;
            }
            if (requirement == upgrade || TrapEditorUtility.RequiresChainContains(requirement, upgrade, 0))
            {
                Add(results, MessageType.Error, label + "'" + requirement.DisplayName + "' creates a loop. This upgrade can never be bought.", UpgradeFix.None);
                continue;
            }
            if (!requirement.SharesTargetWith(upgrade))
            {
                Add(results, MessageType.Warning, label + "'" + requirement.DisplayName + "' is for " + UpgradeText.DescribeTarget(requirement) + ", not the same traps as this upgrade.", UpgradeFix.None);
            }
            if (branch != null && requirement.Branch != null && requirement.Branch != branch)
            {
                Add(results, MessageType.Error, label + "'" + requirement.DisplayName + "' is in the " + requirement.Branch.DisplayName + " branch, this one is in " + branch.DisplayName + ". They can never both be owned.", UpgradeFix.None);
            }
            if (upgrade.Excludes(requirement))
            {
                Add(results, MessageType.Error, label + "'" + requirement.DisplayName + "' is also in Excludes. It can never be bought.", UpgradeFix.None);
            }
        }
        for (int i = 0; i < upgrade.ExcludeCount; i++)
        {
            UpgradeData exclude = upgrade.GetExclude(i);
            if (exclude == null)
            {
                Add(results, MessageType.Warning, "Excludes " + (i + 1) + ": empty slot.", UpgradeFix.None);
            }
            else if (exclude == upgrade)
            {
                Add(results, MessageType.Error, "Excludes " + (i + 1) + ": an upgrade cannot exclude itself.", UpgradeFix.None);
            }
        }
        if (branch != null && !upgrade.IsBranchRoot && !HasBranchRoot(upgrade, branch))
        {
            Add(results, MessageType.Error, "No upgrade opens the " + branch.DisplayName + " branch for these traps. Tick 'Opens Branch' on the first " + branch.DisplayName + " upgrade, otherwise this one can never be bought.", UpgradeFix.None);
        }
    }

    private static bool HasBranchRoot(UpgradeData upgrade, UpgradeBranch branch)
    {
        List<UpgradeData> all = TrapEditorUtility.Upgrades;
        for (int i = 0; i < all.Count; i++)
        {
            UpgradeData candidate = all[i];
            if (candidate.IsBranchRoot && candidate.Branch == branch && candidate.SharesTargetWith(upgrade))
            {
                return true;
            }
        }
        return false;
    }

    private static void Add(List<UpgradeIssue> results, MessageType type, string text, UpgradeFix fix)
    {
        results.Add(new UpgradeIssue(type, text, fix, null, null, TrapStat.Damage, null));
    }

    private static string GetFixLabel(UpgradeIssue issue)
    {
        switch (issue.Fix)
        {
            case UpgradeFix.AutoId: return "Fix: Generate ID";
            case UpgradeFix.AddToDatabase: return "Fix: Add To Upgrade Database";
            case UpgradeFix.AddFeatureToTrap: return "Fix: Add '" + UpgradeText.GetFeatureName(issue.Feature) + "' to " + UpgradeText.GetTrapName(issue.Trap);
            case UpgradeFix.AddStatToTrap: return "Fix: Add " + UpgradeText.GetStatName(issue.Stat) + " to " + UpgradeText.GetTrapName(issue.Trap) + " Base Stats";
            case UpgradeFix.AddUnlockRequirement: return "Fix: Require '" + issue.Other.DisplayName + "'";
            case UpgradeFix.AddFeatureStats: return "Fix: Add Missing Stats To '" + UpgradeText.GetFeatureName(issue.Feature) + "'";
            default: return "Fix";
        }
    }

    private static void ApplyFix(UpgradeData upgrade, UpgradeIssue issue)
    {
        switch (issue.Fix)
        {
            case UpgradeFix.AutoId:
                SerializedObject data = new SerializedObject(upgrade);
                data.FindProperty("id").stringValue = TrapEditorUtility.MakeUniqueId(TrapEditorUtility.MakeId(TrapEditorUtility.GetIdPrefix(upgrade), upgrade.DisplayName), upgrade);
                data.ApplyModifiedProperties();
                break;
            case UpgradeFix.AddToDatabase:
                TrapEditorUtility.AddToDatabase(TrapEditorUtility.FirstDatabase, upgrade);
                break;
            case UpgradeFix.AddFeatureToTrap:
                TrapEditorUtility.AddFeatureToTrap(issue.Trap, issue.Feature);
                break;
            case UpgradeFix.AddStatToTrap:
                float value;
                if (!TrapEditorUtility.TryGetPrefabStat(issue.Trap, issue.Stat, out value))
                {
                    value = 1f;
                }
                TrapEditorUtility.AddBaseStat(issue.Trap, issue.Stat, value);
                break;
            case UpgradeFix.AddUnlockRequirement:
                TrapEditorUtility.AddRequirement(upgrade, issue.Other);
                break;
            case UpgradeFix.AddFeatureStats:
                TrapEditorUtility.AddMissingFeatureStats(issue.Feature);
                break;
        }
        AssetDatabase.SaveAssets();
    }
}
