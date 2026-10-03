using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class CameraDrag : MonoBehaviour
{
    private const float SettleDistance = 0.001f;

    [SerializeField] private Camera worldCamera;
    [SerializeField] private float leftBound = -20f;
    [SerializeField] private float rightBound = 20f;
    [SerializeField] private float dragThreshold = 10f;
    [SerializeField] private float damping = 0.15f;
    [SerializeField] private float velocitySmoothing = 0.35f;
    [SerializeField] private float maxSpeed = 40f;
    [SerializeField] private float inertiaDuration = 0.6f;
    [SerializeField] private AnimationCurve inertiaCurve = AnimationCurve.EaseInOut(0f, 1f, 1f, 0f);

    private Transform cameraTransform;
    private InputAction pointAction;
    private InputAction pressAction;
    private Action<InputAction.CallbackContext> onPoint;
    private Action<InputAction.CallbackContext> onPress;
    private Action onTick;
    private float pressX;
    private float lastX;
    private float targetX;
    private float lastTargetX;
    private float velocity;
    private float followVelocity;
    private float inertiaTime;
    private float unitsPerPixel;
    private float minX;
    private float maxX;
    private int lastTickFrame;
    private bool pressed;
    private bool dragging;
    private bool ticking;

    private void Awake()
    {
        cameraTransform = worldCamera.transform;
        pointAction = new InputAction("Point", InputActionType.PassThrough, "<Pointer>/position");
        pressAction = new InputAction("Press", InputActionType.Button, "<Pointer>/press");
        onPoint = OnPoint;
        onPress = OnPress;
        onTick = Tick;
        inertiaTime = inertiaDuration;
    }

    private void OnEnable()
    {
        pressAction.performed += onPress;
        pressAction.canceled += onPress;
        pressAction.Enable();
        pointAction.Enable();
    }

    private void OnDisable()
    {
        pressAction.performed -= onPress;
        pressAction.canceled -= onPress;
        pressAction.Disable();
        pointAction.Disable();
        EndPress(false);
        StopTick();
    }

    private void OnDestroy()
    {
        pressAction.Dispose();
        pointAction.Dispose();
    }

    private void OnPress(InputAction.CallbackContext context)
    {
        if (!context.ReadValueAsButton())
        {
            EndPress(true);
            return;
        }

        pressed = true;
        dragging = false;
        pressX = pointAction.ReadValue<Vector2>().x;
        velocity = 0f;
        inertiaTime = inertiaDuration;
        targetX = cameraTransform.position.x;
        pointAction.performed += onPoint;
    }

    private void OnPoint(InputAction.CallbackContext context)
    {
        float x = context.ReadValue<Vector2>().x;
        if (!dragging)
        {
            if (Mathf.Abs(x - pressX) < dragThreshold)
            {
                return;
            }
            dragging = true;
            lastX = x;
            RefreshBounds();
            lastTargetX = targetX;
            StartTick();
            return;
        }

        targetX = Mathf.Clamp(targetX + (lastX - x) * unitsPerPixel, minX, maxX);
        lastX = x;
    }

    private void EndPress(bool withInertia)
    {
        if (!pressed)
        {
            return;
        }
        pointAction.performed -= onPoint;
        pressed = false;
        if (dragging)
        {
            dragging = false;
            inertiaTime = withInertia ? 0f : inertiaDuration;
        }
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

        if (dragging)
        {
            velocity = Mathf.Lerp(velocity, Mathf.Clamp((targetX - lastTargetX) / dt, -maxSpeed, maxSpeed), velocitySmoothing);
            lastTargetX = targetX;
        }
        else if (inertiaTime < inertiaDuration)
        {
            inertiaTime += dt;
            targetX = Mathf.Clamp(targetX + velocity * inertiaCurve.Evaluate(inertiaTime / inertiaDuration) * dt, minX, maxX);
        }

        Vector3 position = cameraTransform.position;
        position.x = Mathf.SmoothDamp(position.x, targetX, ref followVelocity, damping, Mathf.Infinity, dt);

        if (!dragging && inertiaTime >= inertiaDuration && Mathf.Abs(targetX - position.x) < SettleDistance)
        {
            position.x = targetX;
            followVelocity = 0f;
            StopTick();
        }
        cameraTransform.position = position;
    }

    private void RefreshBounds()
    {
        unitsPerPixel = worldCamera.orthographicSize * 2f / worldCamera.pixelHeight;
        float halfWidth = worldCamera.orthographicSize * worldCamera.aspect;
        minX = leftBound + halfWidth;
        maxX = rightBound - halfWidth;
        if (minX > maxX)
        {
            minX = maxX = (leftBound + rightBound) * 0.5f;
        }
    }
}
