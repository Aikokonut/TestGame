using UnityEngine;

[CreateAssetMenu(menuName = "Traps/Features/Path Variant", fileName = "PathFeature")]
public class PathFeature : TrapFeature
{
    [SerializeField] private Vector2[] points = { new Vector2(-1f, 0f), new Vector2(1f, 0f) };
    [SerializeField] private bool loop;

    public override string Behaviour
    {
        get { return "While unlocked: the trap's Path Motion follows these Points (relative to the trap) instead of its default path. Loop = go around, otherwise go back and forth."; }
    }

    public int PointCount
    {
        get { return points.Length; }
    }

    public Vector2 GetPoint(int index)
    {
        return points[index];
    }

    public bool Loop
    {
        get { return loop; }
    }
}
