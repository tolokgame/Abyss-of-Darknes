using UnityEngine;

public class Billboard : MonoBehaviour
{
    private Camera playerCamera;

    void Start()
    {
        playerCamera = Camera.main;
    }

    void LateUpdate()
    {
        if (playerCamera == null) return;

        transform.forward = playerCamera.transform.forward;
    }
}