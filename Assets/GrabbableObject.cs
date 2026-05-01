using UnityEngine;

/// <summary>
/// Attach to any object you want to be grabbable.
/// Create an empty child called ObjectAttachPoint and assign it below.
/// The object will snap to the hand attach point when grabbed.
/// </summary>
public class GrabbableObject : MonoBehaviour
{
    [Header("Attach Point")]
    [Tooltip("Empty child GameObject at the natural grip center of this object")]
    public Transform objectAttachPoint;

    [Header("Snap Zone")]
    [Tooltip("Optional tag — only snap zones with matching tag will accept this object")]
    public string objectTag = "";

    public bool IsHeld { get; private set; } = false;

    Transform _handAttach;
    Rigidbody _rb;

    void Awake()
    {
        _rb = GetComponent<Rigidbody>();
    }

    public void AttachToHand(Transform handAttachPoint)
    {
        IsHeld      = true;
        _handAttach = handAttachPoint;

        // Disable physics while held
        if (_rb != null)
        {
            _rb.isKinematic = true;
            _rb.useGravity  = false;
        }

        // Parent to hand attach point
        transform.SetParent(handAttachPoint);

        // Align object attach point to hand attach point
        if (objectAttachPoint != null)
        {
            // Offset so objectAttachPoint sits exactly on handAttachPoint
            transform.localPosition = -objectAttachPoint.localPosition;
            transform.localRotation = Quaternion.Inverse(objectAttachPoint.localRotation);
        }
        else
        {
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
        }

        Debug.Log($"[GrabbableObject] {name} attached to hand");
    }

    public void Detach()
    {
        IsHeld = false;
        transform.SetParent(null);

        // Re-enable physics
        if (_rb != null)
        {
            _rb.isKinematic = false;
            _rb.useGravity  = true;
        }

        Debug.Log($"[GrabbableObject] {name} released");
    }

    /// <summary>Called by SnapZone when the object lands in a slot.</summary>
    public void SnapToZone(Transform slotAttachPoint)
    {
        IsHeld = false;
        transform.SetParent(slotAttachPoint);
        transform.localPosition = Vector3.zero;
        transform.localRotation = Quaternion.identity;

        if (_rb != null)
        {
            _rb.isKinematic = true;
            _rb.useGravity  = false;
        }

        Debug.Log($"[GrabbableObject] {name} snapped to slot");
    }
}