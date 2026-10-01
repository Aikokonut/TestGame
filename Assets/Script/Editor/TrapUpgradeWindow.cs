using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEditor;
using UnityEngine;

public class TrapUpgradeWindow : EditorWindow
{
    private const string FeatureFolder = "Assets/Data/TrapData/Features";
    private const string UpgradeFolder = "Assets/Data/TrapData/Upgrades";

    [SerializeField] private TrapDatabase trapDatabase;
    [SerializeField] private UpgradeDatabase upgradeDatabase;
    [SerializeField] private int selectedIndex;
    [SerializeField] private string newSpecialName = "New Special";
    [SerializeField] private string newUpgradeName = "New Upgrade";

    private readonly List<UpgradeData> allUpgrades = new List<UpgradeData>();
    private readonly List<UpgradeData> trapUpgrades = new List<UpgradeData>();
    private readonly List<UpgradeData> unassignedUpgrades = new List<UpgradeData>();
    private readonly List<TrapFeature> prefabFeatures = new List<TrapFeature>();
    private readonly Dictionary<UpgradeData, Editor> editors = new Dictionary<UpgradeData, Editor>();
    private readonly HashSet<UpgradeData> expanded = new HashSet<UpgradeData>();
    private GenericMenu.MenuFunction2 onSpecialTypeSelected;
    private TrapDefinition selectedTrap;
    private SerializedObject specialsObject;
    private Vector2 listScroll;
    private Vector2 detailScroll;
    private bool dirty = true;

    [MenuItem("Tools/Trap Upgrades")]
    public static void Open()
    {
        GetWindow<TrapUpgradeWindow>("Trap Upgrades");
    }

    private void OnEnable()
    {
        onSpecialTypeSelected = OnSpecialTypeSelected;
        if (trapDatabase == null)
        {
            trapDatabase = FindAsset<TrapDatabase>();
        }
        if (upgradeDatabase == null)
        {
            upgradeDatabase = FindAsset<UpgradeDatabase>();
        }
        dirty = true;
    }

    private void OnDisable()
    {
        foreach (KeyValuePair<UpgradeData, Editor> pair in editors)
        {
            if (pair.Value != null)
            {
                DestroyImmediate(pair.Value);
            }
        }
        editors.Clear();
    }

    private void OnFocus()
    {
        dirty = true;
    }

    private void OnProjectChange()
    {
        dirty = true;
        Repaint();
    }

    private void OnGUI()
    {
        if (dirty && Event.current.type == EventType.Layout)
        {
            dirty = false;
            Refresh();
        }

        DrawToolbar();
        if (trapDatabase == null)
        {
            EditorGUILayout.HelpBox("Assign a Trap Database.", MessageType.Error);
            return;
        }
        if (upgradeDatabase == null)
        {
            EditorGUILayout.HelpBox("Assign an Upgrade Database. Upgrades outside the database never appear in the shop.", MessageType.Warning);
        }

        EditorGUILayout.BeginHorizontal();
        DrawTrapList();
        DrawDetails();
        EditorGUILayout.EndHorizontal();
    }

