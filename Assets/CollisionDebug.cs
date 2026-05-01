using UnityEngine;

/// <summary>
/// TEMPORARY DEBUG SCRIPT — add to the cylinder to test collisions.
/// Remove this once grab is working.
/// </summary>
public class CollisionDebug : MonoBehaviour
{
    void OnTriggerEnter(Collider other)
    {
        Debug.Log($"[CollisionDebug] TriggerEnter from: {other.gameObject.name} " +
                  $"on {other.gameObject.transform.parent?.name}");
    }

    void OnTriggerStay(Collider other)
    {
        // Uncomment if you want continuous contact logging
        // Debug.Log($"[CollisionDebug] TriggerStay: {other.gameObject.name}");
    }

    void OnTriggerExit(Collider other)
    {
        Debug.Log($"[CollisionDebug] TriggerExit from: {other.gameObject.name}");
    }

    void OnCollisionEnter(Collision col)
    {
        Debug.Log($"[CollisionDebug] CollisionEnter from: {col.gameObject.name}");
    }
}
