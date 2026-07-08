using UnityEngine;

/// <summary>
/// Simple billboard: makes the GameObject always face the assigned camera.
/// Attach to any World Space UI or sprite you want to face the player.
/// </summary>
public class FaceCamera : MonoBehaviour
{
    [SerializeField] private Camera targetCamera;

    private void Start()
    {
        if (targetCamera == null)
            targetCamera = Camera.main;
    }

    private void LateUpdate()
    {
        if (targetCamera != null)
            transform.LookAt(transform.position + targetCamera.transform.forward, Vector3.up);
    }
}
