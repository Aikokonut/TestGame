using UnityEngine;

[CreateAssetMenu(menuName = "Traps/Upgrade Branch", fileName = "Branch")]
public class UpgradeBranch : ScriptableObject
{
    [SerializeField] private string displayName;
    [SerializeField, TextArea] private string description;
    [SerializeField] private Sprite icon;
    [SerializeField] private Color color = new Color(0.9f, 0.45f, 0.2f);

    public string DisplayName
    {
        get { return string.IsNullOrEmpty(displayName) ? name : displayName; }
    }

    public string Description
    {
        get { return description; }
    }

    public Sprite Icon
    {
        get { return icon; }
    }

    public Color Color
    {
        get { return color; }
    }
}
