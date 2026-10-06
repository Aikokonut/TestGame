using System;
using System.Collections.Generic;
using UnityEngine;

public class DamageSpawner : MonoBehaviour
{
    private const string StepMethod = "Step";
    private const int CachedNumberCount = 1000;
    private static readonly string[] Numbers = new string[CachedNumberCount];

    public TextMesh DamagePrefab;
    [SerializeField] private Vector3 offset = new Vector3(0f, 0.6f, 0f);
    [SerializeField] private float randomX = 0.25f;
    [SerializeField] private float riseSpeed = 1.5f;
    [SerializeField] private float lifetime = 0.6f;
    [SerializeField] private float stepInterval = 0.02f;
    [SerializeField] private int maxPopups = 64;

    private readonly List<TextMesh> popups = new List<TextMesh>(16);
    private readonly List<Transform> popupTransforms = new List<Transform>(16);
    private readonly List<float> spawnTimes = new List<float>(16);
    private Action<Vector2, float> onAnyDamaged;
    private Color baseColor = Color.white;
    private Transform cachedTransform;
    private int activeCount;
    private bool stepping;

    private void Awake()
    {
        cachedTransform = transform;
        onAnyDamaged = OnAnyDamaged;
        if (DamagePrefab != null)
        {
            baseColor = DamagePrefab.color;
            if (DamagePrefab.gameObject.scene.IsValid())
            {
                DamagePrefab.gameObject.SetActive(false);
            }
        }
    }

    private void OnEnable()
    {
        Bot.AnyDamaged += onAnyDamaged;
    }

    private void OnDisable()
    {
        Bot.AnyDamaged -= onAnyDamaged;
        CancelInvoke(StepMethod);
        stepping = false;
        for (int i = 0; i < popups.Count; i++)
        {
            if (popups[i] != null)
            {
                popups[i].gameObject.SetActive(false);
            }
        }
        activeCount = 0;
    }

    public void SpawnDamage(int damage)
    {
        Spawn(cachedTransform.position, damage);
    }

    public void SpawnDamage(Vector3 position, float damage)
    {
        Spawn(position + offset, Mathf.Max(1, Mathf.RoundToInt(damage)));
    }

    private void OnAnyDamaged(Vector2 position, float damage)
    {
        SpawnDamage(position, damage);
    }

    private void Spawn(Vector3 position, int damage)
    {
        if (DamagePrefab == null)
        {
            return;
        }
        int index = GetFreePopup();
        if (index < 0)
        {
            return;
        }
        TextMesh popup = popups[index];
        position.x += UnityEngine.Random.Range(-randomX, randomX);
        popupTransforms[index].position = position;
        popup.text = GetNumber(damage);
        popup.color = baseColor;
        popup.gameObject.SetActive(true);
        spawnTimes[index] = Time.time;
        activeCount++;
        if (!stepping)
        {
            stepping = true;
            InvokeRepeating(StepMethod, stepInterval, stepInterval);
        }
    }

    private int GetFreePopup()
    {
        for (int i = 0; i < popups.Count; i++)
        {
            if (!popups[i].gameObject.activeSelf)
            {
                return i;
            }
        }
        if (popups.Count >= maxPopups)
        {
            return -1;
        }
        TextMesh popup = Instantiate(DamagePrefab, cachedTransform);
        popup.gameObject.SetActive(false);
        popups.Add(popup);
        popupTransforms.Add(popup.transform);
        spawnTimes.Add(0f);
        return popups.Count - 1;
    }

    private void Step()
    {
        float time = Time.time;
        float rise = riseSpeed * stepInterval;
        for (int i = 0; i < popups.Count; i++)
        {
            TextMesh popup = popups[i];
            if (!popup.gameObject.activeSelf)
            {
                continue;
            }
            float age = time - spawnTimes[i];
            if (age >= lifetime)
            {
                popup.gameObject.SetActive(false);
                activeCount--;
                continue;
            }
            popupTransforms[i].position += new Vector3(0f, rise, 0f);
            Color color = baseColor;
            color.a = baseColor.a * (1f - age / lifetime);
            popup.color = color;
        }
        if (activeCount <= 0)
        {
            activeCount = 0;
            stepping = false;
            CancelInvoke(StepMethod);
        }
    }

    private static string GetNumber(int value)
    {
        if (value < 0 || value >= CachedNumberCount)
        {
            return value.ToString();
        }
        if (Numbers[value] == null)
        {
            Numbers[value] = value.ToString();
        }
        return Numbers[value];
    }
}
