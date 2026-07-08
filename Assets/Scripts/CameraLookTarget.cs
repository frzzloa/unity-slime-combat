using UnityEngine;
using UnityEngine.InputSystem;
using Unity.Cinemachine;

/// <summary>
/// Camera orbit target. Follows the Player's position but rotates independently
/// with mouse input. CM ThirdPersonFollow reads this object's rotation to position
/// the camera. Per CM3 docs: the tracking target's rotation controls the camera.
/// </summary>
public class CameraLookTarget : MonoBehaviour
{
    [SerializeField] private Transform player;
    [SerializeField] private InputActionAsset inputActions;
    [SerializeField] private float sensitivity = 0.15f;
    [SerializeField] private float minPitch = -30f;
    [SerializeField] private float maxPitch = 60f;

    [Header("Dynamic Camera Distance")]
    [SerializeField] private CinemachineThirdPersonFollow tpsFollow;
    [Tooltip("CameraDistance when pitch <= 0 (looking level or up).")]
    [SerializeField] private float minCameraDistance = 5f;
    [Tooltip("CameraDistance when pitch reaches maxPitch (looking down).")]
    [SerializeField] private float maxCameraDistance = 7f;

    private float yaw;
    private float pitch;
    private InputAction lookAction;

    private void Start()
    {
        if (inputActions != null)
        {
            var map = inputActions.FindActionMap("Player");
            lookAction = map?.FindAction("Look");
        }

        yaw = transform.eulerAngles.y;
        pitch = 20f;

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void LateUpdate()
    {
        if (player == null) return;

        if (lookAction != null)
        {
            Vector2 delta = lookAction.ReadValue<Vector2>();
            yaw += delta.x * sensitivity;
            pitch -= delta.y * sensitivity;
            pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
        }

        transform.rotation = Quaternion.Euler(pitch, yaw, 0f);

        // Dynamic camera distance based on pitch
        if (tpsFollow != null && maxPitch > 0f)
        {
            float t = Mathf.Clamp01(pitch / maxPitch);
            tpsFollow.CameraDistance = Mathf.Lerp(minCameraDistance, maxCameraDistance, t);
        }
    }
}
