using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class UISlidePanel : MonoBehaviour
{
    [SerializeField] private RectTransform target;
    [SerializeField] private Vector2 hiddenOffset = new Vector2(0f, -300f);
    [SerializeField] private float duration = 0.2f;
    [SerializeField] private bool shown = true;

    private Action onTick;
    private Vector2 shownPosition;
    private float progress;
    private int lastTickFrame;
    private bool ticking;
    private bool initialized;

    private void Awake()
    {
        Initialize();
    }

    private void OnDisable()
    {
        StopTick();
        Snap();
    }

    public void SetShown(bool value)
    {
        Initialize();
        if (shown == value)
        {
            return;
        }
        shown = value;
        if (!isActiveAndEnabled || duration <= 0f)
        {
            Snap();
            return;
        }
        StartTick();
    }

    private void Initialize()
    {
        if (initialized)
        {
            return;
        }
        initialized = true;
        if (target == null)
        {
            target = (RectTransform)transform;
        }
        onTick = Tick;
        shownPosition = target.anchoredPosition;
        Snap();
    }

    private void Snap()
    {
        progress = shown ? 1f : 0f;
        Apply();
    }

    private void StartTick()
    {
        lastTickFrame = Time.frameCount;
        if (!ticking)
        {
            InputSystem.onAfterUpdate += onTick;
            ticking = true;
        }
    }

    private void StopTick()
    {
        if (ticking)
        {
            InputSystem.onAfterUpdate -= onTick;
            ticking = false;
        }
    }

    private void Tick()
    {
        int frame = Time.frameCount;
        float dt = Time.unscaledDeltaTime;
        if (frame == lastTickFrame || dt <= 0f)
        {
            return;
        }
        lastTickFrame = frame;

        float goal = shown ? 1f : 0f;
        progress = Mathf.MoveTowards(progress, goal, dt / duration);
        Apply();
        if (progress == goal)
        {
            StopTick();
        }
    }

    private void Apply()
    {
        target.anchoredPosition = shownPosition + hiddenOffset * (1f - Mathf.SmoothStep(0f, 1f, progress));
    }
}
