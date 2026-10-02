using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

[CustomPropertyDrawer(typeof(UpgradeEffect))]
public class UpgradeEffectDrawer : PropertyDrawer
{
    private static readonly List<TrapDefinition> Targets = new List<TrapDefinition>();
    private static readonly List<TrapFeature> Features = new List<TrapFeature>();
    private static readonly GUIContent[] TypeOptions = { new GUIContent("Change a Stat"), new GUIContent("Unlock a Feature") };
    private static readonly GUIContent[] ModeOptions = { new GUIContent("+ Flat"), new GUIContent("+ %") };
    private static readonly GUIContent TypeLabel = new GUIContent("Effect", "Change a Stat: makes a number bigger/smaller.\nUnlock a Feature: turns on a special (explosion, fire, ...).");
    private static readonly GUIContent ScopeLabel = new GUIContent("Applies To", "The trap itself, or one of its features (e.g. the Explosion's radius).");
    private static readonly GUIContent StatLabel = new GUIContent("Stat");
    private static readonly GUIContent AmountLabel = new GUIContent("Amount", "+ Flat adds the value. + % multiplies.\nFinal = (Base + Flat) x (1 + % / 100).");
    private static readonly GUIContent FeatureLabel = new GUIContent("Feature", "The special this upgrade turns on. Only features listed in the trap's Supported Features appear here.");

    public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
    {
        float step = EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing;
        bool modifyStat = property.FindPropertyRelative("type").intValue == (int)UpgradeEffectType.ModifyStat;
        return step * (modifyStat ? 5 : 3);
    }

    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        EditorGUI.BeginProperty(position, label, property);
        UpgradeData owner = property.serializedObject.targetObject as UpgradeData;
        TrapEditorUtility.CollectTargets(owner, Targets);
        TrapEditorUtility.CollectFeatures(Targets, Features);

        float line = EditorGUIUtility.singleLineHeight;
        float step = line + EditorGUIUtility.standardVerticalSpacing;
        Rect row = new Rect(position.x, position.y, position.width, line);

        SerializedProperty type = property.FindPropertyRelative("type");
        SerializedProperty feature = property.FindPropertyRelative("feature");
        EditorGUI.BeginChangeCheck();
        int pickedType = EditorGUI.Popup(row, TypeLabel, type.intValue, TypeOptions);
        if (EditorGUI.EndChangeCheck())
        {
            type.intValue = pickedType;
            feature.objectReferenceValue = null;
        }

        if (type.intValue == (int)UpgradeEffectType.ModifyStat)
        {
            row.y += step;
            DrawFeaturePopup(row, feature, ScopeLabel, "The trap itself");
            row.y += step;
            DrawStatPopup(row, property.FindPropertyRelative("stat"), feature.objectReferenceValue as TrapFeature);
            row.y += step;
            DrawAmount(row, property.FindPropertyRelative("mode"), property.FindPropertyRelative("value"));
            row.y += step;
            DrawHint(row, UpgradeText.GetStatHint((TrapStat)property.FindPropertyRelative("stat").intValue));
        }
        else
        {
            row.y += step;
            DrawFeaturePopup(row, feature, FeatureLabel, "(choose a feature)");
            row.y += step;
            TrapFeature current = feature.objectReferenceValue as TrapFeature;
            DrawHint(row, current != null ? current.Behaviour : Features.Count == 0 ? "The target trap has no Supported Features yet. Add one on the trap first." : string.Empty);
        }
        EditorGUI.EndProperty();
    }

    private static void DrawFeaturePopup(Rect row, SerializedProperty property, GUIContent label, string noneLabel)
    {
        TrapFeature current = property.objectReferenceValue as TrapFeature;
        bool missing = current != null && !Features.Contains(current);
        int count = Features.Count + (missing ? 2 : 1);
        GUIContent[] options = new GUIContent[count];
        options[0] = new GUIContent(noneLabel);
        for (int i = 0; i < Features.Count; i++)
        {
            options[i + 1] = new GUIContent(UpgradeText.GetFeatureName(Features[i]));
        }
        int selected = current == null ? 0 : Features.IndexOf(current) + 1;
        if (missing)
        {
            options[count - 1] = new GUIContent(UpgradeText.GetFeatureName(current) + "  (not supported by target)");
            selected = count - 1;
        }
        EditorGUI.BeginChangeCheck();
        int picked = EditorGUI.Popup(row, label, selected, options);
        if (EditorGUI.EndChangeCheck() && picked != selected)
        {
            property.objectReferenceValue = picked == 0 ? null : picked <= Features.Count ? Features[picked - 1] : current;
        }
    }

    private static void DrawStatPopup(Rect row, SerializedProperty property, TrapFeature scope)
    {
        string[] names = property.enumDisplayNames;
        GUIContent[] options = new GUIContent[names.Length];
        for (int i = 0; i < names.Length; i++)
        {
            TrapStat stat = (TrapStat)i;
            bool used = scope != null ? HasFeatureStat(scope, stat) : AnyTargetUses(stat);
            options[i] = new GUIContent(used ? names[i] : names[i] + "   (not used)", UpgradeText.GetStatHint(stat));
        }
        EditorGUI.BeginChangeCheck();
        int picked = EditorGUI.Popup(row, StatLabel, property.intValue, options);
        if (EditorGUI.EndChangeCheck())
        {
            property.intValue = picked;
        }
    }

    private static void DrawAmount(Rect row, SerializedProperty mode, SerializedProperty value)
    {
        Rect field = EditorGUI.PrefixLabel(row, AmountLabel);
        int indent = EditorGUI.indentLevel;
        EditorGUI.indentLevel = 0;
        Rect modeRect = new Rect(field.x, field.y, 70f, field.height);
        Rect valueRect = new Rect(field.x + 74f, field.y, Mathf.Max(40f, field.width - 74f), field.height);
        EditorGUI.BeginChangeCheck();
        int pickedMode = EditorGUI.Popup(modeRect, mode.intValue, ModeOptions);
        if (EditorGUI.EndChangeCheck())
        {
            mode.intValue = pickedMode;
        }
        EditorGUI.PropertyField(valueRect, value, GUIContent.none);
        EditorGUI.indentLevel = indent;
    }

    private static void DrawHint(Rect row, string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return;
        }
        Rect field = new Rect(row.x + EditorGUIUtility.labelWidth, row.y, row.width - EditorGUIUtility.labelWidth, row.height);
        EditorGUI.LabelField(field, new GUIContent(text, text), EditorStyles.miniLabel);
    }

    private static bool HasFeatureStat(TrapFeature feature, TrapStat stat)
    {
        float value;
        return feature.TryGetBaseStat(stat, out value);
    }

    private static bool AnyTargetUses(TrapStat stat)
    {
        for (int i = 0; i < Targets.Count; i++)
        {
            if (TrapEditorUtility.UsesStat(Targets[i], stat))
            {
                return true;
            }
        }
        return Targets.Count == 0;
    }
}
