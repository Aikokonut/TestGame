using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class CastleHealthUI : MonoBehaviour
{
    [SerializeField] private Castle castle;
    [SerializeField] private TextMeshProUGUI healthText;
    [SerializeField, Tooltip("Image Type must be Filled.")] private Image healthFill;

    private Action<float, float> onHealthChanged;
    private string[] healthLabels;
    private int labelMax = -1;

    private void Awake()
    {
        onHealthChanged = OnHealthChanged;
    }

    private void OnEnable()
    {
        castle.HealthChanged += onHealthChanged;
    }

    private void OnDisable()
    {
        castle.HealthChanged -= onHealthChanged;
    }

    private void Start()
    {
        OnHealthChanged(castle.Health, castle.MaxHealth);
    }

    private void OnHealthChanged(float health, float maxHealth)
    {
        if (healthFill != null)
        {
            healthFill.fillAmount = maxHealth > 0f ? Mathf.Clamp01(health / maxHealth) : 0f;
        }
        if (healthText != null)
        {
            int max = Mathf.Max(0, Mathf.CeilToInt(maxHealth));
            EnsureLabels(max);
            healthText.text = healthLabels[Mathf.Clamp(Mathf.CeilToInt(health), 0, max)];
        }
    }

    private void EnsureLabels(int max)
    {
        if (labelMax == max)
        {
            return;
        }
        labelMax = max;
        healthLabels = new string[max + 1];
        string suffix = "/" + max;
        for (int i = 0; i <= max; i++)
        {
            healthLabels[i] = i + suffix;
        }
    }
}
