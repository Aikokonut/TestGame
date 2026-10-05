using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

[CustomPropertyDrawer(typeof(UpgradeEffect))]
public class UpgradeEffectDrawer : PropertyDrawer
{
    private const float Gap = 4f;
    private const float TypeWidth = 64f;
    private const float ModeWidth = 40f;
    private const float AmountWidth = 110f;

    private static readonly List<TrapDefinition> Targets = new List<TrapDefinition>();
    private static readonly List<TrapFeature> Features = new List<TrapFeature>();
    private static readonly GUIContent[] TypeOptions =
    {
        new GUIContent("Stat", "Change a Stat: makes a number bigger/smaller."),
        new GUIContent("Unlock", "Unlock a Feature: turns on a special (explosion, fire, ...).")
    };
    private static readonly GUIContent[] ModeOptions =
    {
        new GUIContent("+", "+ Flat adds the value.\nFinal = (Base + Flat) x (1 + % / 100)."),
        new GUIContent("+%", "+ % multiplies.\nFinal = (Base + Flat) x (1 + % / 100).")
    };

    public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
    {
        return EditorGUIUtility.singleLineHeight;
    }

    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        EditorGUI.BeginProperty(position, label, property);
        UpgradeData owner = property.serializedObject.targetObject as UpgradeData;
        TrapEditorUtility.CollectTargets(owner, Targets);
        TrapEditorUtility.CollectFeatures(Targets, Features);

        int indent = EditorGUI.indentLevel;
        EditorGUI.indentLevel = 0;
        float height = EditorGUIUtility.singleLineHeight;
        Rect typeRect = new Rect(position.x, position.y, TypeWidth, height);
        float x = typeRect.xMax + Gap;
        float rest = Mathf.Max(0f, position.xMax - x);

        SerializedProperty type = property.FindPropertyRelative("type");
        SerializedProperty feature = property.FindPropertyRelative("feature");
        EditorGUI.BeginChangeCheck();
        int pickedType = EditorGUI.Popup(typeRect, type.intValue, TypeOptions);
        if (EditorGUI.EndChangeCheck())
        {
            type.intValue = pickedType;
            feature.objectReferenceValue = null;
        }

        if (type.intValue == (int)UpgradeEffectType.ModifyStat)
        {
            bool showScope = Features.Count > 0 || feature.objectReferenceValue != null;
            float remaining = Mathf.Max(0f, rest - AmountWidth - Gap);
            float scopeWidth = showScope ? remaining * 0.45f : 0f;
            if (showScope)
            {
                DrawFeaturePopup(new Rect(x, position.y, scopeWidth - Gap, height), feature, "Trap");
                x += scopeWidth;
            }
            DrawStatPopup(new Rect(x, position.y, remaining - scopeWidth, height), property.FindPropertyRelative("stat"), feature.objectReferenceValue as TrapFeature);
            DrawAmount(new Rect(position.xMax - AmountWidth, position.y, AmountWidth, height), property.FindPropertyRelative("mode"), property.FindPropertyRelative("value"));
        }
        else
        {
            DrawFeaturePopup(new Rect(x, position.y, rest, height), feature, Features.Count == 0 ? "(trap has no features)" : "(choose a feature)");
        }
        EditorGUI.indentLevel = indent;
        EditorGUI.EndProperty();
    }

    private static void DrawFeaturePopup(Rect row, SerializedProperty property, string noneLabel)
    {
        TrapFeature current = property.objectReferenceValue as TrapFeature;
        bool missing = current != null && !Features.Contains(current);
        int count = Features.Count + (missing ? 2 : 1);
        GUIContent[] options = new GUIContent[count];
        options[0] = new GUIContent(noneLabel);
        for (int i = 0; i < Features.Count; i++)
        {
            options[i + 1] = new GUIContent(UpgradeText.GetFeatureName(Features[i]), Features[i].Behaviour);
        }
        int selected = current == null ? 0 : Features.IndexOf(current) + 1;
        if (missing)
        {
            options[count - 1] = new GUIContent(UpgradeText.GetFeatureName(current) + "  (not supported)", current.Behaviour);
            selected = count - 1;
        }
        EditorGUI.BeginChangeCheck();
        int picked = EditorGUI.Popup(row, selected, options);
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
        int picked = EditorGUI.Popup(row, property.intValue, options);
        if (EditorGUI.EndChangeCheck())
        {
            property.intValue = picked;
        }
    }

    private static void DrawAmount(Rect row, SerializedProperty mode, SerializedProperty value)
    {
        Rect modeRect = new Rect(row.x, row.y, ModeWidth, row.height);
        Rect valueRect = new Rect(row.x + ModeWidth + Gap, row.y, Mathf.Max(30f, row.width - ModeWidth - Gap), row.height);
        EditorGUI.BeginChangeCheck();
        int pickedMode = EditorGUI.Popup(modeRect, mode.intValue, ModeOptions);
        if (EditorGUI.EndChangeCheck())
        {
            mode.intValue = pickedMode;
        }
        EditorGUI.PropertyField(valueRect, value, GUIContent.none);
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