    private void Refresh()
    {
        allUpgrades.Clear();
        unassignedUpgrades.Clear();
        trapUpgrades.Clear();
        prefabFeatures.Clear();
        specialsObject = null;
        selectedTrap = null;

        string[] guids = AssetDatabase.FindAssets("t:UpgradeData");
        for (int i = 0; i < guids.Length; i++)
        {
            UpgradeData upgrade = AssetDatabase.LoadAssetAtPath<UpgradeData>(AssetDatabase.GUIDToAssetPath(guids[i]));
            if (upgrade == null)
            {
                continue;
            }
            allUpgrades.Add(upgrade);
            if (upgrade.TargetTrap == null)
            {
                unassignedUpgrades.Add(upgrade);
            }
        }

        if (trapDatabase == null || trapDatabase.Count == 0)
        {
            return;
        }
        selectedIndex = Mathf.Clamp(selectedIndex, 0, trapDatabase.Count - 1);
        selectedTrap = trapDatabase.Get(selectedIndex);
        if (selectedTrap == null)
        {
            return;
        }

        for (int i = 0; i < allUpgrades.Count; i++)
        {
            if (allUpgrades[i].TargetTrap == selectedTrap)
            {
                trapUpgrades.Add(allUpgrades[i]);
            }
        }

        GameObject prefab = selectedTrap.Prefab;
        if (prefab == null)
        {
            return;
        }
        TrapSpecials specials = prefab.GetComponent<TrapSpecials>();
        if (specials != null)
        {
            specialsObject = new SerializedObject(specials);
            for (int i = 0; i < specials.Count; i++)
            {
                TrapSpecial special = specials.Get(i);
                if (special != null && special.Feature != null && !prefabFeatures.Contains(special.Feature))
                {
                    prefabFeatures.Add(special.Feature);
                }
            }
        }
        TrapFeatureToggle[] toggles = prefab.GetComponentsInChildren<TrapFeatureToggle>(true);
        for (int i = 0; i < toggles.Length; i++)
        {
            SerializedObject toggle = new SerializedObject(toggles[i]);
            TrapFeature feature = toggle.FindProperty("feature").objectReferenceValue as TrapFeature;
            if (feature != null && !prefabFeatures.Contains(feature))
            {
                prefabFeatures.Add(feature);
            }
        }
    }

    private void DrawToolbar()
    {
        EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
        EditorGUI.BeginChangeCheck();
        trapDatabase = (TrapDatabase)EditorGUILayout.ObjectField(trapDatabase, typeof(TrapDatabase), false, GUILayout.Width(220f));
        upgradeDatabase = (UpgradeDatabase)EditorGUILayout.ObjectField(upgradeDatabase, typeof(UpgradeDatabase), false, GUILayout.Width(220f));
        if (EditorGUI.EndChangeCheck())
        {
            dirty = true;
        }
        GUILayout.FlexibleSpace();
        if (GUILayout.Button("Refresh", EditorStyles.toolbarButton))
        {
            dirty = true;
        }
        EditorGUILayout.EndHorizontal();
    }

    private void DrawTrapList()
    {
        EditorGUILayout.BeginVertical(GUILayout.Width(200f));
        listScroll = EditorGUILayout.BeginScrollView(listScroll);
        for (int i = 0; i < trapDatabase.Count; i++)
        {
            TrapDefinition trap = trapDatabase.Get(i);
            string label = trap != null ? trap.DisplayName + "  (" + CountUpgrades(trap) + ")" : "(missing)";
            bool selected = i == selectedIndex;
            if (GUILayout.Toggle(selected, label, "Button") && !selected)
            {
                selectedIndex = i;
                dirty = true;
                GUI.FocusControl(null);
            }
        }
        EditorGUILayout.EndScrollView();

        if (unassignedUpgrades.Count > 0)
        {
            EditorGUILayout.HelpBox(unassignedUpgrades.Count + " upgrade(s) have no Target Trap and are never sold.", MessageType.Warning);
            for (int i = 0; i < unassignedUpgrades.Count; i++)
            {
                if (GUILayout.Button(unassignedUpgrades[i].name, EditorStyles.miniButton))
                {
                    Ping(unassignedUpgrades[i]);
                }
            }
        }
        EditorGUILayout.EndVertical();
    }

    private void DrawDetails()
    {
        EditorGUILayout.BeginVertical();
        detailScroll = EditorGUILayout.BeginScrollView(detailScroll);
        if (selectedTrap == null)
        {
            EditorGUILayout.HelpBox("Select a trap.", MessageType.Info);
        }
        else
        {
            DrawHeader();
            DrawSpecials();
            DrawUpgrades();
        }
        EditorGUILayout.EndScrollView();
        EditorGUILayout.EndVertical();
    }

    private void DrawHeader()
    {
        EditorGUILayout.LabelField(selectedTrap.DisplayName, EditorStyles.largeLabel);
        using (new EditorGUI.DisabledScope(true))
        {
            EditorGUILayout.ObjectField("Trap", selectedTrap, typeof(TrapDefinition), false);
            EditorGUILayout.ObjectField("Prefab", selectedTrap.Prefab, typeof(GameObject), false);
        }
        if (string.IsNullOrEmpty(selectedTrap.Id))
        {
            EditorGUILayout.HelpBox("This trap has no ID. Inventory and save data need it.", MessageType.Warning);
        }
        if (selectedTrap.Prefab == null)
        {
            EditorGUILayout.HelpBox("This trap has no prefab.", MessageType.Error);
        }
    }

