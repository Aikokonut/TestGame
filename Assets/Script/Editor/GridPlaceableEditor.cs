using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(GridPlaceable))]
public class GridPlaceableEditor : Editor
{
    private static readonly Vector3[] Corners = new Vector3[4];
    private static readonly List<SpriteRenderer> Renderers = new List<SpriteRenderer>(8);
    private static float previewCellSize = 0.5f;

    private SerializedProperty definitionProp;
    private SerializedProperty useGroundPointProp;
    private SerializedProperty groundPointProp;

    private void OnEnable()
    {
        definitionProp = serializedObject.FindProperty("definition");
        useGroundPointProp = serializedObject.FindProperty("useGroundPoint");
        groundPointProp = serializedObject.FindProperty("groundPoint");
    }

    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        EditorGUILayout.PropertyField(definitionProp);
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Ground Point", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(useGroundPointProp, new GUIContent("Use Ground Point"));
        using (new EditorGUI.DisabledScope(!useGroundPointProp.boolValue))
        {
            EditorGUILayout.PropertyField(groundPointProp, new GUIContent("Ground Point (local)"));
        }
        previewCellSize = Mathf.Max(0.01f, EditorGUILayout.FloatField("Preview Cell Size", previewCellSize));

        if (GUILayout.Button("Auto Ground Point (bottom center of all sprites)"))
        {
            Vector2 point;
            if (TryGetSpriteBottom(((GridPlaceable)target).transform, out point))
            {
                useGroundPointProp.boolValue = true;
                groundPointProp.vector2Value = point;
            }
        }

        if (definitionProp.objectReferenceValue == null)
        {
            EditorGUILayout.HelpBox("Assign Definition to preview the footprint in the Scene view.", MessageType.Info);
        }
        else if (useGroundPointProp.boolValue)
        {
            EditorGUILayout.HelpBox("Open the prefab and drag the yellow dot in the Scene view to the point that touches the ground. The green box is the footprint, its bottom edge is the ground.", MessageType.None);
        }
        serializedObject.ApplyModifiedProperties();
    }

    private void OnSceneGUI()
    {
        GridPlaceable placeable = (GridPlaceable)target;
        if (!placeable.UseGroundPoint)
        {
            return;
        }

        Transform root = placeable.transform;
        Vector3 world = root.TransformPoint(placeable.GroundPoint);
        float handleSize = HandleUtility.GetHandleSize(world) * 0.08f;

        if (placeable.Definition != null)
        {
            DrawFootprint(world, placeable.Definition.Footprint.Size);
        }

        Handles.color = Color.yellow;
        EditorGUI.BeginChangeCheck();
        Vector3 moved = Handles.FreeMoveHandle(world, handleSize, Vector3.zero, Handles.DotHandleCap);
        if (EditorGUI.EndChangeCheck())
        {
            serializedObject.Update();
            groundPointProp.vector2Value = root.InverseTransformPoint(moved);
            serializedObject.ApplyModifiedProperties();
        }
    }

    private static void DrawFootprint(Vector3 bottomCenter, Vector2Int size)
    {
        float width = size.x * previewCellSize;
        float height = size.y * previewCellSize;
        float left = bottomCenter.x - width * 0.5f;
        float bottom = bottomCenter.y;

        Corners[0] = new Vector3(left, bottom, 0f);
        Corners[1] = new Vector3(left, bottom + height, 0f);
        Corners[2] = new Vector3(left + width, bottom + height, 0f);
        Corners[3] = new Vector3(left + width, bottom, 0f);
        Handles.DrawSolidRectangleWithOutline(Corners, new Color(0.2f, 1f, 0.3f, 0.12f), new Color(0.2f, 1f, 0.3f, 0.9f));

        Handles.color = new Color(0.2f, 1f, 0.3f, 0.35f);
        for (int x = 1; x < size.x; x++)
        {
            float px = left + x * previewCellSize;
            Handles.DrawLine(new Vector3(px, bottom, 0f), new Vector3(px, bottom + height, 0f));
        }
        for (int y = 1; y < size.y; y++)
        {
            float py = bottom + y * previewCellSize;
            Handles.DrawLine(new Vector3(left, py, 0f), new Vector3(left + width, py, 0f));
        }

        Handles.color = new Color(0.6f, 0.4f, 0.2f, 1f);
        Handles.DrawLine(new Vector3(left - previewCellSize, bottom, 0f), new Vector3(left + width + previewCellSize, bottom, 0f), 3f);
    }

    private static bool TryGetSpriteBottom(Transform root, out Vector2 point)
    {
        point = Vector2.zero;
        root.GetComponentsInChildren(true, Renderers);
        Matrix4x4 toRoot = root.worldToLocalMatrix;
        bool found = false;
        float minX = 0f;
        float maxX = 0f;
        float minY = 0f;

        for (int i = 0; i < Renderers.Count; i++)
        {
            SpriteRenderer renderer = Renderers[i];
            if (renderer.sprite == null || !renderer.enabled || !IsActiveUnder(renderer.transform, root))
            {
                continue;
            }

            Vector2 center;
            Vector2 extents;
            GetLocalRect(renderer, out center, out extents);
            Matrix4x4 matrix = toRoot * renderer.transform.localToWorldMatrix;
            for (int c = 0; c < 4; c++)
            {
                float sx = (c & 1) == 0 ? -1f : 1f;
                float sy = (c & 2) == 0 ? -1f : 1f;
                Vector3 corner = matrix.MultiplyPoint3x4(new Vector3(center.x + extents.x * sx, center.y + extents.y * sy, 0f));
                if (!found)
                {
                    minX = corner.x;
                    maxX = corner.x;
                    minY = corner.y;
                    found = true;
                    continue;
                }
                minX = Mathf.Min(minX, corner.x);
                maxX = Mathf.Max(maxX, corner.x);
                minY = Mathf.Min(minY, corner.y);
            }
        }
        Renderers.Clear();

        if (found)
        {
            point = new Vector2((minX + maxX) * 0.5f, minY);
        }
        return found;
    }

    private static void GetLocalRect(SpriteRenderer renderer, out Vector2 center, out Vector2 extents)
    {
        Sprite sprite = renderer.sprite;
        if (renderer.drawMode == SpriteDrawMode.Simple)
        {
            Bounds bounds = sprite.bounds;
            center = bounds.center;
            extents = bounds.extents;
        }
        else
        {
            Vector2 size = renderer.size;
            Vector2 pivot = new Vector2(sprite.pivot.x / sprite.rect.width, sprite.pivot.y / sprite.rect.height);
            center = new Vector2((0.5f - pivot.x) * size.x, (0.5f - pivot.y) * size.y);
            extents = size * 0.5f;
        }
        if (renderer.flipX)
        {
            center.x = -center.x;
        }
        if (renderer.flipY)
        {
            center.y = -center.y;
        }
    }

    private static bool IsActiveUnder(Transform target, Transform root)
    {
        while (target != null && target != root)
        {
            if (!target.gameObject.activeSelf)
            {
                return false;
            }
            target = target.parent;
        }
        return true;
    }
}
