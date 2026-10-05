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
    private const float DragThreshold = 5f;
    private const string LayoutFolder = "Assets/Data/TrapData/Layouts";
    private static readonly Color DropColor = new Color(0.3f, 0.75f, 1f);

    private static readonly Color TreeBackground = new Color(0.16f, 0.16f, 0.17f);
    private static readonly Color LinkColor = new Color(0.85f, 0.85f, 0.85f, 0.8f);
    private static readonly Color BadLinkColor = new Color(1f, 0.35f, 0.3f, 0.9f);
    private static readonly Color LinkSourceColor = new Color(1f, 0.85f, 0.2f);
    private static readonly Color[] GroupColors =
    {
        new Color(1f, 0.35f, 0.3f),
        new Color(1f, 0.8f, 0.2f),
        new Color(0.3f, 0.9f, 0.5f),
        new Color(0.35f, 0.75f, 1f),
        new Color(0.9f, 0.45f, 1f)
    };

    [SerializeField] private TrapDefinition selectedTrap;
    [SerializeField] private UpgradeData selectedUpgrade;

    private UpgradeData linkSource;
    private UpgradeData menuSource;
    private GenericMenu.MenuFunction2 onExclusivePicked;

    private readonly List<UpgradeData> nodes = new List<UpgradeData>();
    private readonly Dictionary<UpgradeData, int> depths = new Dictionary<UpgradeData, int>();
    private readonly Dictionary<UpgradeData, Rect> rects = new Dictionary<UpgradeData, Rect>();
    private readonly Dictionary<UpgradeData, int> orderIndex = new Dictionary<UpgradeData, int>();
    private readonly Dictionary<UpgradeData, UpgradeData> parentOf = new Dictionary<UpgradeData, UpgradeData>();
    private readonly Dictionary<UpgradeData, float> rowOf = new Dictionary<UpgradeData, float>();
    private readonly Dictionary<UpgradeData, Vector2> rangeOf = new Dictionary<UpgradeData, Vector2>();
    private readonly List<UpgradeData> siblings = new List<UpgradeData>();
    private Comparison<UpgradeData> nodeComparison;
    private TrapUpgradeLayout layout;
    private TrapDefinition layoutTrap;
    private bool layoutSearched;
    private Rect treeArea;
    private int rowCursor;
    private UpgradeData pressNode;
    private Vector2 pressPosition;
    private bool dragging;
    private int dropIndex = -1;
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
        onExclusivePicked = OnExclusivePicked;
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
        layoutSearched = false;
        Repaint();
    }

    private void OnGUI()
    {
        EnsureStyles();
        if ((linkSource != null || pressNode != null) && Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Escape)
        {
            linkSource = null;
            CancelDrag();
            Event.current.Use();
            Repaint();
            GUIUtility.ExitGUI();
        }
        if (selectedUpgrade != null && Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Delete && !EditorGUIUtility.editingTextField)
        {
            Event.current.Use();
            DeleteSelected();
        }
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
                linkSource = null;
                CancelDrag();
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
        EditorGUILayout.LabelField("→ requires (buy first)\n┅ same outline color = pick only one\n⇄ on a box, then click another box to link / unlink. Right-click a box for a menu.", EditorStyles.wordWrappedMiniLabel);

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
            builder.Append("none");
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
        GetLayout(false);
        orderIndex.Clear();
        if (layout != null)
        {
            List<UpgradeData> order = layout.NodeOrder;
            for (int i = 0; i < order.Count; i++)
            {
                if (order[i] != null && !orderIndex.ContainsKey(order[i]))
                {
                    orderIndex.Add(order[i], i);
                }
            }
        }
        nodes.Sort(nodeComparison);
        for (int i = 0; i < nodes.Count; i++)
        {
            GetDepth(nodes[i], 0);
        }
        BuildParents();
    }

    private void BuildParents()
    {
        parentOf.Clear();
        for (int i = 0; i < nodes.Count; i++)
        {
            UpgradeData upgrade = nodes[i];
            for (int r = 0; r < upgrade.RequirementCount; r++)
            {
                UpgradeData requirement = upgrade.GetRequirement(r);
                int depth;
                if (requirement != null && requirement != upgrade && depths.TryGetValue(requirement, out depth) && depth < depths[upgrade])
                {
                    parentOf[upgrade] = requirement;
                    break;
                }
            }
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
        TrapEditorUtility.DrawSection("Upgrade Tree", null);
        if (linkSource != null)
        {
            EditorGUILayout.HelpBox("Click the upgrade that can only be picked instead of '" + linkSource.DisplayName + "'. Click a linked one to unlink. Esc to cancel.", MessageType.Info);
        }
        if (nodes.Count == 0)
        {
            EditorGUILayout.HelpBox("No upgrades for this trap yet. Press '+ New Upgrade'.", MessageType.Info);
            return;
        }
        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField("Drag a box up/down to reorder it with its children.", EditorStyles.wordWrappedMiniLabel);
        using (new EditorGUI.DisabledScope(layout == null || layout.IsEmpty))
        {
            if (GUILayout.Button(new GUIContent("Auto Arrange", "Forget the custom order and arrange automatically."), EditorStyles.miniButton, GUILayout.Width(90f)))
            {
                Undo.RecordObject(layout, "Auto Arrange Upgrades");
                layout.NodeOrder.Clear();
                SaveLayout();
                GUIUtility.ExitGUI();
            }
        }
        EditorGUILayout.EndHorizontal();

        PlaceNodes();
        int maxDepth = 0;
        for (int i = 0; i < nodes.Count; i++)
        {
            maxDepth = Mathf.Max(maxDepth, depths[nodes[i]]);
        }
        int rows = Mathf.Max(1, rowCursor);
        float width = Padding * 2f + (maxDepth + 1) * NodeWidth + maxDepth * GapX;
        float height = Padding * 2f + rows * NodeHeight + (rows - 1) * GapY;
        Rect area = GUILayoutUtility.GetRect(width, height, GUILayout.Width(width), GUILayout.Height(height));
        if (Event.current.type == EventType.Layout)
        {
            return;
        }
        treeArea = area;
        rects.Clear();
        for (int i = 0; i < nodes.Count; i++)
        {
            UpgradeData upgrade = nodes[i];
            float x = area.x + Padding + depths[upgrade] * (NodeWidth + GapX);
            float y = area.y + Padding + rowOf[upgrade] * (NodeHeight + GapY);
            rects[upgrade] = new Rect(x, y, NodeWidth, NodeHeight);
        }
        EditorGUI.DrawRect(area, TreeBackground);
        DrawLinks();
        for (int i = 0; i < nodes.Count; i++)
        {
            DrawNode(nodes[i], rects[nodes[i]]);
        }
        HandleTreeInput();
        if (dragging && Event.current.type == EventType.Repaint)
        {
            DrawDropIndicator();
        }
    }

    private void PlaceNodes()
    {
        rowOf.Clear();
        rangeOf.Clear();
        rowCursor = 0;
        for (int i = 0; i < nodes.Count; i++)
        {
            UpgradeData upgrade = nodes[i];
            if (!parentOf.ContainsKey(upgrade) && !rowOf.ContainsKey(upgrade))
            {
                PlaceSubtree(upgrade);
            }
        }
        for (int i = 0; i < nodes.Count; i++)
        {
            if (!rowOf.ContainsKey(nodes[i]))
            {
                PlaceSubtree(nodes[i]);
            }
        }
    }

    private void PlaceSubtree(UpgradeData upgrade)
    {
        rowOf[upgrade] = 0f;
        bool hasChild = false;
        float first = 0f;
        float last = 0f;
        float min = float.MaxValue;
        float max = float.MinValue;
        for (int i = 0; i < nodes.Count; i++)
        {
            UpgradeData child = nodes[i];
            UpgradeData parent;
            if (rowOf.ContainsKey(child) || !parentOf.TryGetValue(child, out parent) || parent != upgrade)
            {
                continue;
            }
            PlaceSubtree(child);
            float row = rowOf[child];
            if (!hasChild)
            {
                first = row;
                hasChild = true;
            }
            last = row;
            Vector2 range = rangeOf[child];
            min = Mathf.Min(min, range.x);
            max = Mathf.Max(max, range.y);
        }
        if (!hasChild)
        {
            float row = rowCursor;
            rowCursor++;
            rowOf[upgrade] = row;
            rangeOf[upgrade] = new Vector2(row, row);
            return;
        }
        rowOf[upgrade] = (first + last) * 0.5f;
        rangeOf[upgrade] = new Vector2(min, max);
    }

    private void HandleTreeInput()
    {
        int id = GUIUtility.GetControlID(FocusType.Passive);
        Event current = Event.current;
        switch (current.GetTypeForControl(id))
        {
            case EventType.MouseDown:
                if (current.button != 0)
                {
                    break;
                }
                pressNode = FindNodeAt(current.mousePosition);
                if (pressNode != null)
                {
                    pressPosition = current.mousePosition;
                    dragging = false;
                    dropIndex = -1;
                    GUIUtility.hotControl = id;
                    current.Use();
                }
                break;
            case EventType.MouseDrag:
                if (GUIUtility.hotControl != id)
                {
                    break;
                }
                if (!dragging && linkSource == null && (current.mousePosition - pressPosition).sqrMagnitude > DragThreshold * DragThreshold)
                {
                    dragging = true;
                }
                if (dragging)
                {
                    dropIndex = GetNodeDropIndex(current.mousePosition.y);
                    Repaint();
                }
                current.Use();
                break;
            case EventType.MouseUp:
                if (GUIUtility.hotControl != id)
                {
                    break;
                }
                GUIUtility.hotControl = 0;
                current.Use();
                UpgradeData node = pressNode;
                bool wasDragging = dragging;
                int index = dropIndex;
                CancelDrag();
                if (wasDragging)
                {
                    ApplyNodeDrop(node, index);
                    GUIUtility.ExitGUI();
                }
                else if (node != null)
                {
                    OnNodeClicked(node);
                }
                break;
        }
    }

    private void CancelDrag()
    {
        if (pressNode != null)
        {
            GUIUtility.hotControl = 0;
        }
        pressNode = null;
        dragging = false;
        dropIndex = -1;
    }

    private UpgradeData FindNodeAt(Vector2 position)
    {
        for (int i = nodes.Count - 1; i >= 0; i--)
        {
            Rect rect;
            if (rects.TryGetValue(nodes[i], out rect) && rect.Contains(position))
            {
                return nodes[i];
            }
        }
        return null;
    }

    private void CollectSiblings(UpgradeData upgrade, bool includeSelf)
    {
        siblings.Clear();
        UpgradeData parent;
        parentOf.TryGetValue(upgrade, out parent);
        for (int i = 0; i < nodes.Count; i++)
        {
            UpgradeData other = nodes[i];
            UpgradeData otherParent;
            parentOf.TryGetValue(other, out otherParent);
            if (otherParent == parent && (includeSelf || other != upgrade))
            {
                siblings.Add(other);
            }
        }
    }

    private float GetSubtreeTop(UpgradeData upgrade)
    {
        return treeArea.y + Padding + rangeOf[upgrade].x * (NodeHeight + GapY);
    }

    private float GetSubtreeBottom(UpgradeData upgrade)
    {
        return treeArea.y + Padding + rangeOf[upgrade].y * (NodeHeight + GapY) + NodeHeight;
    }

    private int GetNodeDropIndex(float mouseY)
    {
        CollectSiblings(pressNode, false);
        int index = 0;
        for (int i = 0; i < siblings.Count; i++)
        {
            if ((GetSubtreeTop(siblings[i]) + GetSubtreeBottom(siblings[i])) * 0.5f < mouseY)
            {
                index = i + 1;
            }
        }
        return index;
    }

    private void DrawDropIndicator()
    {
        if (pressNode == null)
        {
            return;
        }
        Rect dragged = rects[pressNode];
        EditorGUI.DrawRect(dragged, new Color(DropColor.r, DropColor.g, DropColor.b, 0.25f));
        CollectSiblings(pressNode, false);
        if (siblings.Count == 0 || dropIndex < 0)
        {
            return;
        }
        float y = dropIndex < siblings.Count ? GetSubtreeTop(siblings[dropIndex]) - GapY * 0.5f : GetSubtreeBottom(siblings[siblings.Count - 1]) + GapY * 0.5f;
        EditorGUI.DrawRect(new Rect(dragged.x - 6f, y - 1.5f, NodeWidth + 12f, 3f), DropColor);
    }

    private void ApplyNodeDrop(UpgradeData upgrade, int index)
    {
        CollectSiblings(upgrade, true);
        if (siblings.Count < 2 || index < 0)
        {
            return;
        }
        siblings.Remove(upgrade);
        siblings.Insert(Mathf.Clamp(index, 0, siblings.Count), upgrade);
        int next = 0;
        for (int i = 0; i < nodes.Count; i++)
        {
            if (siblings.Contains(nodes[i]))
            {
                nodes[i] = siblings[next];
                next++;
            }
        }
        TrapUpgradeLayout target = GetLayout(true);
        Undo.RecordObject(target, "Reorder Upgrades");
        target.NodeOrder.Clear();
        target.NodeOrder.AddRange(nodes);
        SaveLayout();
    }

    private TrapUpgradeLayout GetLayout(bool create)
    {
        if (layoutTrap != selectedTrap)
        {
            layoutTrap = selectedTrap;
            layout = null;
            layoutSearched = false;
        }
        if (layout == null && !layoutSearched)
        {
            layoutSearched = true;
            string[] guids = AssetDatabase.FindAssets("t:" + typeof(TrapUpgradeLayout).Name);
            for (int i = 0; i < guids.Length; i++)
            {
                TrapUpgradeLayout candidate = AssetDatabase.LoadAssetAtPath<TrapUpgradeLayout>(AssetDatabase.GUIDToAssetPath(guids[i]));
                if (candidate != null && candidate.Trap == selectedTrap)
                {
                    layout = candidate;
                    break;
                }
            }
        }
        if (layout == null && create && selectedTrap != null)
        {
            TrapEditorUtility.EnsureFolder(LayoutFolder);
            layout = CreateInstance<TrapUpgradeLayout>();
            layout.Initialize(selectedTrap);
            string name = TrapEditorUtility.MakeId(string.Empty, string.IsNullOrEmpty(selectedTrap.Id) ? selectedTrap.name : selectedTrap.Id);
            AssetDatabase.CreateAsset(layout, AssetDatabase.GenerateUniqueAssetPath(LayoutFolder + "/" + name + "_layout.asset"));
        }
        return layout;
    }

    private void SaveLayout()
    {
        EditorUtility.SetDirty(layout);
        AssetDatabase.SaveAssets();
        Repaint();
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
                bool bad = TrapEditorUtility.IsExclusive(upgrade, requirement);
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
                Handles.color = GetGroupColor(upgrade);
                Handles.DrawDottedLine(to.center, other.center, 4f);
            }
        }
        Handles.color = Color.white;
    }

    private void DrawNode(UpgradeData upgrade, Rect rect)
    {
        bool selected = upgrade == selectedUpgrade;
        bool linking = linkSource != null;
        bool linkable = linking && upgrade != linkSource && (TrapEditorUtility.CanLinkExclusive(linkSource, upgrade) || TrapEditorUtility.IsExclusive(linkSource, upgrade));
        Color color = TrapEditorUtility.GetUpgradeColor(upgrade);
        Color border = Color.black;
        if (upgrade.ExcludeCount > 0)
        {
            border = GetGroupColor(upgrade);
        }
        if (selected)
        {
            border = Color.white;
        }
        if (upgrade == linkSource)
        {
            border = LinkSourceColor;
        }
        EditorGUI.DrawRect(rect, border);
        float thickness = upgrade.ExcludeCount > 0 || upgrade == linkSource ? 3f : 2f;
        Rect inner = new Rect(rect.x + thickness, rect.y + thickness, rect.width - thickness * 2f, rect.height - thickness * 2f);
        EditorGUI.DrawRect(inner, Color.Lerp(color, Color.black, 0.45f));
        EditorGUI.DrawRect(new Rect(inner.x, inner.y, 5f, inner.height), color);

        Rect line = new Rect(inner.x + 9f, inner.y + 2f, inner.width - 56f, 18f);
        GUI.Label(line, upgrade.DisplayName, titleStyle);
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

        if (upgrade.ExcludeCount > 0)
        {
            GUI.Label(new Rect(inner.xMax - 90f, line.y, 46f, 16f), "pick 1", warningStyle);
        }

        if (linking && !linkable && upgrade != linkSource)
        {
            EditorGUI.DrawRect(rect, new Color(0f, 0f, 0f, 0.55f));
        }

        if (GUI.Button(new Rect(inner.xMax - 44f, inner.y + 2f, 20f, 18f), new GUIContent("⇄", "Pick only one: click this, then click the other upgrade"), EditorStyles.miniButton))
        {
            linkSource = linkSource == upgrade ? null : upgrade;
            GUIUtility.ExitGUI();
        }
        if (GUI.Button(new Rect(inner.xMax - 22f, inner.y + 2f, 20f, 18f), new GUIContent("+", "Add an upgrade that requires this one"), EditorStyles.miniButton))
        {
            selectedUpgrade = TrapEditorUtility.CreateUpgrade("New Upgrade", selectedTrap, null, upgrade);
            GUIUtility.ExitGUI();
        }
        Event current = Event.current;
        if (current.type == EventType.ContextClick && rect.Contains(current.mousePosition))
        {
            ShowExclusiveMenu(upgrade);
            current.Use();
        }
    }

    private void OnNodeClicked(UpgradeData upgrade)
    {
        if (linkSource != null)
        {
            if (upgrade != linkSource && (TrapEditorUtility.CanLinkExclusive(linkSource, upgrade) || TrapEditorUtility.IsExclusive(linkSource, upgrade)))
            {
                TrapEditorUtility.ToggleExclusive(linkSource, upgrade);
            }
            linkSource = null;
            GUIUtility.ExitGUI();
        }
        selectedUpgrade = upgrade;
        GUI.FocusControl(null);
        Repaint();
        GUIUtility.ExitGUI();
    }

    private Color GetGroupColor(UpgradeData upgrade)
    {
        int group = nodes.IndexOf(upgrade);
        for (int i = 0; i < upgrade.ExcludeCount; i++)
        {
            int index = nodes.IndexOf(upgrade.GetExclude(i));
            if (index >= 0 && index < group)
            {
                group = index;
            }
        }
        return GroupColors[Mathf.Max(0, group) % GroupColors.Length];
    }

    private void ShowExclusiveMenu(UpgradeData upgrade)
    {
        menuSource = upgrade;
        GenericMenu menu = new GenericMenu();
        for (int i = 0; i < nodes.Count; i++)
        {
            UpgradeData other = nodes[i];
            if (other == upgrade)
            {
                continue;
            }
            bool linked = TrapEditorUtility.IsExclusive(upgrade, other);
            GUIContent label = new GUIContent((linked ? "Unlink (pick only one)/" : "Pick only one with/") + other.DisplayName);
            if (linked || TrapEditorUtility.CanLinkExclusive(upgrade, other))
            {
                menu.AddItem(label, linked, onExclusivePicked, other);
            }
            else
            {
                menu.AddDisabledItem(label);
            }
        }
        menu.ShowAsContext();
    }

    private void OnExclusivePicked(object userData)
    {
        if (menuSource != null)
        {
            TrapEditorUtility.ToggleExclusive(menuSource, (UpgradeData)userData);
            menuSource = null;
            Repaint();
        }
    }

    private void DrawSelected()
    {
        TrapEditorUtility.DrawSection("Selected Upgrade", null);
        if (selectedUpgrade == null)
        {
            EditorGUILayout.LabelField("Click a box in the tree.", EditorStyles.miniLabel);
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
            DeleteSelected();
        }
        EditorGUILayout.EndHorizontal();
        Editor.CreateCachedEditor(selectedUpgrade, null, ref upgradeEditor);
        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        upgradeEditor.OnInspectorGUI();
        EditorGUILayout.EndVertical();
    }

    private void DeleteSelected()
    {
        if (EditorUtility.DisplayDialog("Delete Upgrade", "Delete '" + selectedUpgrade.DisplayName + "'? Players who bought it will lose it.", "Delete", "Cancel"))
        {
            TrapEditorUtility.DeleteUpgrade(selectedUpgrade);
            selectedUpgrade = null;
            linkSource = null;
            CancelDrag();
        }
        Repaint();
        GUIUtility.ExitGUI();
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

    private int CompareNodes(UpgradeData a, UpgradeData b)
    {
        int orderA;
        int orderB;
        if (!orderIndex.TryGetValue(a, out orderA))
        {
            orderA = int.MaxValue;
        }
        if (!orderIndex.TryGetValue(b, out orderB))
        {
            orderB = int.MaxValue;
        }
        if (orderA != orderB)
        {
            return orderA < orderB ? -1 : 1;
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
