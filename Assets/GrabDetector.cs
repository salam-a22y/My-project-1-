using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Distance-based grab detector.
/// Every frame measures distance from each fingertip Transform to nearby GrabbableObjects.
/// When 3+ fingertips are within grabRange → fires onFirstContact callback with curl values.
/// </summary>
public class GrabDetector : MonoBehaviour
{
    [Header("Grab Settings")]
    public int   requiredFingerCount = 3;
    public float grabRange           = 0.04f;

    [Header("Fingertip Transforms (0=Thumb 1=Index 2=Middle 3=Ring 4=Pinky)")]
    public Transform[] fingertips = new Transform[5];

    [Header("Attach Point")]
    [Tooltip("Empty GameObject on the palm — grabbed object snaps here")]
    public Transform handAttachPoint;

    // ── Internal ──────────────────────────────────────────────────────────
    HandSimulator              _hand;
    Action<float[]>            _onFirstContact;   // callback → GrabToggle
    GrabbableObject            _heldObject;
    bool                       _watching  = false;
    bool                       _contacted = false;

    void Awake()
    {
        _hand = GetComponent<HandSimulator>();
    }

    void OnDrawGizmosSelected()
    {
        if (fingertips == null) return;
        Gizmos.color = Color.yellow;
        foreach (var t in fingertips)
            if (t != null) Gizmos.DrawWireSphere(t.position, grabRange);
    }

    /// <summary>Called by GrabToggle when G is pressed to start closing.</summary>
    public void StartWatching(Action<float[]> onFirstContact)
    {
        _onFirstContact = onFirstContact;
        _watching       = true;
        _contacted      = false;
        _heldObject     = null;
    }

    /// <summary>Called by GrabToggle on release.</summary>
    public void Release()
    {
        if (_heldObject != null)
        {
            _heldObject.Detach();
            _heldObject = null;
        }
        _watching   = false;
        _contacted  = false;
    }

    void Update()
    {
        if (!_watching || _contacted) return;

        // Find all grabbable objects in the scene
        GrabbableObject[] grabbables = FindObjectsByType<GrabbableObject>(FindObjectsInactive.Exclude);

        foreach (var obj in grabbables)
        {
            if (obj == null || obj.IsHeld) continue;

            int contactCount = CountFingertipsNear(obj);

            if (contactCount >= requiredFingerCount)
            {
                // Grab confirmed — read curl values at this exact moment
                float[] curlAtContact = new float[5];
                for (int i = 0; i < 5; i++)
                    curlAtContact[i] = _hand.GetCurl(i);

                // Attach object to hand
                obj.AttachToHand(handAttachPoint);
                _heldObject = obj;
                _contacted  = true;

                // Fire callback to GrabToggle so it can freeze fingers + send servo command
                _onFirstContact?.Invoke(curlAtContact);

                Debug.Log($"[GrabDetector] Grabbed: {obj.name} with {contactCount} fingers");
                return;
            }
        }
    }

    int CountFingertipsNear(GrabbableObject obj)
    {
        Collider col = obj.GetComponent<Collider>();
        if (col == null) return 0;

        int count = 0;
        foreach (var tip in fingertips)
        {
            if (tip == null) continue;
            Vector3 closest = col.ClosestPoint(tip.position);
            if (Vector3.Distance(tip.position, closest) <= grabRange)
                count++;
        }
        return count;
    }
}