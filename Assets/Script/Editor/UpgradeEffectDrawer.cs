using UnityEditor;
using UnityEngine;

[CustomPropertyDrawer(typeof(UpgradeEffect))]
public class UpgradeEffectDrawer : PropertyDrawer
{
    public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
    {
        float step = EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing;
        if (!property.isExpanded)
        {
            return step;
        }
        bool modifyStat = property.FindPropertyRelative("type").enumValueIndex == (int)UpgradeEffectType.ModifyStat;
        return step * (modifyStat ? 5 : 3);
    }

    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        EditorGUI.BeginProperty(position, label, property);
        float line = EditorGUIUtility.singleLineHeight;
        float step = line + EditorGUIUtility.standardVerticalSpacing;
        Rect row = new Rect(position.x, position.y, position.width, line);
        property.isExpanded = EditorGUI.Foldout(row, property.isExpanded, GetSummary(property), true);
        if (property.isExpanded)
        {
            EditorGUI.indentLevel++;
            SerializedProperty type = property.FindPropertyRelative("type");
            row.y += step;
            EditorGUI.PropertyField(row, type);
            if (type.enumValueIndex == (int)UpgradeEffectType.ModifyStat)
            {
                row.y += step;
                EditorGUI.PropertyField(row, property.FindPropertyRelative("stat"));
                row.y += step;
                EditorGUI.PropertyField(row, property.FindPropertyRelative("mode"));
                row.y += step;
                EditorGUI.PropertyField(row, property.FindPropertyRelative("value"));
            }
            else
            {
                row.y += step;
                EditorGUI.PropertyField(row, property.FindPropertyRelative("feature"));
            }
            EditorGUI.indentLevel--;
        }
        EditorGUI.EndProperty();
    }

    private static string GetSummary(SerializedProperty property)
    {
        SerializedProperty type = property.FindPropertyRelative("type");
        if (type.enumValueIndex == (int)UpgradeEffectType.UnlockFeature)
        {
            TrapFeature feature = property.FindPropertyRelative("feature").objectReferenceValue as TrapFeature;
            return "Unlock " + TrapSpecialEditorUtility.GetFeatureName(feature);
        }
        SerializedProperty stat = property.FindPropertyRelative("stat");
        float value = property.FindPropertyRelative("value").floatValue;
        bool percent = property.FindPropertyRelative("mode").enumValueIndex == (int)StatModifierMode.Percent;
        string statName = stat.enumValueIndex >= 0 && stat.enumValueIndex < stat.enumDisplayNames.Length ? stat.enumDisplayNames[stat.enumValueIndex] : "?";
        return statName + " " + (value >= 0f ? "+" : "") + value.ToString("0.##") + (percent ? "%" : "");
    }
}
