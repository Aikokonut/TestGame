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

    public event Action<GridPlaceable> Placed;
    public event Action<GridPlaceable> Moved;
    public event Action Cancelled;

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
    private TrapDefinition currentDefinition;
    private GridPlaceable movingPlaceable;
    private Vector2Int currentSize;
    private Vector2Int currentAnchor;
    private Vector2Int currentOrigin;
    private bool hasOrigin;
    private bool isPlacing;
    private bool interactable = true;

    public bool IsPlacing
    {
        get { return isPlacing; }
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
        StartDrag(definition.Prefab);
        return true;
    }

    public GridPlaceable PlaceImmediate(TrapDefinition definition, Vector2Int origin)
    {
        if (definition == null || definition.Prefab == null || !IsValid(definition, origin))
        {
            return null;
        }
        return Spawn(definition, origin);
    }

    public bool IsValid(TrapDefinition definition, Vector2Int origin)
    {
        Vector2Int size = definition.Footprint.Size;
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

    private GridPlaceable Spawn(TrapDefinition definition, Vector2Int origin)
    {
        Vector2Int size = definition.Footprint.Size;
        GameObject instance = Instantiate(definition.Prefab, grid.FootprintCenter(origin, size), Quaternion.identity, placedRoot);
        GridPlaceable placeable;
        if (!instance.TryGetComponent(out placeable))
        {
            placeable = instance.AddComponent<GridPlaceable>();
        }
        placeable.Initialize(definition, origin);
        grid.TryOccupy(origin, size, placeable);
        return placeable;
    }

    private void StartDrag(GameObject visualSource)
    {
        TrapFootprint footprint = currentDefinition.Footprint;
        currentSize = footprint.Size;
        currentAnchor = footprint.Anchor;
        hasOrigin = false;
        isPlacing = true;

        SpriteRenderer sourceRenderer = visualSource.GetComponentInChildren<SpriteRenderer>();
        ghostRenderer.sprite = sourceRenderer != null ? sourceRenderer.sprite : null;
        ghostTransform.localScale = sourceRenderer != null ? sourceRenderer.transform.lossyScale : Vector3.one;
        ghostRenderer.enabled = true;

        visual.Show();
        if (cameraDrag != null)
        {
            cameraDrag.enabled = false;
        }
        pointAction.performed += onPoint;
        UpdatePointer(pointAction.ReadValue<Vector2>());
    }

    private void EndDrag()
    {
        isPlacing = false;
        currentDefinition = null;
        pointAction.performed -= onPoint;
        ghostRenderer.enabled = false;
        visual.Hide();
        if (cameraDrag != null)
        {
            cameraDrag.enabled = true;
        }
    }

    private void OnPoint(InputAction.CallbackContext context)
    {
        if (isPlacing)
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
            return;
        }

        if (isPlacing)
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
        grid.Release(placeable.OriginCell, placeable.Size);
        StartDrag(placeable.gameObject);
        placeable.gameObject.SetActive(false);
    }

    private void Drop()
    {
        bool valid = hasOrigin && !IsPointerOverUI(pointAction.ReadValue<Vector2>()) && IsValid(currentDefinition, currentOrigin);
        if (!valid)
        {
            CancelPlacement();
            return;
        }

        Vector2Int origin = currentOrigin;

        if (movingPlaceable != null)
        {
            GridPlaceable placeable = movingPlaceable;
            movingPlaceable = null;
            grid.TryOccupy(origin, currentSize, placeable);
            placeable.SetOrigin(origin);
            placeable.transform.position = grid.FootprintCenter(origin, currentSize);
            placeable.gameObject.SetActive(true);
            EndDrag();
            if (Moved != null)
            {
                Moved(placeable);
            }
            return;
        }

        GridPlaceable placed = Spawn(currentDefinition, origin);
        EndDrag();
        if (Placed != null)
        {
            Placed(placed);
        }
    }

    private void UpdatePointer(Vector2 screen)
    {
        Vector2Int origin = grid.WorldToCell(ScreenToWorld(screen)) - currentAnchor;
        if (hasOrigin && origin == currentOrigin)
        {
            return;
        }
        hasOrigin = true;
        currentOrigin = origin;

        bool valid = IsValid(currentDefinition, origin);
        ghostTransform.position = grid.FootprintCenter(origin, currentSize);
        ghostRenderer.color = valid ? ghostValidColor : ghostInvalidColor;
        visual.ShowFootprint(origin, currentSize, valid);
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
}
