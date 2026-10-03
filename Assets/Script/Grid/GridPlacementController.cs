using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public class GridPlacementController : MonoBehaviour
{
    [SerializeField] private GridSystem grid;
    [SerializeField] private GridVisual visual;
    [SerializeField] private Camera worldCamera;
    [SerializeField] private SpriteRenderer ghostRenderer;
    [SerializeField] private Color ghostValidColor = new Color(1f, 1f, 1f, 0.6f);
    [SerializeField] private Color ghostInvalidColor = new Color(1f, 0.4f, 0.4f, 0.6f);
    [SerializeField] private Transform placedRoot;
    [SerializeField] private CameraDrag cameraDrag;
    [SerializeField] private RectTransform[] sellZones = new RectTransform[0];

    public event Action<GridPlaceable> Placed;
    public event Action<GridPlaceable> Moved;
    public event Action<GridPlaceable> Sold;
    public event Action Cancelled;
    public event Action StateChanged;

    private Transform cameraTransform;
    private Transform ghostTransform;
    private InputAction pointAction;
    private InputAction releaseAction;
    private InputAction cancelAction;
    private Action<InputAction.CallbackContext> onPoint;
    private Action<InputAction.CallbackContext> onClick;
    private Action<InputAction.CallbackContext> onCancel;
    private PointerEventData pointerData;
    private List<RaycastResult> raycastResults;
    private List<SpriteRenderer> sourceRenderers;
    private List<SpriteRenderer> ghostParts;
    private int ghostPartCount;
    private GridPlaceable ghostSource;
    private Vector2 ghostScale;
    private TrapDefinition currentDefinition;
    private GridPlaceable movingPlaceable;
    private Vector2Int currentSize;
    private Vector2Int currentAnchor;
    private Vector2Int currentOrigin;
    private Vector2Int pendingOrigin;
    private int currentRotation;
    private bool hasOrigin;
    private bool isPlacing;
    private bool dragging;
    private bool pending;
    private bool gridShown;
    private bool interactable = true;

    public bool IsPlacing
    {
        get { return isPlacing; }
    }

    public bool IsPending
    {
        get { return pending; }
    }

    public bool IsMoving
    {
        get { return movingPlaceable != null; }
    }

    public bool CanConfirm
    {
        get { return pending && !dragging && movingPlaceable == null && IsValid(currentDefinition, currentOrigin, currentSize); }
    }

    private void Awake()
    {
        cameraTransform = worldCamera.transform;
        if (cameraDrag == null)
        {
            worldCamera.TryGetComponent(out cameraDrag);
        }
        ghostTransform = ghostRenderer.transform;
        ghostRenderer.enabled = false;
        raycastResults = new List<RaycastResult>(8);
        sourceRenderers = new List<SpriteRenderer>(8);
        ghostParts = new List<SpriteRenderer>(8);
        pointAction = new InputAction("Point", InputActionType.PassThrough, "<Pointer>/position");
        releaseAction = new InputAction("Press", InputActionType.Button, "<Pointer>/press");
        cancelAction = new InputAction("Cancel", InputActionType.Button, "<Keyboard>/escape");
        cancelAction.AddBinding("<Mouse>/rightButton");
        onPoint = OnPoint;
        onClick = OnClick;
        onCancel = OnCancel;
    }

    private void OnEnable()
    {
        releaseAction.performed += onClick;
        releaseAction.canceled += onClick;
        cancelAction.performed += onCancel;
        pointAction.Enable();
        releaseAction.Enable();
        cancelAction.Enable();
    }

    private void OnDisable()
    {
        CancelPlacement();
        releaseAction.performed -= onClick;
        releaseAction.canceled -= onClick;
        cancelAction.performed -= onCancel;
        pointAction.Disable();
        releaseAction.Disable();
        cancelAction.Disable();
    }

    private void OnDestroy()
    {
        pointAction.Dispose();
        releaseAction.Dispose();
        cancelAction.Dispose();
    }

    public void SetInteractable(bool value)
    {
        interactable = value;
        if (!value)
        {
            CancelPlacement();
        }
    }

    public bool BeginPlacement(TrapDefinition definition)
    {
        if (!interactable || definition == null || definition.Prefab == null)
        {
            return false;
        }

        CancelPlacement();
        currentDefinition = definition;
        currentRotation = 0;
        StartDrag(definition.Prefab);
        return true;
    }

    public GridPlaceable ConfirmPlacement()
    {
        if (!CanConfirm)
        {
            return null;
        }

        GridPlaceable placed = Spawn(currentDefinition, currentOrigin, currentRotation);
        EndDrag();
        if (Placed != null)
        {
            Placed(placed);
        }
        return placed;
    }

    public void RotatePlacement()
    {
        if (!isPlacing || movingPlaceable != null)
        {
            return;
        }

        currentRotation = (currentRotation + 1) & 3;
        ApplyRotation();
        if (hasOrigin)
        {
            RefreshGhost(currentOrigin);
        }
        NotifyStateChanged();
    }

    public GridPlaceable PlaceImmediate(TrapDefinition definition, Vector2Int origin)
    {
        if (definition == null || definition.Prefab == null || !IsValid(definition, origin))
        {
            return null;
        }
        return Spawn(definition, origin, 0);
    }

    public bool IsValid(TrapDefinition definition, Vector2Int origin)
    {
        return IsValid(definition, origin, definition.Footprint.Size);
    }

    private bool IsValid(TrapDefinition definition, Vector2Int origin, Vector2Int size)
    {
        if (!grid.CanPlace(origin, size))
        {
            return false;
        }
        return !definition.PlacementRules.RequireSupport || grid.HasSupport(origin, size);
    }

    public void CancelPlacement()
    {
        if (!isPlacing)
        {
            return;
        }

        if (movingPlaceable != null)
        {
            GridPlaceable placeable = movingPlaceable;
            movingPlaceable = null;
            grid.TryOccupy(placeable.OriginCell, placeable.Size, placeable);
            placeable.gameObject.SetActive(true);
            EndDrag();
            return;
        }

        EndDrag();
        if (Cancelled != null)
        {
            Cancelled();
        }
    }

    private GridPlaceable Spawn(TrapDefinition definition, Vector2Int origin, int rotation)
    {
        Vector2Int size = RotateSize(definition.Footprint.Size, rotation);
        GridPlaceable source;
        definition.Prefab.TryGetComponent(out source);
        Vector2 position = GetPlacementPosition(source, definition.Footprint.Size, origin, size, rotation, definition.Prefab.transform.localScale);
        GameObject instance = Instantiate(definition.Prefab, position, Quaternion.Euler(0f, 0f, rotation * 90f), placedRoot);
        GridPlaceable placeable;
        if (!instance.TryGetComponent(out placeable))
        {
            placeable = instance.AddComponent<GridPlaceable>();
        }
        placeable.Initialize(definition, origin);
        placeable.SetRotation(rotation);
        grid.TryOccupy(origin, size, placeable);
        return placeable;
    }

    private void StartDrag(GameObject visualSource)
    {
        ApplyRotation();
        hasOrigin = false;
        isPlacing = true;
        pending = false;

        visualSource.TryGetComponent(out ghostSource);
        BuildGhost(visualSource.transform);

        ShowGrid();
        if (cameraDrag != null)
        {
            cameraDrag.enabled = false;
        }
        StartDragging(pointAction.ReadValue<Vector2>());
        NotifyStateChanged();
    }

    private void StartDragging(Vector2 screen)
    {
        dragging = true;
        pointAction.performed += onPoint;
        UpdatePointer(screen);
    }

    private void StopDragging()
    {
        if (!dragging)
        {
            return;
        }
        dragging = false;
        pointAction.performed -= onPoint;
    }

    private void EndDrag()
    {
        isPlacing = false;
        pending = false;
        StopDragging();
        currentDefinition = null;
        ghostSource = null;
        HideGhost();
        HideGrid();
        if (cameraDrag != null)
        {
            cameraDrag.enabled = true;
        }
        NotifyStateChanged();
    }

    private void ShowGrid()
    {
        if (!gridShown)
        {
            gridShown = true;
            visual.Show();
        }
    }

    private void HideGrid()
    {
        if (gridShown)
        {
            gridShown = false;
            visual.Hide();
        }
    }

    private void ApplyRotation()
    {
        TrapFootprint footprint = currentDefinition.Footprint;
        currentSize = RotateSize(footprint.Size, currentRotation);
        currentAnchor = RotateCell(footprint.Anchor, footprint.Size, currentRotation);
        ghostTransform.rotation = Quaternion.Euler(0f, 0f, currentRotation * 90f);
    }

    private static Vector2Int RotateSize(Vector2Int size, int rotation)
    {
        return (rotation & 1) == 1 ? new Vector2Int(size.y, size.x) : size;
    }

    private static Vector2Int RotateCell(Vector2Int cell, Vector2Int size, int rotation)
    {
        for (int i = 0; i < rotation; i++)
        {
            cell = new Vector2Int(size.y - 1 - cell.y, cell.x);
            size = new Vector2Int(size.y, size.x);
        }
        return cell;
    }

    private void OnPoint(InputAction.CallbackContext context)
    {
        if (isPlacing && dragging)
        {
            UpdatePointer(context.ReadValue<Vector2>());
        }
    }

    private void OnClick(InputAction.CallbackContext context)
    {
        if (context.ReadValueAsButton())
        {
            if (!isPlacing)
            {
                TryPickUp();
            }
            else if (pending && !dragging)
            {
                TryResumeDrag();
            }
            return;
        }

        if (isPlacing && dragging)
        {
            Drop();
        }
    }

    private void OnCancel(InputAction.CallbackContext context)
    {
        if (context.ReadValueAsButton())
        {
            CancelPlacement();
        }
    }

    private void TryPickUp()
    {
        if (!interactable)
        {
            return;
        }

        Vector2 screen = pointAction.ReadValue<Vector2>();
        if (IsPointerOverUI(screen))
        {
            return;
        }

        GridPlaceable placeable = grid.GetOccupant(grid.WorldToCell(ScreenToWorld(screen))) as GridPlaceable;
        if (placeable == null || placeable.Definition == null)
        {
            return;
        }

        movingPlaceable = placeable;
        currentDefinition = placeable.Definition;
        currentRotation = placeable.Rotation;
        grid.Release(placeable.OriginCell, placeable.Size);
        StartDrag(placeable.gameObject);
        placeable.gameObject.SetActive(false);
    }

    private void TryResumeDrag()
    {
        Vector2 screen = pointAction.ReadValue<Vector2>();
        if (IsPointerOverUI(screen))
        {
            return;
        }
        ShowGrid();
        StartDragging(screen);
        NotifyStateChanged();
    }

    private void Drop()
    {
        Vector2 screen = pointAction.ReadValue<Vector2>();

        if (movingPlaceable != null)
        {
            if (IsPointerOverSellZone(screen))
            {
                Sell();
                return;
            }

            if (!hasOrigin || IsPointerOverUI(screen) || !IsValid(currentDefinition, currentOrigin, currentSize))
            {
                CancelPlacement();
                return;
            }

            Vector2Int origin = currentOrigin;
            GridPlaceable placeable = movingPlaceable;
            movingPlaceable = null;
            grid.TryOccupy(origin, currentSize, placeable);
            placeable.SetOrigin(origin);
            placeable.transform.position = GetPlacementPosition(placeable, currentDefinition.Footprint.Size, origin, currentSize, currentRotation, placeable.transform.lossyScale);
            placeable.gameObject.SetActive(true);
            EndDrag();
            if (Moved != null)
            {
                Moved(placeable);
            }
            return;
        }

        bool valid = hasOrigin && !IsPointerOverUI(screen) && IsValid(currentDefinition, currentOrigin, currentSize);
        if (valid)
        {
            pendingOrigin = currentOrigin;
        }
        else if (pending)
        {
            RefreshGhost(pendingOrigin);
        }
        else
        {
            CancelPlacement();
            return;
        }

        pending = true;
        StopDragging();
        HideGrid();
        NotifyStateChanged();
    }

    private void Sell()
    {
        GridPlaceable placeable = movingPlaceable;
        movingPlaceable = null;
        EndDrag();
        if (Sold != null)
        {
            Sold(placeable);
        }
        Destroy(placeable.gameObject);
    }

    private void UpdatePointer(Vector2 screen)
    {
        Vector2Int origin = grid.WorldToCell(ScreenToWorld(screen)) - currentAnchor;
        if (hasOrigin && origin == currentOrigin)
        {
            return;
        }
        RefreshGhost(origin);
    }

    private void RefreshGhost(Vector2Int origin)
    {
        hasOrigin = true;
        currentOrigin = origin;

        bool valid = IsValid(currentDefinition, origin, currentSize);
        ghostTransform.position = GetPlacementPosition(ghostSource, currentDefinition.Footprint.Size, origin, currentSize, currentRotation, ghostScale);
        Color color = valid ? ghostValidColor : ghostInvalidColor;
        for (int i = 0; i < ghostPartCount; i++)
        {
            ghostParts[i].color = color;
        }
        if (gridShown)
        {
            visual.ShowFootprint(origin, currentSize, valid);
        }
    }

    private Vector2 GetPlacementPosition(GridPlaceable source, Vector2Int footprintSize, Vector2Int origin, Vector2Int size, int rotation, Vector2 scale)
    {
        Vector2 center = grid.FootprintCenter(origin, size);
        if (source == null)
        {
            return center;
        }
        return center + source.GetPlacementOffset(footprintSize, grid.CellSize, rotation, scale);
    }

    private void BuildGhost(Transform source)
    {
        Vector3 rootScale = source.lossyScale;
        Quaternion inverseRotation = Quaternion.Inverse(source.rotation);
        ghostScale = rootScale;
        ghostTransform.localScale = rootScale;
        source.GetComponentsInChildren(true, sourceRenderers);
        int count = 0;
        for (int i = 0; i < sourceRenderers.Count; i++)
        {
            SpriteRenderer sourceRenderer = sourceRenderers[i];
            Transform sourceTransform = sourceRenderer.transform;
            if (sourceRenderer.sprite == null || !sourceRenderer.enabled || !IsActiveUnder(sourceTransform, source))
            {
                continue;
            }
            SpriteRenderer part = GetGhostPart(count);
            count++;
            Transform partTransform = part.transform;
            Vector3 partScale = sourceTransform.lossyScale;
            partTransform.localPosition = source.InverseTransformPoint(sourceTransform.position);
            partTransform.localRotation = inverseRotation * sourceTransform.rotation;
            partTransform.localScale = new Vector3(SafeDivide(partScale.x, rootScale.x), SafeDivide(partScale.y, rootScale.y), 1f);
            part.sprite = sourceRenderer.sprite;
            part.drawMode = sourceRenderer.drawMode;
            part.size = sourceRenderer.size;
            part.flipX = sourceRenderer.flipX;
            part.flipY = sourceRenderer.flipY;
            part.sortingLayerID = ghostRenderer.sortingLayerID;
            part.sortingOrder = ghostRenderer.sortingOrder + sourceRenderer.sortingOrder;
            part.gameObject.SetActive(true);
        }
        sourceRenderers.Clear();
        for (int i = count; i < ghostParts.Count; i++)
        {
            ghostParts[i].gameObject.SetActive(false);
        }
        ghostPartCount = count;
    }

    private SpriteRenderer GetGhostPart(int index)
    {
        if (index < ghostParts.Count)
        {
            return ghostParts[index];
        }
        GameObject partObject = new GameObject("GhostPart");
        partObject.layer = ghostRenderer.gameObject.layer;
        partObject.transform.SetParent(ghostTransform, false);
        SpriteRenderer part = partObject.AddComponent<SpriteRenderer>();
        part.sharedMaterial = ghostRenderer.sharedMaterial;
        ghostParts.Add(part);
        return part;
    }

    private void HideGhost()
    {
        for (int i = 0; i < ghostPartCount; i++)
        {
            ghostParts[i].gameObject.SetActive(false);
        }
        ghostPartCount = 0;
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

    private static float SafeDivide(float value, float divisor)
    {
        return Mathf.Approximately(divisor, 0f) ? value : value / divisor;
    }

    private Vector2 ScreenToWorld(Vector2 screen)
    {
        return worldCamera.ScreenToWorldPoint(new Vector3(screen.x, screen.y, -cameraTransform.position.z));
    }

    private bool IsPointerOverUI(Vector2 screen)
    {
        EventSystem eventSystem = EventSystem.current;
        if (eventSystem == null)
        {
            return false;
        }
        if (pointerData == null)
        {
            pointerData = new PointerEventData(eventSystem);
        }
        pointerData.position = screen;
        raycastResults.Clear();
        eventSystem.RaycastAll(pointerData, raycastResults);
        return raycastResults.Count > 0;
    }

    private bool IsPointerOverSellZone(Vector2 screen)
    {
        if (sellZones.Length == 0 || !IsPointerOverUI(screen))
        {
            return false;
        }
        for (int i = 0; i < raycastResults.Count; i++)
        {
            Transform hit = raycastResults[i].gameObject.transform;
            for (int j = 0; j < sellZones.Length; j++)
            {
                if (sellZones[j] != null && hit.IsChildOf(sellZones[j]))
                {
                    return true;
                }
            }
        }
        return false;
    }

    private void NotifyStateChanged()
    {
        if (StateChanged != null)
        {
            StateChanged();
        }
    }
}
