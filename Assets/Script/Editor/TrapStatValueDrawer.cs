using UnityEditor;
using UnityEngine;

[CustomPropertyDrawer(typeof(TrapStatValue))]
public class TrapStatValueDrawer : PropertyDrawer
{
    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        EditorGUI.BeginProperty(position, label, property);
        int indent = EditorGUI.indentLevel;
        EditorGUI.indentLevel = 0;
        SerializedProperty stat = property.FindPropertyRelative("stat");
        float half = position.width * 0.55f;
        Rect statRect = new Rect(position.x, position.y, half - 4f, position.height);
        Rect valueRect = new Rect(position.x + half, position.y, position.width - half, position.height);
        EditorGUI.PropertyField(statRect, stat, new GUIContent(string.Empty, UpgradeText.GetStatHint((TrapStat)stat.intValue)));
        EditorGUI.PropertyField(valueRect, property.FindPropertyRelative("value"), GUIContent.none);
        EditorGUI.indentLevel = indent;
        EditorGUI.EndProperty();
    }
}
