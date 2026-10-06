using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(UpgradeData))]
public class UpgradeDataEditor : Editor
{
    private const int MaxPreviewTraps = 6;
    private const string PreviewKey = "UpgradeDataEditor.Preview";

    private static readonly GUIContent[] TargetOptions =
    {
        new GUIContent("One trap"),
        new GUIContent("Traps with a tag"),
        new GUIContent("Traps of a category"),
        new GUIContent("All traps")
    };

    private SerializedProperty idProp;
    private SerializedProperty nameProp;
    private SerializedProperty iconProp;
    private SerializedProperty costProp;
    private SerializedProperty targetModeProp;
    private SerializedProperty targetTrapProp;
    private SerializedProperty targetTagProp;
    private SerializedProperty targetCategoryProp;
    private SerializedProperty requiresProp;
    private SerializedProperty branchProp;
    private SerializedProperty effectsProp;
    private SerializedProperty descriptionProp;

    private readonly List<TrapDefinition> targets = new List<TrapDefinition>();
    private readonly List<string> tags = new List<string>();
    private readonly List<UpgradeIssue> issues = new List<UpgradeIssue>();
    private GUIStyle richStyle;
    private GUIStyle descriptionStyle;
    private bool branchChanged;

    private void OnEnable()
    {
        idProp = serializedObject.FindProperty("id");
        nameProp = serializedObject.FindProperty("displayName");
        iconProp = serializedObject.FindProperty("icon");
        costProp = serializedObject.FindProperty("cost");
        targetModeProp = serializedObject.FindProperty("targetMode");
        targetTrapProp = serializedObject.FindProperty("targetTrap");
        targetTagProp = serializedObject.FindProperty("targetTag");
        targetCategoryProp = serializedObject.FindProperty("targetCategory");
        requiresProp = serializedObject.FindProperty("requires");
        branchProp = serializedObject.FindProperty("branch");
        effectsProp = serializedObject.FindProperty("effects");
        descriptionProp = serializedObject.FindProperty("description");
    }

    public override void OnInspectorGUI()
    {
        UpgradeData upgrade = (UpgradeData)target;
        serializedObject.Update();
        TrapEditorUtility.CollectTargets(upgrade, targets);

        TrapEditorUtility.DrawBanner(upgrade.DisplayName, GetSubtitle(upgrade), TrapEditorUtility.GetUpgradeColor(upgrade));
        EditorGUILayout.HelpBox(UpgradeText.Format(upgrade), MessageType.None);

        if (string.IsNullOrEmpty(idProp.stringValue))
        {
            idProp.stringValue = TrapEditorUtility.MakeUniqueId(TrapEditorUtility.MakeId(TrapEditorUtility.GetIdPrefix(upgrade), nameProp.stringValue), upgrade);
        }

        DrawBasics(upgrade);
        DrawEffects();
        DrawSpecialValues(upgrade);
        DrawDescription();

        if (serializedObject.ApplyModifiedProperties())
        {
            TrapEditorUtility.CollectTargets(upgrade, targets);
        }
        if (branchChanged)
        {
            branchChanged = false;
            TrapEditorUtility.MoveToUpgradeFolder(upgrade);
        }

        DrawDescriptionPreview(upgrade);

        UpgradeValidator.Collect(upgrade, issues);
        if (issues.Count > 0)
        {
            TrapEditorUtility.DrawSection("Problems", null);
            if (UpgradeValidator.DrawIssues(upgrade, issues))
            {
                GUIUtility.ExitGUI();
            }
        }

        if (TrapEditorUtility.DrawFoldout(PreviewKey, "Preview"))
        {
            DrawPreview(upgrade);
        }
    }

    private void DrawBasics(UpgradeData upgrade)
    {
        TrapEditorUtility.DrawSection("Info", null);
        EditorGUILayout.PropertyField(nameProp, new GUIContent("Name"));
        EditorGUILayout.PropertyField(costProp, new GUIContent("Price"));
        EditorGUILayout.PropertyField(iconProp);
        DrawTarget();
        DrawBranch();
        DrawRequires(upgrade);
        DrawExclusive(upgrade);
    }

    private void DrawRequires(UpgradeData upgrade)
    {
        if (upgrade.RequirementCount == 0)
        {
            return;
        }
        StringBuilder builder = new StringBuilder(64);
        for (int i = 0; i < upgrade.RequirementCount; i++)
        {
            UpgradeData requirement = upgrade.GetRequirement(i);
            if (requirement == null)
            {
                continue;
            }
            if (builder.Length > 0)
            {
                builder.Append(", ");
            }
            builder.Append(requirement.DisplayName);
        }
        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField(new GUIContent("Requires", "Made with '+' on a box in the tree."), new GUIContent(builder.ToString()));
        if (GUILayout.Button("Clear", EditorStyles.miniButton, GUILayout.Width(60f)))
        {
            requiresProp.ClearArray();
        }
        EditorGUILayout.EndHorizontal();
    }

