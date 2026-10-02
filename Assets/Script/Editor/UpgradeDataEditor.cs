using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(UpgradeData))]
public class UpgradeDataEditor : Editor
{
    private const int MaxPreviewTraps = 6;

    private static readonly GUIContent[] TargetOptions =
    {
        new GUIContent("One trap"),
        new GUIContent("Traps with a tag"),
        new GUIContent("Traps of a category"),
        new GUIContent("All traps")
    };

    private SerializedProperty idProp;
    private SerializedProperty nameProp;
    private SerializedProperty descriptionProp;
    private SerializedProperty iconProp;
    private SerializedProperty costProp;
    private SerializedProperty targetModeProp;
    private SerializedProperty targetTrapProp;
    private SerializedProperty targetTagProp;
    private SerializedProperty targetCategoryProp;
    private SerializedProperty requiresProp;
    private SerializedProperty branchProp;
    private SerializedProperty branchRootProp;
    private SerializedProperty excludesProp;
    private SerializedProperty effectsProp;

    private readonly List<TrapDefinition> targets = new List<TrapDefinition>();
    private readonly List<string> tags = new List<string>();
    private readonly List<UpgradeIssue> issues = new List<UpgradeIssue>();
    private GUIStyle richStyle;

    private void OnEnable()
    {
        idProp = serializedObject.FindProperty("id");
        nameProp = serializedObject.FindProperty("displayName");
        descriptionProp = serializedObject.FindProperty("description");
        iconProp = serializedObject.FindProperty("icon");
        costProp = serializedObject.FindProperty("cost");
        targetModeProp = serializedObject.FindProperty("targetMode");
        targetTrapProp = serializedObject.FindProperty("targetTrap");
        targetTagProp = serializedObject.FindProperty("targetTag");
        targetCategoryProp = serializedObject.FindProperty("targetCategory");
        requiresProp = serializedObject.FindProperty("requires");
        branchProp = serializedObject.FindProperty("branch");
        branchRootProp = serializedObject.FindProperty("isBranchRoot");
        excludesProp = serializedObject.FindProperty("excludes");
        effectsProp = serializedObject.FindProperty("effects");
    }

    public override void OnInspectorGUI()
    {
        UpgradeData upgrade = (UpgradeData)target;
        serializedObject.Update();
        TrapEditorUtility.CollectTargets(upgrade, targets);

        TrapEditorUtility.DrawBanner(upgrade.DisplayName, GetSubtitle(upgrade), TrapEditorUtility.GetUpgradeColor(upgrade));

        DrawBasics(upgrade);
        DrawTarget(upgrade);
        DrawEffects();
        DrawPath();
        DrawShopText(upgrade);

        if (serializedObject.ApplyModifiedProperties())
        {
            TrapEditorUtility.CollectTargets(upgrade, targets);
        }

        TrapEditorUtility.DrawSection("Check", "Problems are listed here. Most of them have a Fix button.");
        UpgradeValidator.Collect(upgrade, issues);
        if (UpgradeValidator.DrawIssues(upgrade, issues))
        {
            GUIUtility.ExitGUI();
        }

        TrapEditorUtility.DrawSection("Preview", "What changes on each trap after buying ONLY this upgrade.");
        DrawPreview(upgrade);
    }

    private void DrawBasics(UpgradeData upgrade)
    {
        TrapEditorUtility.DrawSection("1. Basic Info", "What the player sees in the shop.");
        EditorGUILayout.PropertyField(nameProp, new GUIContent("Name"));
        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.PropertyField(idProp, new GUIContent("Save ID", "Stored in save files. Do not change it after release."));
        if (GUILayout.Button("Generate", EditorStyles.miniButton, GUILayout.Width(64f)))
        {
            idProp.stringValue = TrapEditorUtility.MakeUniqueId(TrapEditorUtility.MakeId(TrapEditorUtility.GetIdPrefix(upgrade), nameProp.stringValue), upgrade);
        }
        EditorGUILayout.EndHorizontal();
        EditorGUILayout.PropertyField(iconProp);
        EditorGUILayout.PropertyField(costProp, new GUIContent("Price"));
    }

