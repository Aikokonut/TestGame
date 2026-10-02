using System;
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;

public class TrapUpgradeWindow : EditorWindow
{
    private const float SidebarWidth = 230f;
    private const float NodeWidth = 200f;
    private const float NodeHeight = 60f;
    private const float GapX = 56f;
    private const float GapY = 14f;
    private const float Padding = 14f;

    private static readonly Color TreeBackground = new Color(0.16f, 0.16f, 0.17f);
    private static readonly Color LinkColor = new Color(0.85f, 0.85f, 0.85f, 0.8f);
    private static readonly Color BadLinkColor = new Color(1f, 0.35f, 0.3f, 0.9f);

    [SerializeField] private TrapDefinition selectedTrap;
    [SerializeField] private UpgradeData selectedUpgrade;

    private readonly List<UpgradeData> nodes = new List<UpgradeData>();
    private readonly Dictionary<UpgradeData, int> depths = new Dictionary<UpgradeData, int>();
    private readonly Dictionary<UpgradeData, Rect> rects = new Dictionary<UpgradeData, Rect>();
    private readonly List<int> columnRows = new List<int>();
    private Comparison<UpgradeData> nodeComparison;
    private GenericMenu.MenuFunction2 onFeatureTypePicked;
    private Editor upgradeEditor;
    private Vector2 listScroll;
    private Vector2 detailScroll;
    private GUIStyle titleStyle;
    private GUIStyle textStyle;
    private GUIStyle warningStyle;

    [MenuItem("Tools/Trap Upgrades")]
    public static void Open()
    {
        GetWindow<TrapUpgradeWindow>("Trap Upgrades");
    }

    public static void Open(TrapDefinition trap)
    {
        TrapUpgradeWindow window = GetWindow<TrapUpgradeWindow>("Trap Upgrades");
        window.selectedTrap = trap;
        window.selectedUpgrade = null;
        window.Repaint();
    }

    private void OnEnable()
    {
        nodeComparison = CompareNodes;
        onFeatureTypePicked = OnFeatureTypePicked;
    }

    private void OnDisable()
    {
        if (upgradeEditor != null)
        {
            DestroyImmediate(upgradeEditor);
            upgradeEditor = null;
        }
    }

    private void OnFocus()
    {
        TrapEditorUtility.Invalidate();
        Repaint();
    }

    private void OnProjectChange()
    {
        Repaint();
    }

    private void OnGUI()
    {
        EnsureStyles();
        List<TrapDefinition> traps = TrapEditorUtility.Traps;
        if (selectedTrap == null && traps.Count > 0)
        {
            selectedTrap = traps[0];
        }
        EditorGUILayout.BeginHorizontal();
        DrawSidebar(traps);
        DrawMain();
        EditorGUILayout.EndHorizontal();
    }

    private void DrawSidebar(List<TrapDefinition> traps)
    {
        EditorGUILayout.BeginVertical(GUILayout.Width(SidebarWidth));
        listScroll = EditorGUILayout.BeginScrollView(listScroll);

        EditorGUILayout.LabelField("Traps", EditorStyles.boldLabel);
        for (int i = 0; i < traps.Count; i++)
        {
            TrapDefinition trap = traps[i];
            bool selected = trap == selectedTrap;
            string label = UpgradeText.GetTrapName(trap) + "   (" + CountUpgrades(trap) + ")";
            if (GUILayout.Toggle(selected, label, "Button") && !selected)
            {
                selectedTrap = trap;
                selectedUpgrade = null;
                GUI.FocusControl(null);
            }
        }

        EditorGUILayout.Space(10f);
        EditorGUILayout.LabelField("Branches", EditorStyles.boldLabel);
        List<UpgradeBranch> branches = TrapEditorUtility.Branches;
        for (int i = 0; i < branches.Count; i++)
        {
            Rect row = EditorGUILayout.GetControlRect();
            EditorGUI.DrawRect(new Rect(row.x, row.y + 3f, 12f, row.height - 6f), branches[i].Color);
            if (GUI.Button(new Rect(row.x + 18f, row.y, row.width - 18f, row.height), branches[i].DisplayName, EditorStyles.label))
            {
                TrapEditorUtility.Ping(branches[i]);
            }
        }
        if (GUILayout.Button("+ New Branch", EditorStyles.miniButton))
        {
            TrapEditorUtility.Ping(TrapEditorUtility.CreateBranch("New Branch"));
            GUIUtility.ExitGUI();
        }

        EditorGUILayout.Space(10f);
        if (TrapEditorUtility.FirstDatabase == null)
        {
            EditorGUILayout.HelpBox("No Upgrade Database. The shop cannot find any upgrade.", MessageType.Error);
            if (GUILayout.Button("Create Upgrade Database"))
            {
                CreateDatabase();
                GUIUtility.ExitGUI();
            }
        }
        EditorGUILayout.HelpBox(
            "How to add an upgrade\n" +
            "1. Pick a trap on the left.\n" +
            "2. Check its Base Stats and Supported Features (Edit Trap).\n" +
            "3. Press '+ New Upgrade' or '+' on a box to add a follow-up.\n" +
            "4. Fill steps 1-5 below the tree.\n" +
            "5. Fix everything listed under 'Check'.\n\n" +
            "Tree: arrows = Requires, red dots = Excludes, colour = branch, ★ = opens a branch.", MessageType.None);

        EditorGUILayout.EndScrollView();
        EditorGUILayout.EndVertical();
    }

