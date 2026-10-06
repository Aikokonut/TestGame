using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(TrapDefinition))]
public class TrapDefinitionEditor : Editor
{
    private const string PlacementKey = "TrapDefinitionEditor.Placement";
    private const string AdvancedKey = "TrapDefinitionEditor.Advanced";

    private SerializedProperty idProp;
    private SerializedProperty nameProp;
    private SerializedProperty descriptionProp;
    private SerializedProperty iconProp;
    private SerializedProperty prefabProp;
    private SerializedProperty costProp;
    private SerializedProperty footprintProp;
    private SerializedProperty placementProp;
    private SerializedProperty rotateProp;
    private SerializedProperty flipProp;
    private SerializedProperty categoryProp;
    private SerializedProperty tagsProp;
    private SerializedProperty statsProp;
    private SerializedProperty featuresProp;

    private readonly List<TrapStatValue> prefabStats = new List<TrapStatValue>();
    private readonly List<TrapStatValue> missingStats = new List<TrapStatValue>();
    private readonly List<UpgradeData> trapUpgrades = new List<UpgradeData>();
    private GenericMenu.MenuFunction2 onFeatureTypePicked;

    private void OnEnable()
    {
        idProp = serializedObject.FindProperty("id");
        nameProp = serializedObject.FindProperty("displayName");
        descriptionProp = serializedObject.FindProperty("description");
        iconProp = serializedObject.FindProperty("icon");
        prefabProp = serializedObject.FindProperty("prefab");
        costProp = serializedObject.FindProperty("baseCost");
        footprintProp = serializedObject.FindProperty("footprint");
        placementProp = serializedObject.FindProperty("placementRules");
        rotateProp = serializedObject.FindProperty("canRotate");
        flipProp = serializedObject.FindProperty("canFlip");
        categoryProp = serializedObject.FindProperty("category");
        tagsProp = serializedObject.FindProperty("tags");
        statsProp = serializedObject.FindProperty("baseStats");
        featuresProp = serializedObject.FindProperty("features");
        onFeatureTypePicked = OnFeatureTypePicked;
    }

    public override void OnInspectorGUI()
    {
        TrapDefinition trap = (TrapDefinition)target;
        serializedObject.Update();

        TrapEditorUtility.DrawBanner(UpgradeText.GetTrapName(trap), GetSubtitle(trap), TrapEditorUtility.TrapColor);

        TrapEditorUtility.DrawSection("Info", null);
        EditorGUILayout.PropertyField(nameProp, new GUIContent("Name"));
        EditorGUILayout.PropertyField(descriptionProp, new GUIContent("Description", "Shown in the shop under the trap name."));
        EditorGUILayout.PropertyField(iconProp);
        EditorGUILayout.PropertyField(prefabProp);
        EditorGUILayout.PropertyField(costProp, new GUIContent("Price"));
        EditorGUILayout.PropertyField(tagsProp, new GUIContent("Tags", "Free words like 'spike', 'shooter'. Upgrades can target every trap with a tag."), true);

        TrapEditorUtility.DrawSection("Stats", null);
        EditorGUILayout.PropertyField(statsProp, new GUIContent("Base Stats", "Starting numbers of this trap. Upgrades change them."), true);

        TrapEditorUtility.DrawSection("Features", null);
        EditorGUILayout.PropertyField(featuresProp, new GUIContent("Supported Features", "Specials this trap CAN get (fire, explosion, ...). Upgrades unlock them."), true);
        if (GUILayout.Button("+ New Feature...", EditorStyles.miniButton))
        {
            TrapEditorUtility.ShowFeatureTypeMenu(onFeatureTypePicked);
        }

        if (TrapEditorUtility.DrawFoldout(PlacementKey, "Placement"))
        {
            EditorGUILayout.PropertyField(footprintProp, true);
            EditorGUILayout.PropertyField(placementProp, true);
            EditorGUILayout.PropertyField(rotateProp);
            EditorGUILayout.PropertyField(flipProp);
        }

        if (TrapEditorUtility.DrawFoldout(AdvancedKey, "Advanced"))
        {
            EditorGUILayout.PropertyField(idProp, new GUIContent("Save ID", "Stored in save files. Do not change it after release."));
            EditorGUILayout.PropertyField(categoryProp, new GUIContent("Category", "Upgrades can target a whole category."));
        }

        serializedObject.ApplyModifiedProperties();

        DrawStatChecks(trap);
        DrawFeatureStatus(trap);
        DrawUpgrades(trap);
        DrawChecks(trap);
    }

    private void DrawStatChecks(TrapDefinition trap)
    {
        TrapEditorUtility.CollectPrefabStats(trap.Prefab, prefabStats);
        missingStats.Clear();
        for (int i = 0; i < prefabStats.Count; i++)
        {
            if (!trap.HasStat(prefabStats[i].Stat))
            {
                missingStats.Add(prefabStats[i]);
            }
        }
        if (missingStats.Count == 0)
        {
            return;
        }
        string names = string.Empty;
        for (int i = 0; i < missingStats.Count; i++)
        {
            names += (i > 0 ? ", " : string.Empty) + UpgradeText.GetStatName(missingStats[i].Stat) + " " + UpgradeText.FormatValue(missingStats[i].Value);
        }
        EditorGUILayout.HelpBox("Prefab stats not listed: " + names + ".", MessageType.Info);
        if (GUILayout.Button("Add Stats From Prefab", EditorStyles.miniButton))
        {
            for (int i = 0; i < missingStats.Count; i++)
            {
                TrapEditorUtility.AddBaseStat(trap, missingStats[i].Stat, missingStats[i].Value);
            }
            GUIUtility.ExitGUI();
        }
    }

