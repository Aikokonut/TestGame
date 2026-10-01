using UnityEngine;

[CreateAssetMenu(menuName = "Traps/Trap Feature", fileName = "TrapFeature")]
public class TrapFeature : ScriptableObject
{
    [SerializeField] private string displayName;
    [SerializeField, TextArea] private string description;
    [SerializeField] private Sprite icon;

    public string DisplayName
    {
        get { return displayName; }
    }

    public string Description
    {
        get { return description; }
    }

    public Sprite Icon
    {
        get { return icon; }
    }
}
