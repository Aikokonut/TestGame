using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class TrapEditorUtility
{
    public const string UpgradeFolder = "Assets/Data/TrapData/Upgrades";
    public const string FeatureFolder = "Assets/Data/TrapData/Features";
    public const string BranchFolder = "Assets/Data/TrapData/Branches";

    public static readonly Color TrapColor = new Color(0.18f, 0.5f, 0.42f);
    public static readonly Color FeatureColor = new Color(0.5f, 0.3f, 0.8f);
    public static readonly Color StatColor = new Color(0.2f, 0.42f, 0.8f);
    public static readonly Color MixedColor = new Color(0.8f, 0.55f, 0.15f);
    public static readonly Color NeutralColor = new Color(0.32f, 0.32f, 0.35f);

    private static readonly List<TrapDefinition> traps = new List<TrapDefinition>();
    private static readonly List<UpgradeData> upgrades = new List<UpgradeData>();
    private static readonly List<UpgradeDatabase> databases = new List<UpgradeDatabase>();
    private static readonly List<TrapFeature> features = new List<TrapFeature>();
    private static readonly List<UpgradeBranch> branches = new List<UpgradeBranch>();
    private static readonly List<TrapStatValue> statBuffer = new List<TrapStatValue>();
    private static readonly List<UpgradeData> groupA = new List<UpgradeData>();
    private static readonly List<UpgradeData> groupB = new List<UpgradeData>();
    private static bool dirty = true;

    static TrapEditorUtility()
    {
        EditorApplication.projectChanged += Invalidate;
    }

    public static List<TrapDefinition> Traps
    {
        get { Load(); return traps; }
    }

    public static List<UpgradeData> Upgrades
    {
        get { Load(); return upgrades; }
    }

    public static List<UpgradeDatabase> Databases
    {
        get { Load(); return databases; }
    }

    public static List<TrapFeature> Features
    {
        get { Load(); return features; }
    }

    public static List<UpgradeBranch> Branches
    {
        get { Load(); return branches; }
    }

    public static UpgradeDatabase FirstDatabase
    {
        get { Load(); return databases.Count > 0 ? databases[0] : null; }
    }

    public static void Invalidate()
    {
        dirty = true;
    }

    private static void Load()
    {
        if (!dirty)
        {
            return;
        }
        dirty = false;
        FindAssets(traps);
        FindAssets(upgrades);
        FindAssets(databases);
        FindAssets(features);
        FindAssets(branches);
    }

    public static void FindAssets<T>(List<T> results) where T : UnityEngine.Object
    {
        results.Clear();
        string[] guids = AssetDatabase.FindAssets("t:" + typeof(T).Name);
        for (int i = 0; i < guids.Length; i++)
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guids[i]));
            if (asset != null && !results.Contains(asset))
            {
                results.Add(asset);
            }
        }
    }

    public static void CollectTargets(UpgradeData upgrade, List<TrapDefinition> results)
    {
        results.Clear();
        if (upgrade == null)
        {
            return;
        }
        List<TrapDefinition> all = Traps;
        for (int i = 0; i < all.Count; i++)
        {
            if (upgrade.Targets(all[i]))
            {
                results.Add(all[i]);
            }
        }
    }

    public static void CollectFeatures(List<TrapDefinition> source, List<TrapFeature> results)
    {
        results.Clear();
        for (int t = 0; t < source.Count; t++)
        {
            TrapDefinition trap = source[t];
            for (int i = 0; i < trap.FeatureCount; i++)
            {
                TrapFeature feature = trap.GetFeature(i);
                if (feature != null && !results.Contains(feature))
                {
                    results.Add(feature);
                }
            }
        }
    }

    public static void CollectTags(List<string> results)
    {
        results.Clear();
        List<TrapDefinition> all = Traps;
        for (int t = 0; t < all.Count; t++)
        {
            string[] tags = all[t].Tags;
            if (tags == null)
            {
                continue;
            }
            for (int i = 0; i < tags.Length; i++)
            {
                if (!string.IsNullOrEmpty(tags[i]) && !ContainsIgnoreCase(results, tags[i]))
                {
                    results.Add(tags[i]);
                }
            }
        }
        results.Sort(StringComparer.OrdinalIgnoreCase);
    }

    public static string JoinTrapNames(List<TrapDefinition> list)
    {
        StringBuilder builder = new StringBuilder(64);
        for (int i = 0; i < list.Count; i++)
        {
            if (i > 0)
            {
                builder.Append(", ");
            }
            builder.Append(UpgradeText.GetTrapName(list[i]));
        }
        return builder.ToString();
    }

    public static void CollectPrefabStats(GameObject prefab, List<TrapStatValue> results)
    {
        results.Clear();
        if (prefab == null)
        {
            return;
        }
        MonoBehaviour[] behaviours = prefab.GetComponentsInChildren<MonoBehaviour>(true);
        for (int i = 0; i < behaviours.Length; i++)
        {
            MonoBehaviour behaviour = behaviours[i];
            if (behaviour == null)
            {
                continue;
            }
            SerializedObject data = new SerializedObject(behaviour);
            if (behaviour is SpinTrap)
            {
                AddPrefabStat(results, data, "speed", TrapStat.Speed);
                AddPrefabStat(results, data, "baseCount", TrapStat.SpikeCount);
            }
            else if (behaviour is PathTrap)
            {
                AddPrefabStat(results, data, "speed", TrapStat.Speed);
            }
            else if (behaviour is StampTrap)
            {
                AddPrefabStat(results, data, "speed", TrapStat.Speed);
                AddPrefabStat(results, data, "cooldown", TrapStat.Cooldown);
            }
            else if (behaviour is ScaleModule)
            {
                AddPrefabStat(results, data, "size", TrapStat.Scale);
            }
            else if (behaviour is ShooterTrap)
            {
                AddPrefabStat(results, data, "damage", TrapStat.Damage);
                AddPrefabStat(results, data, "cooldown", TrapStat.Cooldown);
                AddPrefabStat(results, data, "ammoCount", TrapStat.AmmoCount);
                AddPrefabStat(results, data, "projectileSpeed", TrapStat.ProjectileSpeed);
                AddPrefabStat(results, data, "range", TrapStat.Range);
            }
        }
    }

    public static bool TryGetPrefabStat(TrapDefinition trap, TrapStat stat, out float value)
    {
        value = 0f;
        if (trap == null)
        {
            return false;
        }
        CollectPrefabStats(trap.Prefab, statBuffer);
        for (int i = 0; i < statBuffer.Count; i++)
        {
            if (statBuffer[i].Stat == stat)
            {
                value = statBuffer[i].Value;
                return true;
            }
        }
        return false;
    }

    public static bool TryGetTrapStat(TrapDefinition trap, TrapStat stat, out float value)
    {
        if (trap != null && trap.TryGetBaseStat(stat, out value))
        {
            return true;
        }
        return TryGetPrefabStat(trap, stat, out value);
    }

    public static bool UsesStat(TrapDefinition trap, TrapStat stat)
    {
        float value;
        return TryGetTrapStat(trap, stat, out value);
    }

    private static void AddPrefabStat(List<TrapStatValue> results, SerializedObject data, string propertyName, TrapStat stat)
    {
        SerializedProperty property = data.FindProperty(propertyName);
        if (property == null)
        {
            return;
        }
        for (int i = 0; i < results.Count; i++)
        {
            if (results[i].Stat == stat)
            {
                return;
            }
        }
        float value = property.propertyType == SerializedPropertyType.Integer ? property.intValue : property.floatValue;
        results.Add(new TrapStatValue(stat, value));
    }

    public static bool IsInAnyDatabase(UpgradeData upgrade)
    {
        List<UpgradeDatabase> list = Databases;
        for (int d = 0; d < list.Count; d++)
        {
            UpgradeDatabase database = list[d];
            for (int i = 0; i < database.Count; i++)
            {
                if (database.Get(i) == upgrade)
                {
                    return true;
                }
            }
        }
        return false;
    }

    public static void AddToDatabase(UpgradeDatabase database, UpgradeData upgrade)
    {
        if (database == null || upgrade == null)
        {
            return;
        }
        for (int i = 0; i < database.Count; i++)
        {
            if (database.Get(i) == upgrade)
            {
                return;
            }
        }
        SerializedObject data = new SerializedObject(database);
        SerializedProperty list = data.FindProperty("upgrades");
        int index = list.arraySize;
        list.arraySize = index + 1;
        list.GetArrayElementAtIndex(index).objectReferenceValue = upgrade;
        data.ApplyModifiedProperties();
        AssetDatabase.SaveAssets();
    }

    public static void RemoveFromDatabases(UpgradeData upgrade)
    {
        List<UpgradeDatabase> list = Databases;
        for (int d = 0; d < list.Count; d++)
        {
            SerializedObject data = new SerializedObject(list[d]);
            SerializedProperty entries = data.FindProperty("upgrades");
            for (int i = entries.arraySize - 1; i >= 0; i--)
            {
                SerializedProperty element = entries.GetArrayElementAtIndex(i);
                if (element.objectReferenceValue == upgrade)
                {
                    element.objectReferenceValue = null;
                    entries.DeleteArrayElementAtIndex(i);
                }
            }
            data.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    public static bool IsIdTaken(string id, UpgradeData self, out UpgradeData other)
    {
        List<UpgradeData> list = Upgrades;
        for (int i = 0; i < list.Count; i++)
        {
            UpgradeData candidate = list[i];
            if (candidate != null && candidate != self && string.Equals(candidate.Id, id, StringComparison.Ordinal))
            {
                other = candidate;
                return true;
            }
        }
        other = null;
        return false;
    }

    public static string MakeUniqueId(string baseId, UpgradeData self)
    {
        string id = baseId;
        int suffix = 2;
        UpgradeData other;
        while (IsIdTaken(id, self, out other))
        {
            id = baseId + "_" + suffix;
            suffix++;
        }
        return id;
    }

    public static string GetIdPrefix(UpgradeData upgrade)
    {
        switch (upgrade.TargetMode)
        {
            case UpgradeTargetMode.OneTrap:
                TrapDefinition trap = upgrade.TargetTrap;
                return trap == null ? "upgrade" : string.IsNullOrEmpty(trap.Id) ? trap.name : trap.Id;
            case UpgradeTargetMode.TrapsWithTag:
                return string.IsNullOrEmpty(upgrade.TargetTag) ? "tag" : upgrade.TargetTag;
            case UpgradeTargetMode.TrapCategory:
                return upgrade.TargetCategory.ToString();
            default:
                return "all";
        }
    }

    public static string MakeId(string prefix, string name)
    {
        StringBuilder builder = new StringBuilder(32);
        AppendSlug(builder, prefix);
        if (builder.Length > 0)
        {
            builder.Append('_');
        }
        int start = builder.Length;
        AppendSlug(builder, name);
        if (builder.Length == start)
        {
            builder.Append("upgrade");
        }
        return builder.ToString();
    }

    private static void AppendSlug(StringBuilder builder, string text)
    {
        string normalized = (text ?? string.Empty).ToLowerInvariant().Replace('đ', 'd').Normalize(NormalizationForm.FormD);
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
    }

    public static UpgradeData CreateUpgrade(string displayName, TrapDefinition trap, TrapFeature unlock, UpgradeData requirement)
    {
        UpgradeData upgrade = ScriptableObject.CreateInstance<UpgradeData>();
        SerializedObject data = new SerializedObject(upgrade);
        data.FindProperty("displayName").stringValue = displayName;
        if (requirement != null)
        {
            data.FindProperty("targetMode").intValue = (int)requirement.TargetMode;
            data.FindProperty("targetTrap").objectReferenceValue = requirement.TargetTrap;
            data.FindProperty("targetTag").stringValue = requirement.TargetTag;
            data.FindProperty("targetCategory").intValue = (int)requirement.TargetCategory;
            data.FindProperty("branch").objectReferenceValue = requirement.Branch;
            SerializedProperty requires = data.FindProperty("requires");
            requires.arraySize = 1;
            requires.GetArrayElementAtIndex(0).objectReferenceValue = requirement;
        }
        else
        {
            data.FindProperty("targetMode").intValue = (int)UpgradeTargetMode.OneTrap;
            data.FindProperty("targetTrap").objectReferenceValue = trap;
        }
        Sprite icon = unlock != null && unlock.Icon != null ? unlock.Icon : trap != null ? trap.Icon : null;
        data.FindProperty("icon").objectReferenceValue = icon;
        SerializedProperty effects = data.FindProperty("effects");
        effects.arraySize = 1;
        SetupEffect(effects.GetArrayElementAtIndex(0), unlock != null ? UpgradeEffectType.UnlockFeature : UpgradeEffectType.ModifyStat, unlock);
        data.ApplyModifiedPropertiesWithoutUndo();

        string id = MakeUniqueId(MakeId(GetIdPrefix(upgrade), displayName), upgrade);
        data.Update();
        data.FindProperty("id").stringValue = id;
        data.ApplyModifiedPropertiesWithoutUndo();

        string folder = GetUpgradeFolder(upgrade);
        EnsureFolder(folder);
        AssetDatabase.CreateAsset(upgrade, AssetDatabase.GenerateUniqueAssetPath(folder + "/" + id + ".asset"));
        AddToDatabase(FirstDatabase, upgrade);
        AssetDatabase.SaveAssets();
        Invalidate();
        return upgrade;
    }

    public static string GetUpgradeFolder(UpgradeData upgrade)
    {
        string folder = UpgradeFolder + "/" + MakeId(string.Empty, GetIdPrefix(upgrade));
        if (upgrade.Branch != null)
        {
            folder += "/" + MakeId(string.Empty, upgrade.Branch.DisplayName);
        }
        return folder;
    }

    public static void MoveToUpgradeFolder(UpgradeData upgrade)
    {
        if (upgrade == null)
        {
            return;
        }
        string path = AssetDatabase.GetAssetPath(upgrade);
        if (string.IsNullOrEmpty(path) || !path.StartsWith(UpgradeFolder + "/", StringComparison.Ordinal))
        {
            return;
        }
        string folder = GetUpgradeFolder(upgrade);
        int slash = path.LastIndexOf('/');
        if (string.Equals(path.Substring(0, slash), folder, StringComparison.Ordinal))
        {
            return;
        }
        EnsureFolder(folder);
        AssetDatabase.MoveAsset(path, AssetDatabase.GenerateUniqueAssetPath(folder + "/" + path.Substring(slash + 1)));
    }

    [MenuItem("Tools/Organize Trap Upgrade Folders")]
    public static void OrganizeUpgradeFolders()
    {
        List<UpgradeData> list = Upgrades;
        for (int i = 0; i < list.Count; i++)
        {
            MoveToUpgradeFolder(list[i]);
        }
        DeleteEmptyFolders(UpgradeFolder);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Invalidate();
    }

    private static void DeleteEmptyFolders(string folder)
    {
        if (!AssetDatabase.IsValidFolder(folder))
        {
            return;
        }
        string[] subFolders = AssetDatabase.GetSubFolders(folder);
        for (int i = 0; i < subFolders.Length; i++)
        {
            DeleteEmptyFolders(subFolders[i]);
            if (AssetDatabase.FindAssets(string.Empty, new string[] { subFolders[i] }).Length == 0)
            {
                AssetDatabase.DeleteAsset(subFolders[i]);
            }
        }
    }

    public static void SetupEffect(SerializedProperty effect, UpgradeEffectType type, TrapFeature feature)
    {
        effect.FindPropertyRelative("type").intValue = (int)type;
        effect.FindPropertyRelative("feature").objectReferenceValue = feature;
        effect.FindPropertyRelative("stat").intValue = (int)TrapStat.Damage;
        effect.FindPropertyRelative("mode").intValue = (int)StatModifierMode.Percent;
        effect.FindPropertyRelative("value").floatValue = type == UpgradeEffectType.ModifyStat ? 10f : 0f;
    }

    public static TrapFeature CreateFeature(Type type, string displayName, TrapDefinition addTo)
    {
        string prefix = addTo != null ? (string.IsNullOrEmpty(addTo.Id) ? addTo.name : addTo.Id) : string.Empty;
        string folder = addTo != null ? FeatureFolder + "/" + MakeId(string.Empty, prefix) : FeatureFolder;
        EnsureFolder(folder);
        TrapFeature feature = (TrapFeature)ScriptableObject.CreateInstance(type);
        SerializedObject data = new SerializedObject(feature);
        data.FindProperty("displayName").stringValue = displayName;
        TrapStat[] required = feature.RequiredStats;
        SerializedProperty stats = data.FindProperty("baseStats");
        stats.arraySize = required.Length;
        for (int i = 0; i < required.Length; i++)
        {
            SerializedProperty element = stats.GetArrayElementAtIndex(i);
            element.FindPropertyRelative("stat").intValue = (int)required[i];
            element.FindPropertyRelative("value").floatValue = feature.GetDefaultValue(required[i]);
        }
        data.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.CreateAsset(feature, AssetDatabase.GenerateUniqueAssetPath(folder + "/" + MakeId(prefix, displayName) + ".asset"));
        if (addTo != null)
        {
            AddFeatureToTrap(addTo, feature);
        }
        AssetDatabase.SaveAssets();
        Invalidate();
        return feature;
    }

    public static UpgradeBranch CreateBranch(string displayName)
    {
        EnsureFolder(BranchFolder);
        UpgradeBranch branch = ScriptableObject.CreateInstance<UpgradeBranch>();
        SerializedObject data = new SerializedObject(branch);
        data.FindProperty("displayName").stringValue = displayName;
        data.FindProperty("color").colorValue = Color.HSVToRGB(UnityEngine.Random.value, 0.6f, 0.85f);
        data.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.CreateAsset(branch, AssetDatabase.GenerateUniqueAssetPath(BranchFolder + "/" + MakeId(string.Empty, displayName) + ".asset"));
        AssetDatabase.SaveAssets();
        Invalidate();
        return branch;
    }

    public static void AddFeatureToTrap(TrapDefinition trap, TrapFeature feature)
    {
        if (trap == null || feature == null || trap.SupportsFeature(feature))
        {
            return;
        }
        SerializedObject data = new SerializedObject(trap);
        SerializedProperty list = data.FindProperty("features");
        int index = list.arraySize;
        list.arraySize = index + 1;
        list.GetArrayElementAtIndex(index).objectReferenceValue = feature;
        data.ApplyModifiedProperties();
    }

    public static void AddBaseStat(TrapDefinition trap, TrapStat stat, float value)
    {
        if (trap == null || trap.HasStat(stat))
        {
            return;
        }
        SerializedObject data = new SerializedObject(trap);
        SerializedProperty list = data.FindProperty("baseStats");
        int index = list.arraySize;
        list.arraySize = index + 1;
        SerializedProperty element = list.GetArrayElementAtIndex(index);
        element.FindPropertyRelative("stat").intValue = (int)stat;
        element.FindPropertyRelative("value").floatValue = value;
        data.ApplyModifiedProperties();
    }

    public static bool TryGetFeatureStat(TrapDefinition trap, TrapFeature feature, TrapStat stat, out float value)
    {
        if (trap != null && trap.TryGetFeatureStat(feature, stat, out value))
        {
            return true;
        }
        return feature.TryGetBaseStat(stat, out value);
    }

    public static void SetFeatureStat(TrapDefinition trap, TrapFeature feature, TrapStat stat, float value)
    {
        SerializedObject data = new SerializedObject(trap);
        SerializedProperty list = data.FindProperty("featureStats");
        int index = FindFeatureStat(list, feature, stat);
        if (index < 0)
        {
            index = list.arraySize;
            list.arraySize = index + 1;
        }
        SerializedProperty element = list.GetArrayElementAtIndex(index);
        element.FindPropertyRelative("feature").objectReferenceValue = feature;
        element.FindPropertyRelative("stat").intValue = (int)stat;
        element.FindPropertyRelative("value").floatValue = value;
        data.ApplyModifiedProperties();
    }

    public static void ClearFeatureStat(TrapDefinition trap, TrapFeature feature, TrapStat stat)
    {
        SerializedObject data = new SerializedObject(trap);
        SerializedProperty list = data.FindProperty("featureStats");
        int index = FindFeatureStat(list, feature, stat);
        if (index < 0)
        {
            return;
        }
        list.DeleteArrayElementAtIndex(index);
        data.ApplyModifiedProperties();
    }

    private static int FindFeatureStat(SerializedProperty list, TrapFeature feature, TrapStat stat)
    {
        for (int i = 0; i < list.arraySize; i++)
        {
            SerializedProperty element = list.GetArrayElementAtIndex(i);
            if (element.FindPropertyRelative("feature").objectReferenceValue == feature && element.FindPropertyRelative("stat").intValue == (int)stat)
            {
                return i;
            }
        }
        return -1;
    }

    public static void AddMissingFeatureStats(TrapFeature feature)
    {
        if (feature == null)
        {
            return;
        }
        TrapStat[] required = feature.RequiredStats;
        SerializedObject data = new SerializedObject(feature);
        SerializedProperty list = data.FindProperty("baseStats");
        for (int i = 0; i < required.Length; i++)
        {
            float value;
            if (feature.TryGetBaseStat(required[i], out value))
            {
                continue;
            }
            int index = list.arraySize;
            list.arraySize = index + 1;
            SerializedProperty element = list.GetArrayElementAtIndex(index);
            element.FindPropertyRelative("stat").intValue = (int)required[i];
            element.FindPropertyRelative("value").floatValue = feature.GetDefaultValue(required[i]);
        }
        data.ApplyModifiedProperties();
    }

    public static int CountMissingFeatureStats(TrapFeature feature)
    {
        if (feature == null)
        {
            return 0;
        }
        int missing = 0;
        TrapStat[] required = feature.RequiredStats;
        for (int i = 0; i < required.Length; i++)
        {
            float value;
            if (!feature.TryGetBaseStat(required[i], out value))
            {
                missing++;
            }
        }
        return missing;
    }

    public static void AddRequirement(UpgradeData upgrade, UpgradeData requirement)
    {
        if (upgrade == null || requirement == null)
        {
            return;
        }
        SerializedObject data = new SerializedObject(upgrade);
        SerializedProperty list = data.FindProperty("requires");
        int index = list.arraySize;
        list.arraySize = index + 1;
        list.GetArrayElementAtIndex(index).objectReferenceValue = requirement;
        data.ApplyModifiedProperties();
    }

    public static void DeleteUpgrade(UpgradeData upgrade)
    {
        RemoveFromDatabases(upgrade);
        AssetDatabase.DeleteAsset(AssetDatabase.GetAssetPath(upgrade));
        AssetDatabase.SaveAssets();
        Invalidate();
    }

    public static UpgradeData FindUnlocker(TrapFeature feature, UpgradeData sameTargetAs)
    {
        List<UpgradeData> list = Upgrades;
        for (int i = 0; i < list.Count; i++)
        {
            UpgradeData candidate = list[i];
            if (candidate != sameTargetAs && candidate.Unlocks(feature) && (sameTargetAs == null || candidate.SharesTargetWith(sameTargetAs)))
            {
                return candidate;
            }
        }
        return null;
    }

    public static bool IsUnlockedByChain(UpgradeData upgrade, TrapFeature feature, int depth)
    {
        if (upgrade == null || depth > 16)
        {
            return false;
        }
        if (upgrade.Unlocks(feature))
        {
            return true;
        }
        for (int i = 0; i < upgrade.RequirementCount; i++)
        {
            if (IsUnlockedByChain(upgrade.GetRequirement(i), feature, depth + 1))
            {
                return true;
            }
        }
        return false;
    }

    public static bool RequiresChainContains(UpgradeData upgrade, UpgradeData target, int depth)
    {
        if (upgrade == null || depth > 16)
        {
            return false;
        }
        for (int i = 0; i < upgrade.RequirementCount; i++)
        {
            UpgradeData requirement = upgrade.GetRequirement(i);
            if (requirement == target || RequiresChainContains(requirement, target, depth + 1))
            {
                return true;
            }
        }
        return false;
    }

    public static bool IsExclusive(UpgradeData a, UpgradeData b)
    {
        return a != null && b != null && (a.Excludes(b) || b.Excludes(a));
    }

    public static bool CanLinkExclusive(UpgradeData a, UpgradeData b)
    {
        return a != null && b != null && a != b && !RequiresChainContains(a, b, 0) && !RequiresChainContains(b, a, 0);
    }

    public static void ToggleExclusive(UpgradeData a, UpgradeData b)
    {
        if (!CanLinkExclusive(a, b) && !IsExclusive(a, b))
        {
            return;
        }
        if (IsExclusive(a, b))
        {
            CollectExclusiveGroup(a, groupA);
            for (int i = 0; i < groupA.Count; i++)
            {
                RemoveExclude(groupA[i], b);
                RemoveExclude(b, groupA[i]);
            }
        }
        else
        {
            CollectExclusiveGroup(a, groupA);
            CollectExclusiveGroup(b, groupB);
            for (int i = 0; i < groupA.Count; i++)
            {
                for (int j = 0; j < groupB.Count; j++)
                {
                    AddExclude(groupA[i], groupB[j]);
                    AddExclude(groupB[j], groupA[i]);
                }
            }
        }
        groupA.Clear();
        groupB.Clear();
        AssetDatabase.SaveAssets();
    }

    private static void CollectExclusiveGroup(UpgradeData upgrade, List<UpgradeData> results)
    {
        results.Clear();
        results.Add(upgrade);
        for (int i = 0; i < upgrade.ExcludeCount; i++)
        {
            UpgradeData other = upgrade.GetExclude(i);
            if (other != null && !results.Contains(other))
            {
                results.Add(other);
            }
        }
    }

    private static void AddExclude(UpgradeData upgrade, UpgradeData other)
    {
        if (upgrade == other || upgrade.Excludes(other))
        {
            return;
        }
        SerializedObject data = new SerializedObject(upgrade);
        SerializedProperty list = data.FindProperty("excludes");
        int index = list.arraySize;
        list.arraySize = index + 1;
        list.GetArrayElementAtIndex(index).objectReferenceValue = other;
        data.ApplyModifiedProperties();
    }

    private static void RemoveExclude(UpgradeData upgrade, UpgradeData other)
    {
        SerializedObject data = new SerializedObject(upgrade);
        SerializedProperty list = data.FindProperty("excludes");
        bool changed = false;
        for (int i = list.arraySize - 1; i >= 0; i--)
        {
            SerializedProperty element = list.GetArrayElementAtIndex(i);
            if (element.objectReferenceValue == other || element.objectReferenceValue == null)
            {
                element.objectReferenceValue = null;
                list.DeleteArrayElementAtIndex(i);
                changed = true;
            }
        }
        if (changed)
        {
            data.ApplyModifiedProperties();
        }
    }

    public static void ShowFeatureTypeMenu(GenericMenu.MenuFunction2 onPicked)
    {
        GenericMenu menu = new GenericMenu();
        menu.AddItem(new GUIContent(GetFeatureTypeName(typeof(TrapFeature))), false, onPicked, typeof(TrapFeature));
        TypeCache.TypeCollection types = TypeCache.GetTypesDerivedFrom<TrapFeature>();
        for (int i = 0; i < types.Count; i++)
        {
            Type type = types[i];
            if (!type.IsAbstract && !type.IsGenericTypeDefinition)
            {
                menu.AddItem(new GUIContent(GetFeatureTypeName(type)), false, onPicked, type);
            }
        }
        menu.ShowAsContext();
    }

    public static string GetFeatureTypeName(Type type)
    {
        if (type == typeof(TrapFeature))
        {
            return "Visual Part Only";
        }
        string name = type.Name.EndsWith("Feature", StringComparison.Ordinal) ? type.Name.Substring(0, type.Name.Length - 7) : type.Name;
        return ObjectNames.NicifyVariableName(name);
    }

    public static Color GetUpgradeColor(UpgradeData upgrade)
    {
        if (upgrade.Branch != null)
        {
            return upgrade.Branch.Color;
        }
        bool stat = false;
        bool unlock = false;
        for (int i = 0; i < upgrade.EffectCount; i++)
        {
            UpgradeEffect effect = upgrade.GetEffect(i);
            if (effect == null)
            {
                continue;
            }
            if (effect.Type == UpgradeEffectType.UnlockFeature)
            {
                unlock = true;
            }
            else
            {
                stat = true;
            }
        }
        if (stat && unlock)
        {
            return MixedColor;
        }
        if (unlock)
        {
            return FeatureColor;
        }
        return stat ? StatColor : NeutralColor;
    }

    public static void EnsureFolder(string path)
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

    public static void Ping(UnityEngine.Object target)
    {
        Selection.activeObject = target;
        EditorGUIUtility.PingObject(target);
    }

    public static void DrawBanner(string title, string subtitle, Color color)
    {
        Rect rect = EditorGUILayout.GetControlRect(false, 46f);
        EditorGUI.DrawRect(rect, color);
        GUIStyle style = new GUIStyle(EditorStyles.whiteLargeLabel);
        style.alignment = TextAnchor.MiddleCenter;
        style.fontSize = 16;
        style.fontStyle = FontStyle.Bold;
        style.richText = true;
        string text = string.IsNullOrEmpty(subtitle) ? title : title + "\n<size=11>" + subtitle + "</size>";
        EditorGUI.LabelField(rect, text, style);
    }

    public static void DrawSection(string title, string hint)
    {
        EditorGUILayout.Space(10f);
        EditorGUILayout.LabelField(title, EditorStyles.boldLabel);
        Rect line = EditorGUILayout.GetControlRect(false, 1f);
        EditorGUI.DrawRect(line, new Color(0.5f, 0.5f, 0.5f, 0.5f));
        if (!string.IsNullOrEmpty(hint))
        {
            EditorGUILayout.LabelField(hint, EditorStyles.wordWrappedMiniLabel);
        }
    }

    public static bool DrawFoldout(string key, string title)
    {
        EditorGUILayout.Space(6f);
        bool open = SessionState.GetBool(key, false);
        bool next = EditorGUILayout.Foldout(open, title, true, EditorStyles.foldoutHeader);
        if (next != open)
        {
            SessionState.SetBool(key, next);
        }
        return next;
    }

    private static bool ContainsIgnoreCase(List<string> list, string value)
    {
        for (int i = 0; i < list.Count; i++)
        {
            if (string.Equals(list[i], value, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }
        return false;
    }
}