    private void DrawBranch()
    {
        EditorGUI.BeginChangeCheck();
        DrawBranchFields();
        if (EditorGUI.EndChangeCheck())
        {
            branchChanged = true;
        }
    }

    private void DrawBranchFields()
    {
        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.PropertyField(branchProp, new GUIContent("Branch", "Color and folder only (Fire, Ice...). Use 'Pick only one' to make upgrades exclusive."));
        if (branchProp.objectReferenceValue == null)
        {
            if (GUILayout.Button("New", EditorStyles.miniButton, GUILayout.Width(60f)))
            {
                branchProp.objectReferenceValue = TrapEditorUtility.CreateBranch("New Branch");
            }
        }
        EditorGUILayout.EndHorizontal();
    }

    private void DrawExclusive(UpgradeData upgrade)
    {
        if (upgrade.ExcludeCount == 0)
        {
            EditorGUILayout.LabelField(new GUIContent("Pick Only One", "Link in the tree with the ⇄ button on a box, or right-click a box."), new GUIContent("-"));
            return;
        }
        for (int i = 0; i < upgrade.ExcludeCount; i++)
        {
            UpgradeData other = upgrade.GetExclude(i);
            if (other == null)
            {
                continue;
            }
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField(new GUIContent(i == 0 ? "Pick Only One" : " ", "Link in the tree with the ⇄ button on a box, or right-click a box."), new GUIContent(other.DisplayName));
            if (GUILayout.Button("Unlink", EditorStyles.miniButton, GUILayout.Width(60f)))
            {
                TrapEditorUtility.ToggleExclusive(upgrade, other);
                GUIUtility.ExitGUI();
            }
            EditorGUILayout.EndHorizontal();
        }
    }

    private void DrawTarget()
    {
        EditorGUILayout.BeginHorizontal();
        targetModeProp.intValue = EditorGUILayout.Popup(new GUIContent("Target", "Which traps this upgrade affects. The shop only offers it when one of these traps is in the level."), targetModeProp.intValue, TargetOptions);
        switch ((UpgradeTargetMode)targetModeProp.intValue)
        {
            case UpgradeTargetMode.OneTrap:
                EditorGUILayout.PropertyField(targetTrapProp, GUIContent.none);
                break;
            case UpgradeTargetMode.TrapsWithTag:
                DrawTagField();
                break;
            case UpgradeTargetMode.TrapCategory:
                EditorGUILayout.PropertyField(targetCategoryProp, GUIContent.none);
                break;
        }
        EditorGUILayout.EndHorizontal();
        if (targets.Count > 0 && (UpgradeTargetMode)targetModeProp.intValue != UpgradeTargetMode.OneTrap)
        {
            EditorGUILayout.LabelField("Affects: " + TrapEditorUtility.JoinTrapNames(targets), EditorStyles.wordWrappedMiniLabel);
        }
    }