    private void DrawTarget(UpgradeData upgrade)
    {
        TrapEditorUtility.DrawSection("2. Who Gets It", "Which traps this upgrade affects. The shop only offers it when one of these traps is in the level.");
        targetModeProp.intValue = EditorGUILayout.Popup(new GUIContent("Target"), targetModeProp.intValue, TargetOptions);
        switch ((UpgradeTargetMode)targetModeProp.intValue)
        {
            case UpgradeTargetMode.OneTrap:
                EditorGUILayout.PropertyField(targetTrapProp, new GUIContent("Trap"));
                break;
            case UpgradeTargetMode.TrapsWithTag:
                DrawTagField();
                break;
            case UpgradeTargetMode.TrapCategory:
                EditorGUILayout.PropertyField(targetCategoryProp, new GUIContent("Category"));
                break;
        }
        if (targets.Count > 0)
        {
            EditorGUILayout.HelpBox("Affects: " + TrapEditorUtility.JoinTrapNames(targets), MessageType.None);
        }
    }

    private void DrawTagField()
    {
        TrapEditorUtility.CollectTags(tags);
        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.PropertyField(targetTagProp, new GUIContent("Tag"));
        if (tags.Count > 0)
        {
            GUIContent[] options = new GUIContent[tags.Count + 1];
            options[0] = new GUIContent("Pick...");
            for (int i = 0; i < tags.Count; i++)
            {
                options[i + 1] = new GUIContent(tags[i]);
            }
            int picked = EditorGUILayout.Popup(0, options, GUILayout.Width(80f));
            if (picked > 0)
            {
                targetTagProp.stringValue = tags[picked - 1];
            }
        }
        EditorGUILayout.EndHorizontal();
    }

