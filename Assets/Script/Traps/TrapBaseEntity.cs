using System;
using System.Collections.Generic;
using UnityEngine;

public abstract class TrapBaseEntity : MonoBehaviour
{
    [SerializeField] private TrapDefinition definition;

    private readonly List<TrapFeature> activeFeatures = new List<TrapFeature>(4);
    private TrapUpgradeSystem upgrades;
    private GameObject[] attachments;

    public event Action<TrapBaseEntity> Refreshed;

    public TrapDefinition Definition
    {
        get { return definition; }
    }

    public void Refresh(TrapDefinition trapDefinition, TrapUpgradeSystem upgradeSystem)
    {
        if (trapDefinition != null)
        {
            definition = trapDefinition;
        }
        upgrades = upgradeSystem;
        RefreshFeatures();
        OnRefresh();
        if (Refreshed != null)
        {
            Refreshed(this);
        }
    }

    public float GetStat(TrapStat stat, float fallback)
    {
        float baseValue;
        if (definition == null || !definition.TryGetBaseStat(stat, out baseValue))
        {
            baseValue = fallback;
        }
        float value = upgrades != null ? upgrades.GetStat(definition, null, stat, baseValue) : baseValue;
        if (activeFeatures.Count == 0)
        {
            return value;
        }
        float flat = 0f;
        float percent = 0f;
        for (int i = 0; i < activeFeatures.Count; i++)
        {
            activeFeatures[i].ModifyStat(stat, ref flat, ref percent);
        }
        return (value + flat) * (1f + percent * 0.01f);
    }

    public int GetCount(TrapStat stat, int fallback, int min, int max)
    {
        return Mathf.Clamp(Mathf.RoundToInt(GetStat(stat, fallback)), min, Mathf.Max(min, max));
    }

    public float GetFeatureStat(TrapFeature feature, TrapStat stat)
    {
        float baseValue = 0f;
        if (feature != null && (definition == null || !definition.TryGetFeatureStat(feature, stat, out baseValue)))
        {
            baseValue = feature.GetBaseStat(stat);
        }
        return upgrades != null ? upgrades.GetStat(definition, feature, stat, baseValue) : baseValue;
    }

    public void Hit(Bot target, Vector2 point)
    {
        target.TakeDamage(GetStat(TrapStat.Damage, 0f));
        ReportHit(target, point);
    }

    public void ReportHit(Bot target, Vector2 point)
    {
        for (int i = 0; i < activeFeatures.Count; i++)
        {
            activeFeatures[i].OnHit(this, target, point);
        }
    }

    public void ReportImpact(Vector2 point)
    {
        for (int i = 0; i < activeFeatures.Count; i++)
        {
            activeFeatures[i].OnImpact(this, point);
        }
    }

    public void ReportBreak(Vector2 point)
    {
        for (int i = 0; i < activeFeatures.Count; i++)
        {
            activeFeatures[i].OnBreak(this, point);
        }
    }

    public void ReportExpire(Vector2 point)
    {
        for (int i = 0; i < activeFeatures.Count; i++)
        {
            activeFeatures[i].OnExpire(this, point);
        }
    }

    public void ModifyShot(ref ShotPattern shot)
    {
        for (int i = 0; i < activeFeatures.Count; i++)
        {
            activeFeatures[i].ModifyShot(this, ref shot);
        }
    }

    public T FindActiveFeature<T>() where T : TrapFeature
    {
        for (int i = 0; i < activeFeatures.Count; i++)
        {
            T match = activeFeatures[i] as T;
            if (match != null)
            {
                return match;
            }
        }
        return null;
    }

    public GameObject GetAttachment(TrapFeature feature)
    {
        if (attachments == null || definition == null)
        {
            return null;
        }
        for (int i = 0; i < attachments.Length && i < definition.FeatureCount; i++)
        {
            if (definition.GetFeature(i) == feature)
            {
                return attachments[i];
            }
        }
        return null;
    }

    protected abstract void OnRefresh();

    public virtual void ResetForWave()
    {
    }

    private void RefreshFeatures()
    {
        activeFeatures.Clear();
        int count = definition != null ? definition.FeatureCount : 0;
        if (attachments == null)
        {
            attachments = new GameObject[count];
        }
        for (int i = 0; i < count && i < attachments.Length; i++)
        {
            TrapFeature feature = definition.GetFeature(i);
            bool unlocked = feature != null && upgrades != null && upgrades.HasFeature(definition, feature);
            if (unlocked)
            {
                activeFeatures.Add(feature);
            }
            SetAttachment(i, feature, unlocked);
        }
    }

    private void SetAttachment(int index, TrapFeature feature, bool unlocked)
    {
        GameObject instance = attachments[index];
        if (instance == null)
        {
            if (!unlocked || feature.Attachment == null)
            {
                return;
            }
            instance = Instantiate(feature.Attachment, transform);
            attachments[index] = instance;
        }
        if (instance.activeSelf != unlocked)
        {
            instance.SetActive(unlocked);
        }
    }
}
