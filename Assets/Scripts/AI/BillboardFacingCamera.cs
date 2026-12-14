using UnityEngine;

/// <summary>Keeps a flat sprite plane facing the active camera.</summary>
public sealed class BillboardFacingCamera : MonoBehaviour
{
    [SerializeField] private bool lockVerticalAxis = true;

    private void LateUpdate()
    {
        Camera targetCamera = Camera.main;
        if (targetCamera == null) return;

        Vector3 direction = targetCamera.transform.position - transform.position;
        if (lockVerticalAxis) direction.y = 0f;
        if (direction.sqrMagnitude > 0.0001f)
            transform.rotation = Quaternion.LookRotation(direction.normalized, Vector3.up);
    }
}
