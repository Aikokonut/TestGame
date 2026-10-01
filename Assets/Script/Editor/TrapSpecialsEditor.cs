using System;
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(TrapSpecials))]
public class TrapSpecialsEditor : Editor
{
    private SerializedProperty specials;
    private GenericMenu.MenuFunction2 onTypeSelected;

    private void OnEnable()
    {
        specials = serializedObject.FindProperty("specials");
        onTypeSelected = OnTypeSelected;
    }

    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        EditorGUILayout.HelpBox("Each special needs a Trap Feature. Use Tools > Trap Upgrades to sell it in the shop.", MessageType.Info);

        int removeIndex = -1;
        for (int i = 0; i < specials.arraySize; i++)
        {
            SerializedProperty element = specials.GetArrayElementAtIndex(i);
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField(TrapSpecialEditorUtility.GetLabel(element), EditorStyles.boldLabel);
            if (GUILayout.Button("X", GUILayout.Width(22f)))
            {
                removeIndex = i;
            }
            EditorGUILayout.EndHorizontal();
            TrapSpecialEditorUtility.DrawFields(element);
            EditorGUILayout.EndVertical();
        }

        if (removeIndex >= 0)
        {
            specials.GetArrayElementAtIndex(removeIndex).managedReferenceValue = null;
            specials.DeleteArrayElementAtIndex(removeIndex);
        }

        if (GUILayout.Button("+ Add Special"))
        {
            TrapSpecialEditorUtility.ShowTypeMenu(onTypeSelected);
        }

        serializedObject.ApplyModifiedProperties();
    }

    private void OnTypeSelected(object userData)
    {
        serializedObject.Update();
        Undo.RecordObject(target, "Add Special");
        TrapSpecialEditorUtility.AddSpecial(serializedObject, (Type)userData, null);
        EditorUtility.SetDirty(target);
    }
}
