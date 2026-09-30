using System;
using System.Collections.Generic;
using UnityEngine;

public class TrapBoard : MonoBehaviour
{
    [SerializeField] private GridSystem grid;
    [SerializeField] private GridPlacementController placement;
    [SerializeField] private TrapDatabase database;
    [SerializeField] private List<PlacedTrapData> savedLayout = new List<PlacedTrapData>();

    private readonly List<GridPlaceable> placed = new List<GridPlaceable>(64);
    private Action<GridPlaceable> onPlaced;

    public int Count
    {
        get { return placed.Count; }
    }

    private void Awake()
    {
        onPlaced = Register;
    }

    private void OnEnable()
    {
        placement.Placed += onPlaced;
    }

    private void OnDisable()
    {
        placement.Placed -= onPlaced;
    }

    public void CollectData(List<PlacedTrapData> results)
    {
        results.Clear();
        for (int i = 0; i < placed.Count; i++)
        {
            if (placed[i] != null)
            {
                results.Add(placed[i].ToData());
            }
        }
    }

    public int Restore(List<PlacedTrapData> layout)
    {
        int restored = 0;
        for (int i = 0; i < layout.Count; i++)
        {
            PlacedTrapData data = layout[i];
            GridPlaceable placeable = placement.PlaceImmediate(database.Find(data.TrapId), data.OriginCell);
            if (placeable != null)
            {
                Register(placeable);
                restored++;
            }
        }
        return restored;
    }

    public void ClearAll()
    {
        placement.CancelPlacement();
        for (int i = 0; i < placed.Count; i++)
        {
            if (placed[i] != null)
            {
                Destroy(placed[i].gameObject);
            }
        }
        placed.Clear();
        grid.ClearAll();
    }

    private void Register(GridPlaceable placeable)
    {
        placed.Add(placeable);
    }

    [ContextMenu("Debug/Save Layout")]
    private void DebugSaveLayout()
    {
        CollectData(savedLayout);
    }

    [ContextMenu("Debug/Load Layout")]
    private void DebugLoadLayout()
    {
        ClearAll();
        Restore(savedLayout);
    }
}