    private void DrawSpecials()
    {
        DrawSection("Specials");
        if (selectedTrap.Prefab == null)
        {
            return;
        }

        if (specialsObject == null)
        {
            EditorGUILayout.LabelField("No specials yet.", EditorStyles.miniLabel);
        }
        else
        {
            specialsObject.Update();
            SerializedProperty list = specialsObject.FindProperty("specials");
            for (int i = 0; i < list.arraySize; i++)
            {
                SerializedProperty element = list.GetArrayElementAtIndex(i);
                EditorGUILayout.BeginVertical(EditorStyles.helpBox);
                EditorGUILayout.LabelField(TrapSpecialEditorUtility.GetLabel(element), EditorStyles.boldLabel);
                TrapSpecialEditorUtility.DrawFields(element);
                SerializedProperty feature = element.FindPropertyRelative("feature");
                if (feature != null)
                {
                    DrawSaleStatus(feature.objectReferenceValue as TrapFeature);
                }
                EditorGUILayout.EndVertical();
            }
            if (specialsObject.ApplyModifiedProperties())
            {
                dirty = true;
            }
        }

        EditorGUILayout.BeginHorizontal();
        newSpecialName = EditorGUILayout.TextField("New Special Name", newSpecialName);
        if (GUILayout.Button("+ Add Special", GUILayout.Width(110f)))
        {
            TrapSpecialEditorUtility.ShowTypeMenu(onSpecialTypeSelected);
        }
        EditorGUILayout.EndHorizontal();
    }

    private void DrawSaleStatus(TrapFeature feature)
    {
        if (feature == null)
        {
            EditorGUILayout.HelpBox("Assign a Trap Feature so this special can be unlocked.", MessageType.Error);
            return;
        }
        UpgradeData seller = FindSeller(feature);
        if (seller == null)
        {
            EditorGUILayout.HelpBox("Not sold in the shop. Players cannot unlock this special.", MessageType.Warning);
            if (GUILayout.Button("Create Shop Upgrade"))
            {
                CreateUpgrade(selectedTrap, feature, TrapSpecialEditorUtility.GetFeatureName(feature));
                GUIUtility.ExitGUI();
            }
            return;
        }
        if (upgradeDatabase != null && !IsInDatabase(seller))
        {
            EditorGUILayout.HelpBox("Sold by '" + GetName(seller) + "' but it is not in the Upgrade Database.", MessageType.Warning);
            if (GUILayout.Button("Add To Database"))
            {
                AddToDatabase(seller);
                GUIUtility.ExitGUI();
            }
            return;
        }
        EditorGUILayout.HelpBox("Sold as '" + GetName(seller) + "' for $" + seller.Cost + ".", MessageType.Info);
    }

    private void DrawUpgrades()
    {
        DrawSection("Upgrades");
        if (trapUpgrades.Count == 0)
        {
            EditorGUILayout.LabelField("No upgrades yet.", EditorStyles.miniLabel);
        }
        for (int i = 0; i < trapUpgrades.Count; i++)
        {
            DrawUpgrade(trapUpgrades[i]);
        }
        EditorGUILayout.BeginHorizontal();
        newUpgradeName = EditorGUILayout.TextField("New Upgrade Name", newUpgradeName);
        if (GUILayout.Button("+ New Upgrade", GUILayout.Width(110f)))
        {
            CreateUpgrade(selectedTrap, null, newUpgradeName);
            GUIUtility.ExitGUI();
        }
        EditorGUILayout.EndHorizontal();
    }

