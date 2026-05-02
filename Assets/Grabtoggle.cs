using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;

/// <summary>
/// Trigger (index finger) on left controller toggles grab/release.
/// Also supports G key as fallback for testing without VR.
/// </summary>
public class GrabToggle : MonoBehaviour
{
    [Header("VR Input")]
    [Tooltip("Assign XRI Left Interaction/Activate from XRI Default Input Actions")]
    public InputActionReference triggerAction;

    [Header("Keyboard Fallback")]
    public Key fallbackKey = Key.G;

    [Header("Animation Speed")]
    [Range(0.01f, 1f)] public float closeSpeed = 0.05f;
    [Range(0.01f, 1f)] public float openSpeed  = 0.08f;

    HandSimulator _hand;
    GrabDetector  _grab;
    bool          _grabbing      = false;
    bool          _triggerWasDown = false;   // for toggle detection on analog trigger

    void Awake()
    {
        _hand = GetComponent<HandSimulator>();
        _grab = GetComponent<GrabDetector>();

        if (_hand == null) Debug.LogError("[GrabToggle] HandSimulator missing.");
        if (_grab == null) Debug.LogError("[GrabToggle] GrabDetector missing.");
    }

    void OnEnable()
    {
        triggerAction?.action.Enable();
    }

    void OnDisable()
    {
        triggerAction?.action.Disable();
    }

    void Update()
    {
        bool triggered = false;

        // ── VR Trigger ────────────────────────────────────────────────────
        if (triggerAction != null)
        {
            // Read trigger value (0=released, 1=fully pressed)
            float triggerValue = triggerAction.action.ReadValue<float>();
            bool  triggerDown  = triggerValue > 0.7f;   // threshold for "pressed"

            // Toggle on press (rising edge only)
            if (triggerDown && !_triggerWasDown)
                triggered = true;

            _triggerWasDown = triggerDown;
        }

        // ── Keyboard fallback ─────────────────────────────────────────────
        if (Keyboard.current != null && Keyboard.current[fallbackKey].wasPressedThisFrame)
            triggered = true;

        // ── Toggle grab ───────────────────────────────────────────────────
        if (triggered)
        {
            if (!_grabbing) StartGrab();
            else            StartRelease();
        }

        // While holding — continuously read grip pose so slider changes apply live
        if (_grabbing && _grab.HeldObject != null)
        {
            float[] curls = _grab.HeldObject.gripPose.GetCurls();
            for (int i = 0; i < 5; i++)
                _hand.fingerTargets[i] = curls[i];
        }
    }

    void StartGrab()
    {
        _grabbing         = true;
        _hand.smoothSpeed = closeSpeed;

        for (int i = 0; i < 5; i++)
            _hand.fingerTargets[i] = 1f;

        _grab.StartWatching(OnFirstContact);
        Debug.Log("[GrabToggle] Grabbing");
    }

    void OnFirstContact(GripPose pose)
    {
        if (!_grabbing) return;

        float[] curls  = pose.GetCurls();
        int[]   servos = pose.GetServos();

        for (int i = 0; i < 5; i++)
            _hand.fingerTargets[i] = curls[i];

        _hand.SendServoLockDeg(servos);
        Debug.Log("[GrabToggle] Contact — grip pose applied");
    }

    void StartRelease()
    {
        _grabbing         = false;
        _hand.smoothSpeed = openSpeed;

        _hand.SendServoRelease();
        _grab.Release();

        for (int i = 0; i < 5; i++)
            _hand.fingerTargets[i] = 0f;

        Debug.Log("[GrabToggle] Released");
    }
}