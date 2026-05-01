using UnityEngine;
using System.IO.Ports;

[System.Serializable]
public class FingerAngles
{
    public float baseMax = 90f;
    public float midMax  = 110f;
    public float tipMax  = 130f;
}

[System.Serializable]
public class Finger
{
    public string name;
    public Transform baseJoint;
    public Transform midJoint;
    public Transform tipJoint;
    public FingerAngles angles;

    [HideInInspector] public float curl; // 0 = open, 1 = fully closed
}

public class HandSimulator : MonoBehaviour
{
    [Header("Serial (Servo Output Only)")]
    public string portName = "COM4";
    public int    baudRate = 115200;

    [Header("Hand Side")]
    [Tooltip("Check ON for right hand (mirrored).")]
    public bool isRightHand = false;

    [Header("Smoothing")]
    [Range(0.01f, 1f)]
    public float smoothSpeed = 0.25f;

    [Header("Fingers (0=Thumb 1=Index 2=Middle 3=Ring 4=Pinky)")]
    public Finger[] fingers = new Finger[5];

    // ── Shared state written by GrabToggle ────────────────────────────────
    // Target curl per finger (0=open, 1=closed). GrabToggle writes here.
    [HideInInspector] public float[] fingerTargets = new float[5];

    // When true, fingerTargets are frozen at the collision angle (servo locked)
    [HideInInspector] public bool locked = false;

    // ── Internal ──────────────────────────────────────────────────────────
    float[]    smoothValues = new float[5];
    SerialPort sp;

    public float GetCurl(int i) =>
        (i >= 0 && i < fingers.Length) ? fingers[i].curl : 0f;

    void Start()
    {
        // Ensure angle objects exist
        for (int i = 0; i < fingers.Length; i++)
            if (fingers[i].angles == null)
                fingers[i].angles = new FingerAngles();

        // Open serial for servo OUTPUT only (no reading)
        sp = new SerialPort(portName, baudRate);
        try
        {
            sp.Open();
            Debug.Log($"[HandSimulator] Serial open on {portName} (servo output)");
        }
        catch (System.Exception e)
        {
            Debug.LogWarning($"[HandSimulator] Serial not connected: {e.Message}");
        }
    }

    void Update()
    {
        // When locked (grab contact happened), freeze the hand pose completely
        if (locked) return;

        SmoothAndAnimate();
    }

    void SmoothAndAnimate()
    {
        for (int i = 0; i < 5; i++)
        {
            smoothValues[i]  = Mathf.Lerp(smoothValues[i], fingerTargets[i], smoothSpeed);
            fingers[i].curl  = smoothValues[i];

            Finger f = fingers[i];
            if (f == null) continue;

            FingerAngles a = f.angles;
            float v = smoothValues[i];

            SetJoint(f.baseJoint, Mathf.Lerp(0, a.baseMax, v));
            SetJoint(f.midJoint,  Mathf.Lerp(0, a.midMax,  v));
            SetJoint(f.tipJoint,  Mathf.Lerp(0, a.tipMax,  v));
        }
    }

    void SetJoint(Transform joint, float angle)
    {
        if (joint == null) return;
        float dir = isRightHand ? -1f : 1f;
        joint.localRotation = Quaternion.Euler(angle * dir, 0, 0);
    }

    /// <summary>
    /// Send servo lock command with the curl angle at first contact.
    /// Format: "S:angle0,angle1,angle2,angle3,angle4\n"
    /// </summary>
    public void SendServoLock(float[] curlAngles)
    {
        if (sp == null || !sp.IsOpen) return;

        // Convert curl (0-1) to actual degrees using each finger's baseMax
        string cmd = "S:";
        for (int i = 0; i < 5; i++)
        {
            float deg = curlAngles[i] * fingers[i].angles.baseMax;
            cmd += Mathf.RoundToInt(deg).ToString();
            if (i < 4) cmd += ",";
        }
        cmd += "\n";

        try
        {
            sp.Write(cmd);
            Debug.Log($"[HandSimulator] Servo lock sent: {cmd.Trim()}");
        }
        catch (System.Exception e)
        {
            Debug.LogWarning($"[HandSimulator] Serial write error: {e.Message}");
        }
    }

    /// <summary>Release all servos back to 0.</summary>
    public void SendServoRelease()
    {
        if (sp == null || !sp.IsOpen) return;
        try
        {
            sp.Write("R\n");
            Debug.Log("[HandSimulator] Servo release sent");
        }
        catch (System.Exception e)
        {
            Debug.LogWarning($"[HandSimulator] Serial write error: {e.Message}");
        }
    }

    void OnDestroy()
    {
        if (sp != null && sp.IsOpen) sp.Close();
    }
}