    private void DrawEffects()
    {
        TrapEditorUtility.DrawSection("3. Effects", "What buying it does. One upgrade can change stats AND unlock features.");
        int removeIndex = -1;
        for (int i = 0; i < effectsProp.arraySize; i++)
        {
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("Effect " + (i + 1), EditorStyles.boldLabel);
            if (GUILayout.Button("Remove", EditorStyles.miniButton, GUILayout.Width(60f)))
            {
                removeIndex = i;
            }
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.PropertyField(effectsProp.GetArrayElementAtIndex(i), GUIContent.none);
            EditorGUILayout.EndVertical();
        }
        if (removeIndex >= 0)
        {
            effectsProp.DeleteArrayElementAtIndex(removeIndex);
        }
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("+ Change a Stat"))
        {
            AddEffect(UpgradeEffectType.ModifyStat);
        }
        if (GUILayout.Button("+ Unlock a Feature"))
        {
            AddEffect(UpgradeEffectType.UnlockFeature);
        }
        EditorGUILayout.EndHorizontal();
    }

    private void AddEffect(UpgradeEffectType type)
    {
        int index = effectsProp.arraySize;
        effectsProp.arraySize = index + 1;
        TrapEditorUtility.SetupEffect(effectsProp.GetArrayElementAtIndex(index), type, null);
    }

    private void DrawPath()
    {
        TrapEditorUtility.DrawSection("4. Upgrade Path (optional)", "Leave empty for a simple upgrade that is always available.");
        EditorGUILayout.PropertyField(requiresProp, new GUIContent("Requires", "The player must own ALL of these first."), true);
        EditorGUILayout.PropertyField(branchProp, new GUIContent("Branch", "Fire, Ice, ... Only one branch can be chosen per trap."));
        if (branchProp.objectReferenceValue != null)
        {
            EditorGUILayout.PropertyField(branchRootProp, new GUIContent("Opens Branch", "Tick for the FIRST upgrade of a branch. Buying it locks every other branch on the same trap."));
            string branchName = ((UpgradeBranch)branchProp.objectReferenceValue).DisplayName;
            EditorGUILayout.HelpBox(branchRootProp.boolValue
                ? "Buying this chooses the " + branchName + " branch. Other branches are locked for the same traps."
                : "Only available after a " + branchName + " upgrade with 'Opens Branch' is owned.", MessageType.None);
        }
        else if (GUILayout.Button("Create New Branch...", EditorStyles.miniButton))
        {
            branchProp.objectReferenceValue = TrapEditorUtility.CreateBranch("New Branch");
        }
        EditorGUILayout.PropertyField(excludesProp, new GUIContent("Excludes", "Owning any of these hides this upgrade (and the other way around)."), true);
    }

    private void DrawShopText(UpgradeData upgrade)
    {
        TrapEditorUtility.DrawSection("5. Shop Text", "Leave empty to write it automatically from the effects.");
        EditorGUILayout.PropertyField(descriptionProp, new GUIContent("Template"), GUILayout.MinHeight(36f));
        EditorGUILayout.LabelField("Placeholders: {target} {value} {stat} {feature}  ({value2} {stat2} ... for effect 2)", EditorStyles.wordWrappedMiniLabel);
        EditorGUILayout.HelpBox("Shop shows: " + UpgradeText.Format(upgrade), MessageType.None);
    }

    private void DrawPreview(UpgradeData upgrade)
    {
        if (targets.Count == 0)
        {
            EditorGUILayout.LabelField("No target traps.", EditorStyles.miniLabel);
            return;
        }
        if (richStyle == null)
        {
            richStyle = new GUIStyle(EditorStyles.label);
            richStyle.richText = true;
            richStyle.wordWrap = true;
        }
        StringBuilder builder = new StringBuilder(256);
        int shown = Mathf.Min(targets.Count, MaxPreviewTraps);
        for (int t = 0; t < shown; t++)
        {
            TrapDefinition trap = targets[t];
            builder.Append("<b>").Append(UpgradeText.GetTrapName(trap)).Append("</b>\n");
            for (int i = 0; i < upgrade.EffectCount; i++)
            {
                AppendEffect(builder, upgrade, trap, upgrade.GetEffect(i));
            }
        }
        if (targets.Count > shown)
        {
            builder.Append("... and ").Append(targets.Count - shown).Append(" more traps");
        }
        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        EditorGUILayout.LabelField(builder.ToString(), richStyle);
        EditorGUILayout.EndVertical();
    }

    private static void AppendEffect(StringBuilder builder, UpgradeData upgrade, TrapDefinition trap, UpgradeEffect effect)
    {
        if (effect == null)
        {
            return;
        }
        if (!effect.IsCompatibleWith(trap))
        {
            builder.Append("    <color=#888888>").Append(UpgradeText.Describe(effect)).Append(" - not supported</color>\n");
            return;
        }
        if (effect.Type == UpgradeEffectType.UnlockFeature)
        {
            builder.Append("    <color=#B58CFF>Unlocks ").Append(UpgradeText.GetFeatureName(effect.Feature)).Append("</color>\n");
            return;
        }
        float baseValue;
        bool known = effect.Feature != null
            ? effect.Feature.TryGetBaseStat(effect.Stat, out baseValue)
            : TrapEditorUtility.TryGetTrapStat(trap, effect.Stat, out baseValue);
        float flat = 0f;
        float percent = 0f;
        upgrade.Accumulate(effect.Feature, effect.Stat, ref flat, ref percent);
        float result = (baseValue + flat) * (1f + percent * 0.01f);
        builder.Append("    <color=#8FB8FF>");
        if (effect.Feature != null)
        {
            builder.Append(UpgradeText.GetFeatureName(effect.Feature)).Append(' ');
        }
        builder.Append(UpgradeText.GetStatName(effect.Stat)).Append(": ");
        builder.Append(known ? UpgradeText.FormatValue(baseValue) : "?").Append("  →  ").Append(UpgradeText.FormatValue(result));
        if (UpgradeText.IsWholeNumber(effect.Stat))
        {
            builder.Append(" (").Append(Mathf.RoundToInt(result)).Append(')');
        }
        builder.Append("</color>\n");
    }

    private static string GetSubtitle(UpgradeData upgrade)
    {
        string text = UpgradeText.DescribeTarget(upgrade) + "   •   $" + upgrade.Cost;
        if (upgrade.Branch != null)
        {
            text += "   •   " + upgrade.Branch.DisplayName + (upgrade.IsBranchRoot ? " (opens branch)" : " branch");
        }
        return text;
    }
}
