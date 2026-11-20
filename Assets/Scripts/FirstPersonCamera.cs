using UnityEngine;

public class FirstPersonCamera : MonoBehaviour
{
    [Header("Player")]
    [SerializeField] private Transform player;

    [Header("Camera Settings")]
    [SerializeField] private float sensitivity = 2.5f;
    [SerializeField] private float verticalSensitivity = 5f;   // NEW
    [SerializeField] private float minPitch = -180f;              // CHANGED
    [SerializeField] private float maxPitch = 90f;               // CHANGED
    [SerializeField] private float forwardOffset = 0.6f;         // CHANGED

    private PlayerController playerController;

    private float yaw;
    private float pitch;

    private void Start()
    {
        if (player == null)
        {
            Debug.LogError("Player is not assigned to FirstPersonCamera!");
            enabled = false;
            return;
        }

        playerController = player.GetComponent<PlayerController>();

        if (playerController == null)
        {
            Debug.LogError("PlayerController component not found!");
            enabled = false;
            return;
        }

        yaw = player.eulerAngles.y;

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void LateUpdate()
    {
        if (player == null || playerController == null) return;

        yaw += Input.GetAxis("Mouse X") * sensitivity;
        pitch -= Input.GetAxis("Mouse Y") * sensitivity * verticalSensitivity;   // CHANGED

        pitch = Mathf.Clamp(pitch, minPitch, maxPitch);

        transform.rotation = Quaternion.Euler(pitch, yaw, 0f);

        transform.position = player.position
                           + Vector3.up * playerController.EyeHeight
                           + Quaternion.Euler(0f, yaw, 0f) * Vector3.forward * forwardOffset;

        player.rotation = Quaternion.Euler(0f, yaw, 0f);
    }
}