    private void DrawUpgrade(UpgradeData upgrade)
    {
        if (upgrade == null)
        {
            return;
        }
        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        EditorGUILayout.BeginHorizontal();
        bool wasOpen = expanded.Contains(upgrade);
        bool open = EditorGUILayout.Foldout(wasOpen, GetName(upgrade) + "    $" + upgrade.Cost + "    " + Describe(upgrade), true);
        if (open != wasOpen)
        {
            if (open)
            {
                expanded.Add(upgrade);
            }
            else
            {
                expanded.Remove(upgrade);
            }
        }
        if (GUILayout.Button("Select", EditorStyles.miniButton, GUILayout.Width(50f)))
        {
            Ping(upgrade);
        }
        if (GUILayout.Button("Delete", EditorStyles.miniButton, GUILayout.Width(50f)))
        {
            if (EditorUtility.DisplayDialog("Delete Upgrade", "Delete '" + GetName(upgrade) + "'? Saves that bought it will lose it.", "Delete", "Cancel"))
            {
                DeleteUpgrade(upgrade);
                GUIUtility.ExitGUI();
            }
        }
        EditorGUILayout.EndHorizontal();

        DrawValidation(upgrade);

        if (open)
        {
            EditorGUI.BeginChangeCheck();
            GetEditor(upgrade).OnInspectorGUI();
            if (EditorGUI.EndChangeCheck())
            {
                dirty = true;
            }
        }
        EditorGUILayout.EndVertical();
    }

    private void DrawValidation(UpgradeData upgrade)
    {
        bool badId = string.IsNullOrEmpty(upgrade.Id);
        if (badId)
        {
            EditorGUILayout.HelpBox("ID is empty. The shop skips upgrades without an ID.", MessageType.Error);
        }
        else if (IsIdTaken(upgrade.Id, upgrade))
        {
            badId = true;
            EditorGUILayout.HelpBox("ID '" + upgrade.Id + "' is used by another upgrade. Only one of them is sold.", MessageType.Error);
        }
        if (badId && GUILayout.Button("Auto ID"))
        {
            SetId(upgrade, MakeUniqueId(MakeId(selectedTrap, GetName(upgrade)), upgrade));
            GUIUtility.ExitGUI();
        }

        if (upgradeDatabase != null && !IsInDatabase(upgrade))
        {
            EditorGUILayout.HelpBox("Not in the Upgrade Database, so it never appears in the shop.", MessageType.Warning);
            if (GUILayout.Button("Add To Database"))
            {
                AddToDatabase(upgrade);
                GUIUtility.ExitGUI();
            }
        }

        if (upgrade.EffectCount == 0)
        {
            EditorGUILayout.HelpBox("No effects. Buying it does nothing.", MessageType.Warning);
        }
        for (int i = 0; i < upgrade.EffectCount; i++)
        {
            UpgradeEffect effect = upgrade.GetEffect(i);
            if (effect == null || effect.Type != UpgradeEffectType.UnlockFeature)
            {
                continue;
            }
            if (effect.Feature == null)
            {
                EditorGUILayout.HelpBox("Effect " + (i + 1) + ": no feature assigned.", MessageType.Error);
            }
            else if (!prefabFeatures.Contains(effect.Feature))
            {
                EditorGUILayout.HelpBox("Effect " + (i + 1) + ": '" + TrapSpecialEditorUtility.GetFeatureName(effect.Feature) + "' is not on the " + selectedTrap.DisplayName + " prefab, so unlocking it does nothing.", MessageType.Error);
            }
        }
    }

    private void OnSpecialTypeSelected(object userData)
    {
        if (selectedTrap == null || selectedTrap.Prefab == null)
        {
            return;
        }
        string name = string.IsNullOrEmpty(newSpecialName) ? TrapSpecialEditorUtility.GetTypeName((Type)userData) : newSpecialName;
        TrapFeature feature = CreateFeature(selectedTrap, name);
        string path = AssetDatabase.GetAssetPath(selectedTrap.Prefab);
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            TrapSpecials specials = root.GetComponent<TrapSpecials>();
            if (specials == null)
            {
                specials = root.AddComponent<TrapSpecials>();
            }
            TrapSpecialEditorUtility.AddSpecial(new SerializedObject(specials), (Type)userData, feature);
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
        CreateUpgrade(selectedTrap, feature, name);
        dirty = true;
        Repaint();
    }

    private TrapFeature CreateFeature(TrapDefinition trap, string name)
    {
        EnsureFolder(FeatureFolder);
        TrapFeature feature = CreateInstance<TrapFeature>();
        SerializedObject data = new SerializedObject(feature);
        data.FindProperty("displayName").stringValue = name;
        data.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.CreateAsset(feature, AssetDatabase.GenerateUniqueAssetPath(FeatureFolder + "/" + MakeId(trap, name) + ".asset"));
        return feature;
    }

