using System.Collections;
using UnityEngine;

public class SnapZone : MonoBehaviour
{
    [Header("Slot Setup")]
    public Transform slotAttachPoint;
    public string    acceptedTag = "";

    [Header("Detection")]
    public float snapRadius = 0.5f;

    [Header("Animation")]
    public float snapSpeed = 8f;

    public bool IsOccupied => _isOccupied;
    bool            _isOccupied = false;
    GrabbableObject _snappedObject;

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, snapRadius);
    }

    public bool TrySnap(GrabbableObject obj)
    {
        if (_isOccupied) return false;
        if (obj == null)  return false;

        if (!string.IsNullOrEmpty(acceptedTag) && !obj.CompareTag(acceptedTag))
            return false;

        float dist = Vector3.Distance(obj.transform.position, slotAttachPoint.position);
        Debug.Log($"[SnapZone] Distance: {dist:F4}m  radius: {snapRadius}m");
        if (dist > snapRadius)
        {
            Debug.Log("[SnapZone] Rejected — too far");
            return false;
        }

        _isOccupied    = true;
        _snappedObject = obj;
        obj.DetachForSnap();
        StartCoroutine(SlideIntoSlot(obj));
        return true;
    }

    public void ClearSlot()
    {
        _isOccupied    = false;
        _snappedObject = null;
    }

    IEnumerator SlideIntoSlot(GrabbableObject obj)
    {
        Rigidbody rb = obj.GetComponent<Rigidbody>();
        if (rb != null) rb.isKinematic = true;

        Transform t = obj.transform;

        // Fully unparent — clean world space, no inherited scale/rotation
        t.SetParent(null, true);

        // Target rotation = exactly what SlotAttachPoint is set to in the scene
        // Target position = SlotAttachPoint position, offset by ObjectAttachPoint local pos
        Quaternion targetRot = slotAttachPoint.rotation;
        Vector3    targetPos = slotAttachPoint.position;

        if (obj.objectAttachPoint != null)
            targetPos = slotAttachPoint.position
                        - targetRot * obj.objectAttachPoint.localPosition;

        Debug.Log($"[SnapZone] Target rot: {targetRot.eulerAngles}  pos: {targetPos}");

        // Smooth slide
        while (Vector3.Distance(t.position, targetPos) > 0.001f ||
               Quaternion.Angle(t.rotation, targetRot) > 0.1f)
        {
            t.position = Vector3.Lerp(t.position,    targetPos, snapSpeed * Time.deltaTime);
            t.rotation = Quaternion.Slerp(t.rotation, targetRot, snapSpeed * Time.deltaTime);
            yield return null;
        }

        // Lock exactly
        t.position = targetPos;
        t.rotation = targetRot;
        t.SetParent(slotAttachPoint, true);

        obj.RegisterZone(this);
        Debug.Log($"[SnapZone] Locked. Final rot: {t.eulerAngles}");
    }
}