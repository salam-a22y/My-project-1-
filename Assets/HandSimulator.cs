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

    [HideInInspector] public float curl;

    // Resting pose saved at Start() — animation adds on top of this
    [HideInInspector] public Quaternion baseRest;
    [HideInInspector] public Quaternion midRest;
    [HideInInspector] public Quaternion tipRest;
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

    [HideInInspector] public float[] fingerTargets = new float[5];
    [HideInInspector] public bool    locked         = false;

    float[]    smoothValues = new float[5];
    SerialPort sp;

    public float GetCurl(int i) =>
        (i >= 0 && i < fingers.Length) ? fingers[i].curl : 0f;

    void Start()
    {
        for (int i = 0; i < fingers.Length; i++)
        {
            if (fingers[i].angles == null)
                fingers[i].angles = new FingerAngles();

            // Save the resting pose set in the editor
            Finger f = fingers[i];
            if (f.baseJoint != null) f.baseRest = f.baseJoint.localRotation;
            if (f.midJoint  != null) f.midRest  = f.midJoint.localRotation;
            if (f.tipJoint  != null) f.tipRest  = f.tipJoint.localRotation;
        }

        sp = new SerialPort(portName, baudRate);
        try
        {
            sp.Open();
            Debug.Log($"[HandSimulator] Serial open on {portName}");
        }
        catch (System.Exception e)
        {
            Debug.LogWarning($"[HandSimulator] Serial not connected: {e.Message}");
        }
    }

    void Update()
    {
        // Always animate — locked just means targets are set by GripPose, not closing
        SmoothAndAnimate();
    }

    void SmoothAndAnimate()
    {
        for (int i = 0; i < 5; i++)
        {
            smoothValues[i] = Mathf.Lerp(smoothValues[i], fingerTargets[i], smoothSpeed);
            fingers[i].curl = smoothValues[i];

            Finger f = fingers[i];
            if (f == null) continue;

            FingerAngles a   = f.angles;
            float        v   = smoothValues[i];
            float        dir = isRightHand ? -1f : 1f;

            // Add curl rotation ON TOP of the resting pose
            if (f.baseJoint != null)
                f.baseJoint.localRotation = f.baseRest * Quaternion.Euler(Mathf.Lerp(0, a.baseMax, v) * dir, 0, 0);
            if (f.midJoint != null)
                f.midJoint.localRotation  = f.midRest  * Quaternion.Euler(Mathf.Lerp(0, a.midMax,  v) * dir, 0, 0);
            if (f.tipJoint != null)
                f.tipJoint.localRotation  = f.tipRest  * Quaternion.Euler(Mathf.Lerp(0, a.tipMax,  v) * dir, 0, 0);
        }
    }

    public void SendServoLock(float[] curlAngles)
    {
        if (sp == null || !sp.IsOpen) return;

        string cmd = "S:";
        for (int i = 0; i < 5; i++)
        {
            // Invert: 0deg = locked (wire tight), 180deg = free (wire slack)
            float deg         = curlAngles[i] * fingers[i].angles.baseMax;
            int   invertedDeg = 180 - Mathf.RoundToInt(deg);
            cmd += Mathf.Clamp(invertedDeg, 0, 180).ToString();
            if (i < 4) cmd += ",";
        }
        cmd += "\n";

        try   { sp.Write(cmd); Debug.Log($"[HandSimulator] Servo lock: {cmd.Trim()}"); }
        catch (System.Exception e) { Debug.LogWarning($"[HandSimulator] Write error: {e.Message}"); }
    }

    // Send raw degree angles directly (used by GripPose)
    public void SendServoLockDeg(int[] angles)
    {
        if (sp == null || !sp.IsOpen) return;
        string cmd = "S:";
        for (int i = 0; i < 5; i++)
        {
            cmd += Mathf.Clamp(angles[i], 0, 180).ToString();
            if (i < 4) cmd += ",";
        }
        cmd += "\n";
        try   { sp.Write(cmd); Debug.Log($"[HandSimulator] Servo lock: {cmd.Trim()}"); }
        catch (System.Exception e) { Debug.LogWarning($"[HandSimulator] Write error: {e.Message}"); }
    }

    public void SendServoRelease()
    {
        if (sp == null || !sp.IsOpen) return;
        try   { sp.Write("R\n"); Debug.Log("[HandSimulator] Servo release"); }
        catch (System.Exception e) { Debug.LogWarning($"[HandSimulator] Write error: {e.Message}"); }
    }

    void OnDestroy()
    {
        if (sp != null && sp.IsOpen) sp.Close();
    }
}