    private void DrawFeatureStatus(TrapDefinition trap)
    {
        for (int i = 0; i < trap.FeatureCount; i++)
        {
            TrapFeature feature = trap.GetFeature(i);
            if (feature == null)
            {
                continue;
            }
            UpgradeData unlocker = FindUnlocker(trap, feature);
            if (unlocker != null)
            {
                continue;
            }
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("⚠ '" + UpgradeText.GetFeatureName(feature) + "' has no unlock upgrade", EditorStyles.miniLabel);
            if (GUILayout.Button("Create", EditorStyles.miniButton, GUILayout.Width(60f)))
            {
                TrapEditorUtility.Ping(TrapEditorUtility.CreateUpgrade(UpgradeText.GetFeatureName(feature), trap, feature, null));
                GUIUtility.ExitGUI();
            }
            EditorGUILayout.EndHorizontal();
        }
    }

    private void DrawUpgrades(TrapDefinition trap)
    {
        TrapEditorUtility.DrawSection("Upgrades", null);
        trapUpgrades.Clear();
        List<UpgradeData> all = TrapEditorUtility.Upgrades;
        for (int i = 0; i < all.Count; i++)
        {
            if (all[i].Targets(trap))
            {
                trapUpgrades.Add(all[i]);
            }
        }
        if (trapUpgrades.Count == 0)
        {
            EditorGUILayout.LabelField("No upgrades yet.", EditorStyles.miniLabel);
        }
        for (int i = 0; i < trapUpgrades.Count; i++)
        {
            UpgradeData upgrade = trapUpgrades[i];
            int problems = UpgradeValidator.CountProblems(upgrade);
            string label = upgrade.DisplayName + "   $" + upgrade.Cost + "   " + UpgradeText.Summarize(upgrade);
            if (upgrade.Branch != null)
            {
                label += "   [" + upgrade.Branch.DisplayName + "]";
            }
            if (problems > 0)
            {
                label += "   ⚠ " + problems;
            }
            if (GUILayout.Button(label, EditorStyles.miniButtonLeft))
            {
                TrapEditorUtility.Ping(upgrade);
            }
        }
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("+ New Upgrade"))
        {
            TrapEditorUtility.Ping(TrapEditorUtility.CreateUpgrade("New Upgrade", trap, null, null));
            GUIUtility.ExitGUI();
        }
        if (GUILayout.Button("Open Upgrade Tree"))
        {
            TrapUpgradeWindow.Open(trap);
        }
        EditorGUILayout.EndHorizontal();
    }

    private static void DrawChecks(TrapDefinition trap)
    {
        if (string.IsNullOrEmpty(trap.Id))
        {
            EditorGUILayout.HelpBox("Save ID is empty (Advanced). Inventory and save files need it.", MessageType.Error);
        }
        if (trap.Prefab == null)
        {
            EditorGUILayout.HelpBox("No prefab. The trap cannot be placed.", MessageType.Error);
        }
        for (int i = 0; i < trap.BaseStatCount; i++)
        {
            for (int j = 0; j < i; j++)
            {
                if (trap.GetBaseStatAt(i).Stat == trap.GetBaseStatAt(j).Stat)
                {
                    EditorGUILayout.HelpBox(UpgradeText.GetStatName(trap.GetBaseStatAt(i).Stat) + " is listed twice in Base Stats. Only the first one is used.", MessageType.Warning);
                }
            }
        }
        for (int i = 0; i < trap.FeatureCount; i++)
        {
            TrapFeature feature = trap.GetFeature(i);
            if (feature == null)
            {
                EditorGUILayout.HelpBox("Supported Feature " + (i + 1) + " is empty.", MessageType.Warning);
            }
            else if (TrapEditorUtility.CountMissingFeatureStats(feature) > 0)
            {
                EditorGUILayout.HelpBox("'" + UpgradeText.GetFeatureName(feature) + "' is missing stats it needs. Open it to fix.", MessageType.Warning);
            }
        }
    }

    private void OnFeatureTypePicked(object userData)
    {
        TrapDefinition trap = (TrapDefinition)target;
        Type type = (Type)userData;
        TrapFeature feature = TrapEditorUtility.CreateFeature(type, "New " + TrapEditorUtility.GetFeatureTypeName(type), trap);
        TrapEditorUtility.Ping(feature);
    }

    private static UpgradeData FindUnlocker(TrapDefinition trap, TrapFeature feature)
    {
        List<UpgradeData> all = TrapEditorUtility.Upgrades;
        for (int i = 0; i < all.Count; i++)
        {
            if (all[i].Targets(trap) && all[i].Unlocks(feature))
            {
                return all[i];
            }
        }
        return null;
    }

    private static string GetSubtitle(TrapDefinition trap)
    {
        string text = (string.IsNullOrEmpty(trap.Id) ? "(no id)" : trap.Id) + "   •   $" + trap.BaseCost + "   •   " + trap.Category;
        string[] tags = trap.Tags;
        if (tags != null && tags.Length > 0)
        {
            text += "   •   #" + string.Join(" #", tags);
        }
        return text;
    }
}
