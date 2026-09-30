using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(BotSpawner))]
public class BotSpawnerEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        BotSpawner spawner = (BotSpawner)target;
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Active Bots", spawner.ActiveCount.ToString());

        using (new EditorGUI.DisabledScope(!Application.isPlaying))
        {
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Spawn"))
            {
                spawner.Spawn();
            }
            if (GUILayout.Button("Clear"))
            {
                spawner.Clear();
            }
            EditorGUILayout.EndHorizontal();
        }
    }

    public override bool RequiresConstantRepaint()
    {
        return Application.isPlaying;
    }
}