    private void DrawMain()
    {
        EditorGUILayout.BeginVertical();
        detailScroll = EditorGUILayout.BeginScrollView(detailScroll);
        if (selectedTrap == null)
        {
            EditorGUILayout.HelpBox("Create a Trap Definition first (Create > Traps > Trap Definition).", MessageType.Info);
        }
        else
        {
            DrawTrapHeader();
            CollectNodes();
            DrawTree();
            DrawSelected();
        }
        EditorGUILayout.EndScrollView();
        EditorGUILayout.EndVertical();
    }

    private void DrawTrapHeader()
    {
        TrapEditorUtility.DrawBanner(UpgradeText.GetTrapName(selectedTrap), CountUpgrades(selectedTrap) + " upgrades", TrapEditorUtility.TrapColor);
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Edit Trap"))
        {
            TrapEditorUtility.Ping(selectedTrap);
        }
        if (GUILayout.Button("+ New Upgrade"))
        {
            selectedUpgrade = TrapEditorUtility.CreateUpgrade("New Upgrade", selectedTrap, null, null);
            GUIUtility.ExitGUI();
        }
        if (GUILayout.Button("+ New Feature..."))
        {
            TrapEditorUtility.ShowFeatureTypeMenu(onFeatureTypePicked);
        }
        EditorGUILayout.EndHorizontal();

        StringBuilder builder = new StringBuilder(128);
        builder.Append("Base Stats: ");
        if (selectedTrap.BaseStatCount == 0)
        {
            builder.Append("none (open the trap and press 'Add Stats From Prefab')");
        }
        for (int i = 0; i < selectedTrap.BaseStatCount; i++)
        {
            TrapStatValue stat = selectedTrap.GetBaseStatAt(i);
            builder.Append(i > 0 ? ",  " : string.Empty).Append(UpgradeText.GetStatName(stat.Stat)).Append(' ').Append(UpgradeText.FormatValue(stat.Value));
        }
        builder.Append("\nFeatures: ");
        if (selectedTrap.FeatureCount == 0)
        {
            builder.Append("none");
        }
        for (int i = 0; i < selectedTrap.FeatureCount; i++)
        {
            builder.Append(i > 0 ? ",  " : string.Empty).Append(UpgradeText.GetFeatureName(selectedTrap.GetFeature(i)));
        }
        EditorGUILayout.HelpBox(builder.ToString(), MessageType.None);
    }

    private void CollectNodes()
    {
        nodes.Clear();
        depths.Clear();
        List<UpgradeData> all = TrapEditorUtility.Upgrades;
        for (int i = 0; i < all.Count; i++)
        {
            if (all[i] != null && all[i].Targets(selectedTrap))
            {
                nodes.Add(all[i]);
            }
        }
        nodes.Sort(nodeComparison);
        for (int i = 0; i < nodes.Count; i++)
        {
            GetDepth(nodes[i], 0);
        }
    }

    private int GetDepth(UpgradeData upgrade, int guard)
    {
        int depth;
        if (depths.TryGetValue(upgrade, out depth))
        {
            return depth;
        }
        depth = 0;
        if (guard < 16)
        {
            for (int i = 0; i < upgrade.RequirementCount; i++)
            {
                UpgradeData requirement = upgrade.GetRequirement(i);
                if (requirement != null && requirement != upgrade && nodes.Contains(requirement))
                {
                    depth = Mathf.Max(depth, GetDepth(requirement, guard + 1) + 1);
                }
            }
        }
        depths[upgrade] = depth;
        return depth;
    }

