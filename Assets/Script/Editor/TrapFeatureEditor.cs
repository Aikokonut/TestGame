using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(TrapFeature), true)]
public class TrapFeatureEditor : Editor
{
    private static readonly string[] KnownFields = { "m_Script", "displayName", "description", "icon", "baseStats", "attachment" };

    private SerializedProperty nameProp;
    private SerializedProperty descriptionProp;
    private SerializedProperty iconProp;
    private SerializedProperty statsProp;
    private SerializedProperty attachmentProp;

    private readonly List<TrapDefinition> usedBy = new List<TrapDefinition>();
    private readonly List<UpgradeData> unlockedBy = new List<UpgradeData>();
    private readonly List<UpgradeData> modifiedBy = new List<UpgradeData>();

    private void OnEnable()
    {
        nameProp = serializedObject.FindProperty("displayName");
        descriptionProp = serializedObject.FindProperty("description");
        iconProp = serializedObject.FindProperty("icon");
        statsProp = serializedObject.FindProperty("baseStats");
        attachmentProp = serializedObject.FindProperty("attachment");
    }

    public override void OnInspectorGUI()
    {
        TrapFeature feature = (TrapFeature)target;
        serializedObject.Update();

        TrapEditorUtility.DrawBanner(UpgradeText.GetFeatureName(feature), "Feature  •  " + TrapEditorUtility.GetFeatureTypeName(feature.GetType()), TrapEditorUtility.FeatureColor);
        EditorGUILayout.HelpBox(feature.Behaviour, MessageType.None);

        TrapEditorUtility.DrawSection("1. Basic Info", "Name and icon shown in upgrade texts.");
        EditorGUILayout.PropertyField(nameProp, new GUIContent("Name"));
        EditorGUILayout.PropertyField(descriptionProp);
        EditorGUILayout.PropertyField(iconProp);

        TrapEditorUtility.DrawSection("2. Stats", "Starting values of this feature. Upgrades change them with 'Applies To' = this feature.");
        EditorGUILayout.PropertyField(statsProp, new GUIContent("Base Stats"), true);

        TrapEditorUtility.DrawSection("3. Visual Part (optional)", "A prefab added to the trap while this feature is unlocked, e.g. a fire part. It may contain Trap hitboxes.");
        EditorGUILayout.PropertyField(attachmentProp, new GUIContent("Attachment"));

        DrawExtraSettings();

        serializedObject.ApplyModifiedProperties();

        DrawRequiredStats(feature);
        DrawUsage(feature);
    }

    private void DrawExtraSettings()
    {
        SerializedProperty iterator = serializedObject.GetIterator();
        bool first = true;
        bool enterChildren = true;
        while (iterator.NextVisible(enterChildren))
        {
            enterChildren = false;
            if (IsKnown(iterator.name))
            {
                continue;
            }
            if (first)
            {
                TrapEditorUtility.DrawSection("4. Settings", null);
                first = false;
            }
            EditorGUILayout.PropertyField(iterator, true);
        }
    }

    private static void DrawRequiredStats(TrapFeature feature)
    {
        TrapStat[] required = feature.RequiredStats;
        if (required.Length == 0)
        {
            return;
        }
        int missing = TrapEditorUtility.CountMissingFeatureStats(feature);
        if (missing == 0)
        {
            return;
        }
        string names = string.Empty;
        for (int i = 0; i < required.Length; i++)
        {
            float value;
            if (!feature.TryGetBaseStat(required[i], out value))
            {
                names += (names.Length > 0 ? ", " : string.Empty) + UpgradeText.GetStatName(required[i]);
            }
        }
        EditorGUILayout.HelpBox("This feature needs these stats: " + names + ". Without them it does nothing.", MessageType.Error);
        if (GUILayout.Button("Fix: Add Missing Stats"))
        {
            TrapEditorUtility.AddMissingFeatureStats(feature);
            GUIUtility.ExitGUI();
        }
    }

    private void DrawUsage(TrapFeature feature)
    {
        usedBy.Clear();
        List<TrapDefinition> traps = TrapEditorUtility.Traps;
        for (int i = 0; i < traps.Count; i++)
        {
            if (traps[i].SupportsFeature(feature))
            {
                usedBy.Add(traps[i]);
            }
        }
        unlockedBy.Clear();
        modifiedBy.Clear();
        List<UpgradeData> upgrades = TrapEditorUtility.Upgrades;
        for (int i = 0; i < upgrades.Count; i++)
        {
            UpgradeData upgrade = upgrades[i];
            if (upgrade.Unlocks(feature))
            {
                unlockedBy.Add(upgrade);
            }
            else if (Modifies(upgrade, feature))
            {
                modifiedBy.Add(upgrade);
            }
        }

        TrapEditorUtility.DrawSection("Where It Is Used", null);
        if (usedBy.Count == 0)
        {
            EditorGUILayout.HelpBox("No trap supports this feature yet. Open a trap and add it to 'Supported Features'.", MessageType.Warning);
        }
        else
        {
            EditorGUILayout.LabelField("Traps", EditorStyles.miniBoldLabel);
            for (int i = 0; i < usedBy.Count; i++)
            {
                if (GUILayout.Button(UpgradeText.GetTrapName(usedBy[i]), EditorStyles.miniButton))
                {
                    TrapEditorUtility.Ping(usedBy[i]);
                }
            }
        }

        EditorGUILayout.LabelField("Unlocked by", EditorStyles.miniBoldLabel);
        if (unlockedBy.Count == 0)
        {
            EditorGUILayout.HelpBox("No upgrade unlocks this feature, so players can never get it.", MessageType.Warning);
            if (usedBy.Count > 0 && GUILayout.Button("Create Unlock Upgrade For " + UpgradeText.GetTrapName(usedBy[0])))
            {
                TrapEditorUtility.Ping(TrapEditorUtility.CreateUpgrade(UpgradeText.GetFeatureName(feature), usedBy[0], feature, null));
                GUIUtility.ExitGUI();
            }
        }
        DrawUpgradeButtons(unlockedBy);

        if (modifiedBy.Count > 0)
        {
            EditorGUILayout.LabelField("Improved by", EditorStyles.miniBoldLabel);
            DrawUpgradeButtons(modifiedBy);
        }
    }

    private static void DrawUpgradeButtons(List<UpgradeData> list)
    {
        for (int i = 0; i < list.Count; i++)
        {
            if (GUILayout.Button(list[i].DisplayName + "   (" + UpgradeText.Summarize(list[i]) + ")", EditorStyles.miniButton))
            {
                TrapEditorUtility.Ping(list[i]);
            }
        }
    }

    private static bool Modifies(UpgradeData upgrade, TrapFeature feature)
    {
        for (int i = 0; i < upgrade.EffectCount; i++)
        {
            UpgradeEffect effect = upgrade.GetEffect(i);
            if (effect != null && effect.Type == UpgradeEffectType.ModifyStat && effect.Feature == feature)
            {
                return true;
            }
        }
        return false;
    }

    private static bool IsKnown(string fieldName)
    {
        for (int i = 0; i < KnownFields.Length; i++)
        {
            if (KnownFields[i] == fieldName)
            {
                return true;
            }
        }
        return false;
    }
}
