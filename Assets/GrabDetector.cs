using System;
using UnityEngine;

public class GrabDetector : MonoBehaviour
{
    [Header("Grab Settings")]
    public int   requiredFingerCount = 3;
    public float grabRange           = 0.04f;

    [Header("Fingertip Transforms (0=Thumb 1=Index 2=Middle 3=Ring 4=Pinky)")]
    public Transform[] fingertips = new Transform[5];

    [Header("Attach Point")]
    public Transform handAttachPoint;

    // ── Internal ──────────────────────────────────────────────────────────
    HandSimulator    _hand;
    Action<GripPose> _onFirstContact;
    GrabbableObject  _heldObject;
    bool             _watching  = false;
    bool             _contacted = false;

    public GrabbableObject HeldObject => _heldObject;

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

    public void StartWatching(Action<GripPose> onFirstContact)
    {
        _onFirstContact = onFirstContact;
        _watching       = true;
        _contacted      = false;
        _heldObject     = null;
    }

    public void Release()
    {
        // Hide all indicators
        ShowIndicators(null);

        if (_heldObject != null)
        {
            bool snapped = TrySnapToZone(_heldObject);
            if (!snapped)
                _heldObject.Detach();
            _heldObject = null;
        }

        _watching  = false;
        _contacted = false;
    }

    bool TrySnapToZone(GrabbableObject obj)
    {
        SnapZone[] zones = FindObjectsByType<SnapZone>(FindObjectsInactive.Exclude);
        foreach (var zone in zones)
            if (zone.TrySnap(obj)) return true;
        return false;
    }

    void Update()
    {
        if (!_watching) return;

        if (!_contacted)
        {
            // Looking for object to grab
            GrabbableObject[] grabbables = FindObjectsByType<GrabbableObject>(FindObjectsInactive.Exclude);
            foreach (var obj in grabbables)
            {
                if (obj == null || obj.IsHeld) continue;
                int contactCount = CountFingertipsNear(obj);
                if (contactCount >= requiredFingerCount)
                {
                    obj.AttachToHand(handAttachPoint);
                    _heldObject = obj;
                    _contacted  = true;
                    _onFirstContact?.Invoke(obj.gripPose);

                    // Show indicators for matching snap zones
                    ShowIndicators(obj);

                    Debug.Log($"[GrabDetector] Grabbed: {obj.name}");
                    return;
                }
            }
        }
        else if (_heldObject != null)
        {
            // Already holding — update indicator states based on proximity to slots
            UpdateIndicatorProximity(_heldObject);
        }
    }

    void ShowIndicators(GrabbableObject obj)
    {
        SnapZone[] zones = FindObjectsByType<SnapZone>(FindObjectsInactive.Exclude);
        foreach (var zone in zones)
        {
            SlotIndicator indicator = zone.GetComponent<SlotIndicator>();
            if (indicator == null) continue;

            if (obj == null)
            {
                indicator.Hide();
                continue;
            }

            // Show if zone accepts this object (tag match or no tag filter)
            bool tagMatch = string.IsNullOrEmpty(zone.acceptedTag)
                         || obj.CompareTag(zone.acceptedTag);

            if (tagMatch && !zone.IsOccupied)
                indicator.ShowIdle();
            else
                indicator.Hide();
        }
    }

    void UpdateIndicatorProximity(GrabbableObject obj)
    {
        SnapZone[] zones = FindObjectsByType<SnapZone>(FindObjectsInactive.Exclude);
        foreach (var zone in zones)
        {
            SlotIndicator indicator = zone.GetComponent<SlotIndicator>();
            if (indicator == null) continue;

            bool tagMatch = string.IsNullOrEmpty(zone.acceptedTag)
                         || obj.CompareTag(zone.acceptedTag);

            if (!tagMatch || zone.IsOccupied) continue;

            float dist = Vector3.Distance(obj.transform.position, zone.slotAttachPoint.position);
            if (dist <= zone.snapRadius)
                indicator.ShowReady();
            else
                indicator.ShowIdle();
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