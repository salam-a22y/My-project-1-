using UnityEngine;

[System.Serializable]
public class GripPose
{
    [Header("Finger Curl (0=open, 1=closed)")]
    [Range(0f, 1f)] public float thumb  = 0.5f;
    [Range(0f, 1f)] public float index  = 0.7f;
    [Range(0f, 1f)] public float middle = 0.7f;
    [Range(0f, 1f)] public float ring   = 0.6f;
    [Range(0f, 1f)] public float pinky  = 0.5f;

    [Header("Servo Lock Angles (0=locked, 180=free)")]
    [Range(0, 180)] public int thumbServo  = 90;
    [Range(0, 180)] public int indexServo  = 70;
    [Range(0, 180)] public int middleServo = 70;
    [Range(0, 180)] public int ringServo   = 80;
    [Range(0, 180)] public int pinkyServo  = 90;

    public float[] GetCurls()  => new float[] { thumb,  index,  middle,  ring,  pinky  };
    public int[]   GetServos() => new int[]   { thumbServo, indexServo, middleServo, ringServo, pinkyServo };
}

public class GrabbableObject : MonoBehaviour
{
    [Header("Attach Point")]
    public Transform objectAttachPoint;

    [Tooltip("Optional tag for snap zone filtering")]
    public string objectTag = "";

    [Header("Custom Grip Pose")]
    public GripPose gripPose = new GripPose();

    public bool IsHeld { get; private set; } = false;

    Rigidbody  _rb;
    SnapZone   _currentZone;

    // Saved once at Awake — never recalculated
    Transform  _originalParent;
    Vector3    _originalLocalScale;
    Vector3    _originalLocalPosition;
    Quaternion _originalLocalRotation;
    Vector3    _originalWorldScale;    // lossyScale at start

    void Awake()
    {
        _rb                    = GetComponent<Rigidbody>();
        _originalParent        = transform.parent;
        _originalLocalScale    = transform.localScale;
        _originalLocalPosition = transform.localPosition;
        _originalLocalRotation = transform.localRotation;
        _originalWorldScale    = transform.lossyScale;
    }

    public void AttachToHand(Transform handAttachPoint)
    {
        if (_currentZone != null)
        {
            _currentZone.ClearSlot();
            _currentZone = null;
        }

        IsHeld = true;

        if (_rb != null)
        {
            _rb.isKinematic = true;
            _rb.useGravity  = false;
        }

        // Parent to hand
        transform.SetParent(handAttachPoint, true);

        // Align attach point
        if (objectAttachPoint != null)
        {
            transform.localPosition = -objectAttachPoint.localPosition;
            transform.localRotation = Quaternion.Inverse(objectAttachPoint.localRotation);
        }
        else
        {
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
        }

        // Calculate the localScale needed to achieve the original world scale
        // under the new parent
        // localScale = desiredWorldScale / parentWorldScale (component-wise)
        Vector3 parentWorld = handAttachPoint.lossyScale;
        transform.localScale = new Vector3(
            Mathf.Abs(parentWorld.x) > 0.0001f ? _originalWorldScale.x / parentWorld.x : _originalLocalScale.x,
            Mathf.Abs(parentWorld.y) > 0.0001f ? _originalWorldScale.y / parentWorld.y : _originalLocalScale.y,
            Mathf.Abs(parentWorld.z) > 0.0001f ? _originalWorldScale.z / parentWorld.z : _originalLocalScale.z
        );

        Debug.Log($"[GrabbableObject] {name} attached. localScale set to {transform.localScale}");
    }

    public void Detach()
    {
        IsHeld = false;

        // Restore to original parent and exact original local transform
        transform.SetParent(_originalParent, false);
        transform.localScale    = _originalLocalScale;
        transform.localPosition = _originalLocalPosition;
        transform.localRotation = _originalLocalRotation;

        if (_rb != null)
        {
            _rb.isKinematic = false;
            _rb.useGravity  = true;
        }

        Debug.Log($"[GrabbableObject] {name} released");
    }

    public void DetachForSnap()
    {
        IsHeld = false;

        // Keep world transform for snap animation
        Vector3    worldPos = transform.position;
        Quaternion worldRot = transform.rotation;

        transform.SetParent(null, false);
        transform.position   = worldPos;
        transform.rotation   = worldRot;
        transform.localScale = _originalWorldScale;

        if (_rb != null)
        {
            _rb.isKinematic = true;
            _rb.useGravity  = false;
        }
    }

    public void RegisterZone(SnapZone zone)
    {
        _currentZone = zone;
        IsHeld       = false;
    }
}