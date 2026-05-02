using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;

/// <summary>
/// Attach to XR Origin.
/// Left thumbstick moves the player using OpenXR input.
/// </summary>
public class VRMovement : MonoBehaviour
{
    [Header("Movement")]
    public float moveSpeed = 2f;

    [Header("References")]
    [Tooltip("Drag Main Camera here")]
    public Transform cameraTransform;

    [Header("Input Action")]
    [Tooltip("Assign XRI Left Locomotion/Move from XRI Default Input Actions")]
    public InputActionReference moveAction;

    CharacterController _cc;

    void Start()
    {
        _cc = GetComponent<CharacterController>();
        if (_cc == null)
        {
            _cc = gameObject.AddComponent<CharacterController>();
            _cc.height = 1.8f;
            _cc.center = new Vector3(0, 0.9f, 0);
            _cc.radius = 0.3f;
        }

        if (cameraTransform == null)
            cameraTransform = Camera.main?.transform;

        moveAction?.action.Enable();
    }

    void OnDestroy()
    {
        moveAction?.action.Disable();
    }

    void Update()
    {
        if (moveAction == null) return;

        Vector2 input = moveAction.action.ReadValue<Vector2>();

        if (input.magnitude < 0.1f)
        {
            // Still apply gravity when not moving
            _cc.Move(new Vector3(0, Physics.gravity.y * Time.deltaTime, 0));
            return;
        }

        Vector3 forward = cameraTransform.forward;
        Vector3 right   = cameraTransform.right;
        forward.y = 0; forward.Normalize();
        right.y   = 0; right.Normalize();

        Vector3 move = (forward * input.y + right * input.x) * moveSpeed * Time.deltaTime;
        move.y = Physics.gravity.y * Time.deltaTime;

        _cc.Move(move);
    }
}