    private void CreateUpgrade(TrapDefinition trap, TrapFeature feature, string name)
    {
        string id = MakeUniqueId(MakeId(trap, name), null);
        UpgradeData upgrade = CreateInstance<UpgradeData>();
        SerializedObject data = new SerializedObject(upgrade);
        data.FindProperty("id").stringValue = id;
        data.FindProperty("displayName").stringValue = name;
        data.FindProperty("description").stringValue = feature != null ? feature.Description : string.Empty;
        data.FindProperty("icon").objectReferenceValue = feature != null && feature.Icon != null ? feature.Icon : trap.Icon;
        data.FindProperty("targetTrap").objectReferenceValue = trap;
        SerializedProperty effects = data.FindProperty("effects");
        effects.arraySize = 1;
        SerializedProperty effect = effects.GetArrayElementAtIndex(0);
        effect.FindPropertyRelative("type").enumValueIndex = feature != null ? (int)UpgradeEffectType.UnlockFeature : (int)UpgradeEffectType.ModifyStat;
        effect.FindPropertyRelative("feature").objectReferenceValue = feature;
        effect.isExpanded = true;
        data.ApplyModifiedPropertiesWithoutUndo();

        EnsureFolder(UpgradeFolder);
        AssetDatabase.CreateAsset(upgrade, AssetDatabase.GenerateUniqueAssetPath(UpgradeFolder + "/" + id + ".asset"));
        AddToDatabase(upgrade);
        AssetDatabase.SaveAssets();
        expanded.Add(upgrade);
        dirty = true;
    }

    private void DeleteUpgrade(UpgradeData upgrade)
    {
        if (upgradeDatabase != null)
        {
            SerializedObject database = new SerializedObject(upgradeDatabase);
            SerializedProperty list = database.FindProperty("upgrades");
            for (int i = list.arraySize - 1; i >= 0; i--)
            {
                SerializedProperty element = list.GetArrayElementAtIndex(i);
                if (element.objectReferenceValue == upgrade)
                {
                    element.objectReferenceValue = null;
                    list.DeleteArrayElementAtIndex(i);
                }
            }
            database.ApplyModifiedPropertiesWithoutUndo();
        }
        Editor editor;
        if (editors.TryGetValue(upgrade, out editor))
        {
            if (editor != null)
            {
                DestroyImmediate(editor);
            }
            editors.Remove(upgrade);
        }
        expanded.Remove(upgrade);
        AssetDatabase.DeleteAsset(AssetDatabase.GetAssetPath(upgrade));
        AssetDatabase.SaveAssets();
        dirty = true;
    }

    private void AddToDatabase(UpgradeData upgrade)
    {
        if (upgradeDatabase == null || IsInDatabase(upgrade))
        {
            return;
        }
        SerializedObject database = new SerializedObject(upgradeDatabase);
        SerializedProperty list = database.FindProperty("upgrades");
        int index = list.arraySize;
        list.arraySize = index + 1;
        list.GetArrayElementAtIndex(index).objectReferenceValue = upgrade;
        database.ApplyModifiedProperties();
        AssetDatabase.SaveAssets();
        dirty = true;
    }

    private bool IsInDatabase(UpgradeData upgrade)
    {
        if (upgradeDatabase == null)
        {
            return false;
        }
        for (int i = 0; i < upgradeDatabase.Count; i++)
        {
            if (upgradeDatabase.Get(i) == upgrade)
            {
                return true;
            }
        }
        return false;
    }

    private UpgradeData FindSeller(TrapFeature feature)
    {
        UpgradeData fallback = null;
        for (int i = 0; i < trapUpgrades.Count; i++)
        {
            UpgradeData upgrade = trapUpgrades[i];
            if (!upgrade.Unlocks(feature))
            {
                continue;
            }
            if (upgradeDatabase == null || IsInDatabase(upgrade))
            {
                return upgrade;
            }
            fallback = upgrade;
        }
        return fallback;
    }

    private int CountUpgrades(TrapDefinition trap)
    {
        int count = 0;
        for (int i = 0; i < allUpgrades.Count; i++)
        {
            if (allUpgrades[i].TargetTrap == trap)
            {
                count++;
            }
        }
        return count;
    }

