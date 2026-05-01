using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// G key — toggle grab/release.
///
/// Grab flow:
///   1. G pressed → fingers start closing (fingerTargets → 1)
///   2. GrabDetector detects 3+ fingertips near object → reports collision curl values
///   3. GrabToggle freezes fingerTargets at those values → sends servo lock command
///   4. Object attaches to hand
///
/// Release flow:
///   1. G pressed again → servo release sent → fingers open → object detaches
/// </summary>
public class GrabToggle : MonoBehaviour
{
    [Header("Input")]
    public Key toggleKey = Key.G;

    [Header("Animation")]
    [Tooltip("How fast fingers move toward target (higher = snappier)")]
    [Range(0.01f, 1f)]
    public float closeSpeed = 0.12f;

    [Range(0.01f, 1f)]
    public float openSpeed  = 0.2f;

    // ── Internal ──────────────────────────────────────────────────────────
    HandSimulator _hand;
    GrabDetector  _grab;

    bool _grabbing = false;

    void Awake()
    {
        _hand = GetComponent<HandSimulator>();
        _grab = GetComponent<GrabDetector>();

        if (_hand == null) Debug.LogError("[GrabToggle] HandSimulator missing.");
        if (_grab == null) Debug.LogError("[GrabToggle] GrabDetector missing.");
    }

    void Update()
    {
        if (Keyboard.current == null) return;

        if (Keyboard.current[toggleKey].wasPressedThisFrame)
        {
            if (!_grabbing)
                StartGrab();
            else
                StartRelease();
        }
    }

    void StartGrab()
    {
        _grabbing = true;
        _hand.locked = false;

        // Tell GrabDetector to start watching for contact
        _grab.StartWatching(OnFirstContact);

        // Start closing fingers — GrabDetector will freeze them at contact
        for (int i = 0; i < 5; i++)
            _hand.fingerTargets[i] = 1f;

        // Apply close speed to HandSimulator smoothing
        _hand.smoothSpeed = closeSpeed;

        Debug.Log("[GrabToggle] Grabbing — fingers closing");
    }

    /// <summary>Called by GrabDetector the moment 3+ fingertips touch an object.</summary>
    public void OnFirstContact(float[] curlAtContact)
    {
        if (!_grabbing || _hand.locked) return;

        // Freeze fingers exactly at contact angles
        for (int i = 0; i < 5; i++)
            _hand.fingerTargets[i] = curlAtContact[i];

        _hand.locked = true;

        // Send locked angles to servos
        _hand.SendServoLock(curlAtContact);

        Debug.Log("[GrabToggle] Contact! Fingers locked at collision angle.");
    }

    void StartRelease()
    {
        _grabbing    = false;
        _hand.locked = false;

        // Release servos
        _hand.SendServoRelease();

        // Tell GrabDetector to drop the object
        _grab.Release();

        // Open fingers
        for (int i = 0; i < 5; i++)
            _hand.fingerTargets[i] = 0f;

        _hand.smoothSpeed = openSpeed;

        Debug.Log("[GrabToggle] Released");
    }
}