    private void DrawTagField()
    {
        TrapEditorUtility.CollectTags(tags);
        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.PropertyField(targetTagProp, GUIContent.none);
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
        TrapEditorUtility.DrawSection("Effects", null);
        int removeIndex = -1;
        for (int i = 0; i < effectsProp.arraySize; i++)
        {
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.PropertyField(effectsProp.GetArrayElementAtIndex(i), GUIContent.none);
            if (GUILayout.Button("x", EditorStyles.miniButton, GUILayout.Width(20f)))
            {
                removeIndex = i;
            }
            EditorGUILayout.EndHorizontal();
        }
        if (removeIndex >= 0)
        {
            effectsProp.DeleteArrayElementAtIndex(removeIndex);
        }
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("+ Stat", EditorStyles.miniButton))
        {
            AddEffect(UpgradeEffectType.ModifyStat);
        }
        if (GUILayout.Button("+ Unlock", EditorStyles.miniButton))
        {
            AddEffect(UpgradeEffectType.UnlockFeature);
        }
        EditorGUILayout.EndHorizontal();
    }

    private void DrawSpecialValues(UpgradeData upgrade)
    {
        bool header = false;
        for (int e = 0; e < upgrade.EffectCount; e++)
        {
            UpgradeEffect effect = upgrade.GetEffect(e);
            if (effect == null || effect.Type != UpgradeEffectType.UnlockFeature || effect.Feature == null || effect.Feature.BaseStatCount == 0)
            {
                continue;
            }
            TrapFeature feature = effect.Feature;
            for (int t = 0; t < targets.Count; t++)
            {
                TrapDefinition trap = targets[t];
                if (!trap.SupportsFeature(feature))
                {
                    continue;
                }
                if (!header)
                {
                    TrapEditorUtility.DrawSection("Special Values", "Values of the unlocked special for each trap. Bold = only this trap, others keep the shared value.");
                    header = true;
                }
                EditorGUILayout.LabelField(UpgradeText.GetFeatureName(feature) + "   •   " + UpgradeText.GetTrapName(trap), EditorStyles.miniBoldLabel);
                for (int s = 0; s < feature.BaseStatCount; s++)
                {
                    DrawSpecialValue(trap, feature, feature.GetBaseStatAt(s));
                }
            }
        }
    }

    private static void DrawSpecialValue(TrapDefinition trap, TrapFeature feature, TrapStatValue shared)
    {
        TrapStat stat = shared.Stat;
        float value;
        bool custom = trap.TryGetFeatureStat(feature, stat, out value);
        if (!custom)
        {
            value = shared.Value;
        }
        EditorGUILayout.BeginHorizontal();
        GUIContent label = new GUIContent(UpgradeText.GetStatName(stat), UpgradeText.GetStatHint(stat) + "\nShared value: " + UpgradeText.FormatValue(shared.Value));
        EditorGUILayout.PrefixLabel(label, EditorStyles.numberField, custom ? EditorStyles.boldLabel : EditorStyles.label);
        EditorGUI.BeginChangeCheck();
        float edited = EditorGUILayout.FloatField(value);
        if (EditorGUI.EndChangeCheck())
        {
            if (Mathf.Approximately(edited, shared.Value))
            {
                TrapEditorUtility.ClearFeatureStat(trap, feature, stat);
            }
            else
            {
                TrapEditorUtility.SetFeatureStat(trap, feature, stat, edited);
            }
        }
        using (new EditorGUI.DisabledScope(!custom))
        {
            if (GUILayout.Button(new GUIContent("Reset", "Back to the shared value " + UpgradeText.FormatValue(shared.Value)), EditorStyles.miniButton, GUILayout.Width(50f)))
            {
                TrapEditorUtility.ClearFeatureStat(trap, feature, stat);
                GUI.FocusControl(null);
            }
        }
        EditorGUILayout.EndHorizontal();
    }

    private void AddEffect(UpgradeEffectType type)
    {
        int index = effectsProp.arraySize;
        effectsProp.arraySize = index + 1;
        TrapEditorUtility.SetupEffect(effectsProp.GetArrayElementAtIndex(index), type, null);
    }

    private void DrawDescription()
    {
        TrapEditorUtility.DrawSection("Description", "Leave empty to auto-generate from effects.");
        if (descriptionStyle == null)
        {
            descriptionStyle = new GUIStyle(EditorStyles.textArea);
            descriptionStyle.wordWrap = true;
        }
        EditorGUILayout.LabelField("Description Template");
        descriptionProp.stringValue = EditorGUILayout.TextArea(descriptionProp.stringValue, descriptionStyle, GUILayout.MinHeight(48f));
        EditorGUILayout.HelpBox("Placeholders:\n" +
            "• {value} = Value of the first effect (10, 15, 25...)\n" +
            "• {stat} = Stat of the first effect (Damage, Range, Tick Damage...)\n" +
            "• {feature} = Feature of the first effect (Fire, Ice...)\n" +
            "• {target} = Target (Cannon, all traps...)\n" +
            "• {value2}, {stat2}, {feature2} = Same for effect 2, 3...\n\n" +
            "Example: \"{feature} {stat} +{value}% for {target}\"", MessageType.Info);
    }

    private void DrawDescriptionPreview(UpgradeData upgrade)
    {
        if (richStyle == null)
        {
            richStyle = new GUIStyle(EditorStyles.label);
            richStyle.richText = true;
            richStyle.wordWrap = true;
        }
        StringBuilder builder = new StringBuilder(256);
        builder.Append("<b>").Append(upgrade.DisplayName).Append("</b>\n");
        if (upgrade.Branch != null)
        {
            builder.Append("<color=#").Append(ColorUtility.ToHtmlStringRGB(upgrade.Branch.Color)).Append('>');
            builder.Append(upgrade.Branch.DisplayName).Append(" branch").Append("</color>\n");
        }
        builder.Append("<color=#FFA500>Target: ").Append(UpgradeText.DescribeTarget(upgrade)).Append("   •   $").Append(upgrade.Cost).Append("</color>\n\n");
        builder.Append("Description:\n  ").Append(UpgradeText.Format(upgrade)).Append("\n\n");
        builder.Append("Values:\n");
        for (int i = 0; i < upgrade.EffectCount; i++)
        {
            UpgradeEffect effect = upgrade.GetEffect(i);
            if (effect == null)
            {
                continue;
            }
            int index = i + 1;
            builder.Append("  {value").Append(index).Append("} = ").Append(UpgradeText.FormatValue(effect.Value));
            builder.Append("   {stat").Append(index).Append("} = ").Append(UpgradeText.GetStatName(effect.Stat));
            builder.Append("   {feature").Append(index).Append("} = ").Append(UpgradeText.GetFeatureName(effect.Feature)).Append('\n');
        }
        EditorGUILayout.Space(6f);
        EditorGUILayout.BeginVertical("box");
        EditorGUILayout.LabelField("Description Preview", EditorStyles.boldLabel);
        EditorGUILayout.LabelField(builder.ToString(), richStyle);
        EditorGUILayout.EndVertical();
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
            ? TrapEditorUtility.TryGetFeatureStat(trap, effect.Feature, effect.Stat, out baseValue)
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
            text += "   •   " + upgrade.Branch.DisplayName + " branch";
        }
        return text;
    }
}