    private bool IsIdTaken(string id, UpgradeData self)
    {
        for (int i = 0; i < allUpgrades.Count; i++)
        {
            UpgradeData other = allUpgrades[i];
            if (other != self && string.Equals(other.Id, id, StringComparison.Ordinal))
            {
                return true;
            }
        }
        return false;
    }

    private string MakeUniqueId(string baseId, UpgradeData self)
    {
        string id = baseId;
        int suffix = 2;
        while (IsIdTaken(id, self))
        {
            id = baseId + "_" + suffix;
            suffix++;
        }
        return id;
    }

    private static void SetId(UpgradeData upgrade, string id)
    {
        SerializedObject data = new SerializedObject(upgrade);
        data.FindProperty("id").stringValue = id;
        data.ApplyModifiedProperties();
    }

    private static string MakeId(TrapDefinition trap, string name)
    {
        string prefix = string.IsNullOrEmpty(trap.Id) ? trap.name : trap.Id;
        string normalized = (name ?? string.Empty).ToLowerInvariant().Replace('đ', 'd').Normalize(NormalizationForm.FormD);
        StringBuilder builder = new StringBuilder(prefix.Length + normalized.Length + 1);
        builder.Append(prefix).Append('_');
        int start = builder.Length;
        bool separator = true;
        for (int i = 0; i < normalized.Length; i++)
        {
            char c = normalized[i];
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }
            if (c < 128 && char.IsLetterOrDigit(c))
            {
                builder.Append(c);
                separator = false;
            }
            else if (!separator)
            {
                builder.Append('_');
                separator = true;
            }
        }
        if (builder.Length > start && builder[builder.Length - 1] == '_')
        {
            builder.Length--;
        }
        if (builder.Length == start)
        {
            builder.Append("upgrade");
        }
        return builder.ToString();
    }

    private static string Describe(UpgradeData upgrade)
    {
        StringBuilder builder = new StringBuilder();
        for (int i = 0; i < upgrade.EffectCount; i++)
        {
            UpgradeEffect effect = upgrade.GetEffect(i);
            if (effect == null)
            {
                continue;
            }
            if (builder.Length > 0)
            {
                builder.Append(", ");
            }
            if (effect.Type == UpgradeEffectType.UnlockFeature)
            {
                builder.Append("Unlock ").Append(TrapSpecialEditorUtility.GetFeatureName(effect.Feature));
            }
            else
            {
                builder.Append(ObjectNames.NicifyVariableName(effect.Stat.ToString())).Append(' ');
                if (effect.Value >= 0f)
                {
                    builder.Append('+');
                }
                builder.Append(effect.Value.ToString("0.##"));
                if (effect.Mode == StatModifierMode.Percent)
                {
                    builder.Append('%');
                }
            }
        }
        return builder.ToString();
    }

    private static string GetName(UpgradeData upgrade)
    {
        return string.IsNullOrEmpty(upgrade.DisplayName) ? upgrade.name : upgrade.DisplayName;
    }

    private Editor GetEditor(UpgradeData upgrade)
    {
        Editor editor;
        editors.TryGetValue(upgrade, out editor);
        Editor.CreateCachedEditor(upgrade, null, ref editor);
        editors[upgrade] = editor;
        return editor;
    }

    private static void DrawSection(string title)
    {
        EditorGUILayout.Space(8f);
        EditorGUILayout.LabelField(title, EditorStyles.boldLabel);
        Rect line = EditorGUILayout.GetControlRect(false, 1f);
        EditorGUI.DrawRect(line, new Color(0.5f, 0.5f, 0.5f, 0.5f));
    }

    private static void Ping(UnityEngine.Object target)
    {
        Selection.activeObject = target;
        EditorGUIUtility.PingObject(target);
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path))
        {
            return;
        }
        int slash = path.LastIndexOf('/');
        string parent = path.Substring(0, slash);
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, path.Substring(slash + 1));
    }

    private static T FindAsset<T>() where T : UnityEngine.Object
    {
        string[] guids = AssetDatabase.FindAssets("t:" + typeof(T).Name);
        return guids.Length > 0 ? AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guids[0])) : null;
    }
}