    private void DrawTree()
    {
        TrapEditorUtility.DrawSection("Upgrade Tree", "Click a box to edit it below. '+' adds an upgrade that requires it.");
        if (nodes.Count == 0)
        {
            EditorGUILayout.HelpBox("No upgrades for this trap yet. Press '+ New Upgrade'.", MessageType.Info);
            return;
        }

        int maxDepth = 0;
        columnRows.Clear();
        rects.Clear();
        for (int i = 0; i < nodes.Count; i++)
        {
            int depth = depths[nodes[i]];
            while (columnRows.Count <= depth)
            {
                columnRows.Add(0);
            }
            int row = columnRows[depth];
            columnRows[depth] = row + 1;
            maxDepth = Mathf.Max(maxDepth, depth);
            rects[nodes[i]] = new Rect(Padding + depth * (NodeWidth + GapX), Padding + row * (NodeHeight + GapY), NodeWidth, NodeHeight);
        }
        int maxRows = 0;
        for (int i = 0; i < columnRows.Count; i++)
        {
            maxRows = Mathf.Max(maxRows, columnRows[i]);
        }
        float width = Padding * 2f + (maxDepth + 1) * NodeWidth + maxDepth * GapX;
        float height = Padding * 2f + maxRows * NodeHeight + (maxRows - 1) * GapY;
        Rect area = GUILayoutUtility.GetRect(width, height, GUILayout.Width(width), GUILayout.Height(height));
        if (Event.current.type == EventType.Layout)
        {
            return;
        }
        EditorGUI.DrawRect(area, TreeBackground);
        for (int i = 0; i < nodes.Count; i++)
        {
            UpgradeData upgrade = nodes[i];
            Rect rect = rects[upgrade];
            rect.position += area.position;
            rects[upgrade] = rect;
        }
        DrawLinks();
        for (int i = 0; i < nodes.Count; i++)
        {
            DrawNode(nodes[i], rects[nodes[i]]);
        }
    }

    private void DrawLinks()
    {
        for (int i = 0; i < nodes.Count; i++)
        {
            UpgradeData upgrade = nodes[i];
            Rect to = rects[upgrade];
            for (int r = 0; r < upgrade.RequirementCount; r++)
            {
                UpgradeData requirement = upgrade.GetRequirement(r);
                Rect from;
                if (requirement == null || !rects.TryGetValue(requirement, out from))
                {
                    continue;
                }
                bool bad = upgrade.Branch != null && requirement.Branch != null && upgrade.Branch != requirement.Branch;
                Vector3 start = new Vector3(from.xMax, from.center.y, 0f);
                Vector3 end = new Vector3(to.xMin, to.center.y, 0f);
                Handles.DrawBezier(start, end, start + Vector3.right * 28f, end + Vector3.left * 28f, bad ? BadLinkColor : LinkColor, null, 2.5f);
            }
            for (int e = 0; e < upgrade.ExcludeCount; e++)
            {
                UpgradeData exclude = upgrade.GetExclude(e);
                Rect other;
                if (exclude == null || !rects.TryGetValue(exclude, out other))
                {
                    continue;
                }
                Handles.color = BadLinkColor;
                Handles.DrawDottedLine(to.center, other.center, 4f);
            }
        }
        Handles.color = Color.white;
    }

    private void DrawNode(UpgradeData upgrade, Rect rect)
    {
        bool selected = upgrade == selectedUpgrade;
        Color color = TrapEditorUtility.GetUpgradeColor(upgrade);
        EditorGUI.DrawRect(rect, selected ? Color.white : Color.black);
        Rect inner = new Rect(rect.x + 2f, rect.y + 2f, rect.width - 4f, rect.height - 4f);
        EditorGUI.DrawRect(inner, Color.Lerp(color, Color.black, 0.45f));
        EditorGUI.DrawRect(new Rect(inner.x, inner.y, 5f, inner.height), color);

        Rect line = new Rect(inner.x + 9f, inner.y + 2f, inner.width - 34f, 18f);
        GUI.Label(line, (upgrade.IsBranchRoot ? "★ " : string.Empty) + upgrade.DisplayName, titleStyle);
        line = new Rect(inner.x + 9f, inner.y + 20f, inner.width - 12f, 16f);
        GUI.Label(line, UpgradeText.Summarize(upgrade), textStyle);
        line.y += 16f;
        string footer = "$" + upgrade.Cost;
        if (upgrade.Branch != null)
        {
            footer += "   " + upgrade.Branch.DisplayName;
        }
        if (upgrade.TargetMode != UpgradeTargetMode.OneTrap)
        {
            footer += "   (" + UpgradeText.DescribeTarget(upgrade) + ")";
        }
        GUI.Label(line, footer, textStyle);

        int problems = UpgradeValidator.CountProblems(upgrade);
        if (problems > 0)
        {
            GUI.Label(new Rect(inner.xMax - 44f, line.y, 42f, 16f), "⚠ " + problems, warningStyle);
        }

        if (GUI.Button(new Rect(inner.xMax - 22f, inner.y + 2f, 20f, 18f), new GUIContent("+", "Add an upgrade that requires this one"), EditorStyles.miniButton))
        {
            selectedUpgrade = TrapEditorUtility.CreateUpgrade("New Upgrade", selectedTrap, null, upgrade);
            GUIUtility.ExitGUI();
        }
        if (GUI.Button(rect, GUIContent.none, GUIStyle.none))
        {
            selectedUpgrade = upgrade;
            GUI.FocusControl(null);
        }
    }

