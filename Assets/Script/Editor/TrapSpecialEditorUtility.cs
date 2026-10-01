using System;
using UnityEditor;
using UnityEngine;

public static class TrapSpecialEditorUtility
{
    public static void ShowTypeMenu(GenericMenu.MenuFunction2 onSelected)
    {
        GenericMenu menu = new GenericMenu();
        TypeCache.TypeCollection types = TypeCache.GetTypesDerivedFrom<TrapSpecial>();
        for (int i = 0; i < types.Count; i++)
        {
            Type type = types[i];
            if (type.IsAbstract || type.IsGenericTypeDefinition)
            {
                continue;
            }
            menu.AddItem(new GUIContent(GetTypeName(type)), false, onSelected, type);
        }
        if (menu.GetItemCount() == 0)
        {
            menu.AddDisabledItem(new GUIContent("No special types found"));
        }
        menu.ShowAsContext();
    }

    public static string GetTypeName(Type type)
    {
        return ObjectNames.NicifyVariableName(type.Name);
    }

    public static string GetFeatureName(TrapFeature feature)
    {
        if (feature == null)
        {
            return "(none)";
        }
        return string.IsNullOrEmpty(feature.DisplayName) ? feature.name : feature.DisplayName;
    }

    public static string GetLabel(SerializedProperty element)
    {
        string typeName = element.managedReferenceFullTypename;
        if (string.IsNullOrEmpty(typeName))
        {
            return "Missing Special";
        }
        int split = Mathf.Max(typeName.LastIndexOf(' '), Mathf.Max(typeName.LastIndexOf('.'), typeName.LastIndexOf('/')));
        string label = ObjectNames.NicifyVariableName(typeName.Substring(split + 1));
        SerializedProperty feature = element.FindPropertyRelative("feature");
        if (feature != null && feature.objectReferenceValue != null)
        {
            label += "  [" + GetFeatureName((TrapFeature)feature.objectReferenceValue) + "]";
        }
        return label;
    }

    public static void DrawFields(SerializedProperty element)
    {
        if (string.IsNullOrEmpty(element.managedReferenceFullTypename))
        {
            EditorGUILayout.HelpBox("The special type is missing. Remove this entry.", MessageType.Error);
            return;
        }
        SerializedProperty iterator = element.Copy();
        SerializedProperty end = element.GetEndProperty();
        bool enterChildren = true;
        EditorGUI.indentLevel++;
        while (iterator.NextVisible(enterChildren) && !SerializedProperty.EqualContents(iterator, end))
        {
            EditorGUILayout.PropertyField(iterator, true);
            enterChildren = false;
        }
        EditorGUI.indentLevel--;
    }

    public static SerializedProperty AddSpecial(SerializedObject owner, Type type, TrapFeature feature)
    {
        SerializedProperty list = owner.FindProperty("specials");
        int index = list.arraySize;
        list.arraySize = index + 1;
        list.GetArrayElementAtIndex(index).managedReferenceValue = Activator.CreateInstance(type);
        owner.ApplyModifiedPropertiesWithoutUndo();
        owner.Update();
        SerializedProperty element = owner.FindProperty("specials").GetArrayElementAtIndex(index);
        if (feature != null)
        {
            element.FindPropertyRelative("feature").objectReferenceValue = feature;
            owner.ApplyModifiedPropertiesWithoutUndo();
        }
        return element;
    }
}
