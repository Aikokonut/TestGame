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
    private SerializedProperty branchRootProp;
    private SerializedProperty effectsProp;

    private readonly List<TrapDefinition> targets = new List<TrapDefinition>();
    private readonly List<string> tags = new List<string>();
    private readonly List<UpgradeIssue> issues = new List<UpgradeIssue>();
    private GUIStyle richStyle;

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
        branchRootProp = serializedObject.FindProperty("isBranchRoot");
        effectsProp = serializedObject.FindProperty("effects");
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

        if (serializedObject.ApplyModifiedProperties())
        {
            TrapEditorUtility.CollectTargets(upgrade, targets);
        }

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
        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.PropertyField(branchProp, new GUIContent("Branch", "Fire, Ice, ... Only one branch can be chosen per trap."));
        if (branchProp.objectReferenceValue == null)
        {
            if (GUILayout.Button("New", EditorStyles.miniButton, GUILayout.Width(60f)))
            {
                branchProp.objectReferenceValue = TrapEditorUtility.CreateBranch("New Branch");
            }
        }
        else
        {
            branchRootProp.boolValue = GUILayout.Toggle(branchRootProp.boolValue, new GUIContent("Opens", "Tick for the FIRST upgrade of a branch. Buying it locks every other branch on the same trap."), GUILayout.Width(60f));
        }
        EditorGUILayout.EndHorizontal();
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

    private void AddEffect(UpgradeEffectType type)
    {
        int index = effectsProp.arraySize;
        effectsProp.arraySize = index + 1;
        TrapEditorUtility.SetupEffect(effectsProp.GetArrayElementAtIndex(index), type, null);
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