    private void DrawSelected()
    {
        TrapEditorUtility.DrawSection("Selected Upgrade", null);
        if (selectedUpgrade == null)
        {
            EditorGUILayout.HelpBox("Click a box in the tree to edit it here.", MessageType.None);
            return;
        }
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Show In Project"))
        {
            TrapEditorUtility.Ping(selectedUpgrade);
        }
        if (GUILayout.Button("+ Follow-up Upgrade"))
        {
            selectedUpgrade = TrapEditorUtility.CreateUpgrade("New Upgrade", selectedTrap, null, selectedUpgrade);
            GUIUtility.ExitGUI();
        }
        if (GUILayout.Button("Delete"))
        {
            if (EditorUtility.DisplayDialog("Delete Upgrade", "Delete '" + selectedUpgrade.DisplayName + "'? Players who bought it will lose it.", "Delete", "Cancel"))
            {
                TrapEditorUtility.DeleteUpgrade(selectedUpgrade);
                selectedUpgrade = null;
            }
            GUIUtility.ExitGUI();
        }
        EditorGUILayout.EndHorizontal();
        Editor.CreateCachedEditor(selectedUpgrade, null, ref upgradeEditor);
        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        upgradeEditor.OnInspectorGUI();
        EditorGUILayout.EndVertical();
    }

    private void OnFeatureTypePicked(object userData)
    {
        if (selectedTrap == null)
        {
            return;
        }
        Type type = (Type)userData;
        TrapEditorUtility.Ping(TrapEditorUtility.CreateFeature(type, "New " + TrapEditorUtility.GetFeatureTypeName(type), selectedTrap));
    }

    private int CountUpgrades(TrapDefinition trap)
    {
        int count = 0;
        List<UpgradeData> all = TrapEditorUtility.Upgrades;
        for (int i = 0; i < all.Count; i++)
        {
            if (all[i] != null && all[i].Targets(trap))
            {
                count++;
            }
        }
        return count;
    }

    private static int CompareNodes(UpgradeData a, UpgradeData b)
    {
        string branchA = a.Branch != null ? a.Branch.DisplayName : string.Empty;
        string branchB = b.Branch != null ? b.Branch.DisplayName : string.Empty;
        int byBranch = string.CompareOrdinal(branchA, branchB);
        if (byBranch != 0)
        {
            return byBranch;
        }
        if (a.IsBranchRoot != b.IsBranchRoot)
        {
            return a.IsBranchRoot ? -1 : 1;
        }
        return string.CompareOrdinal(a.DisplayName, b.DisplayName);
    }

    private static void CreateDatabase()
    {
        TrapEditorUtility.EnsureFolder("Assets/Data/TrapData");
        UpgradeDatabase database = CreateInstance<UpgradeDatabase>();
        AssetDatabase.CreateAsset(database, AssetDatabase.GenerateUniqueAssetPath("Assets/Data/TrapData/UpgradeDatabase.asset"));
        AssetDatabase.SaveAssets();
        TrapEditorUtility.Invalidate();
        TrapEditorUtility.Ping(database);
    }

    private void EnsureStyles()
    {
        if (titleStyle != null)
        {
            return;
        }
        titleStyle = new GUIStyle(EditorStyles.boldLabel);
        titleStyle.normal.textColor = Color.white;
        titleStyle.clipping = TextClipping.Clip;
        textStyle = new GUIStyle(EditorStyles.miniLabel);
        textStyle.normal.textColor = new Color(0.9f, 0.9f, 0.9f);
        textStyle.clipping = TextClipping.Clip;
        warningStyle = new GUIStyle(EditorStyles.miniBoldLabel);
        warningStyle.normal.textColor = new Color(1f, 0.8f, 0.2f);
        warningStyle.alignment = TextAnchor.MiddleRight;
    }
}
