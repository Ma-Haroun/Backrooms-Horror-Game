using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[DefaultExecutionOrder(-10)]
public class FirstPersonCamera : MonoBehaviour
{
    [Header("Player")]
    [SerializeField] private Transform player;

    [Header("Camera Settings")]
    [SerializeField] private float sensitivity = 2.5f;
    [SerializeField] private float verticalSensitivity = 1f;
    [SerializeField] private float minPitch = -80f;
    [SerializeField] private float maxPitch = 80f;
    [SerializeField] private float forwardOffset = 0.24f;

    [Header("Body Clearance")]
    [SerializeField] private Transform headBone;
    [SerializeField] private float headClearance = 0.18f;
    [SerializeField] private float maxForwardOffset = 0.48f;
    [SerializeField] private float forwardSmoothSpeed = 18f;
    [SerializeField] private float wallClearanceRadius = 0.08f;

    private PlayerController playerController;
    private float currentForwardOffset;

#if ENABLE_INPUT_SYSTEM
    private PlayerInput playerInput;
    private InputAction lookAction;
#endif

    private float yaw;
    private float pitch;
    private bool isCursorLocked;

    private void Start()
    {
        if (player == null)
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null)
            {
                player = playerObj.transform;
            }
        }

        if (player == null)
        {
            Debug.LogError("Player is not assigned to FirstPersonCamera!", this);
            enabled = false;
            return;
        }

        if (transform == player)
        {
            Debug.LogError("FirstPersonCamera must be attached to the Camera or a CameraRoot child, not the Player root!", this);
            enabled = false;
            return;
        }

        playerController = player.GetComponent<PlayerController>();

        if (playerController == null)
        {
            Debug.LogError("PlayerController component not found on Player!", this);
            enabled = false;
            return;
        }

        if (headBone == null)
        {
            Animator playerAnimator = player.GetComponentInChildren<Animator>();
            if (playerAnimator != null && playerAnimator.isHuman)
            {
                headBone = playerAnimator.GetBoneTransform(HumanBodyBones.Head);
            }
        }

        currentForwardOffset = forwardOffset;

#if ENABLE_INPUT_SYSTEM
        playerInput = player.GetComponent<PlayerInput>();
        if (playerInput != null && playerInput.actions != null)
        {
            lookAction = playerInput.actions.FindAction("Look");
        }
#endif

        yaw = player.eulerAngles.y;
        pitch = 0f;

        ApplySensitivityFromSettings();
        GameAudioSettings.OnSettingsChanged += ApplySensitivityFromSettings;

        LockCursor(true);
    }

    private void OnDestroy()
    {
        GameAudioSettings.OnSettingsChanged -= ApplySensitivityFromSettings;
    }

    private void ApplySensitivityFromSettings()
    {
        sensitivity = GameAudioSettings.MouseSensitivity;
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        if (hasFocus && enabled)
        {
            LockCursor(true);
        }
    }

    private void Update()
    {
        if (WasEscapePressed())
        {
            LockCursor(false);
        }
        else if (Cursor.lockState != CursorLockMode.Locked && WasLeftClickPressed())
        {
            LockCursor(true);
        }
    }

    private void LateUpdate()
    {
        if (player == null || playerController == null) return;

        if (Cursor.lockState == CursorLockMode.Locked || (Application.isBatchMode && isCursorLocked))
        {
            Vector2 lookInput = ReadLookInput();
            yaw += lookInput.x * sensitivity;
            pitch -= lookInput.y * sensitivity * verticalSensitivity;
            pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
        }

        // Rotate player yaw first so child camera targets don't inherit an extra rotation step.
        Quaternion flatYawRotation = Quaternion.Euler(0f, yaw, 0f);
        player.rotation = flatYawRotation;

        Vector3 flatForward = flatYawRotation * Vector3.forward;
        float desiredForward = forwardOffset;
        if (headBone != null)
        {
            float headForward = Vector3.Dot(headBone.position - player.position, flatForward);
            desiredForward = Mathf.Clamp(Mathf.Max(desiredForward, headForward + headClearance), forwardOffset, maxForwardOffset);
        }

        Vector3 eyeOrigin = player.position + Vector3.up * playerController.EyeHeight;
        if (Physics.SphereCast(eyeOrigin, wallClearanceRadius, flatForward, out RaycastHit wallHit, desiredForward, ~0, QueryTriggerInteraction.Ignore)
            && wallHit.transform != null && wallHit.transform.root != player.root)
        {
            desiredForward = Mathf.Min(desiredForward, Mathf.Max(forwardOffset, wallHit.distance));
        }

        // Push forward immediately when the head leans in, smooth back gently when standing up.
        if (desiredForward > currentForwardOffset)
        {
            currentForwardOffset = desiredForward;
        }
        else
        {
            currentForwardOffset = Mathf.Lerp(currentForwardOffset, desiredForward, Time.deltaTime * forwardSmoothSpeed);
        }

        Vector3 targetPosition = eyeOrigin + flatForward * currentForwardOffset;

        transform.SetPositionAndRotation(targetPosition, Quaternion.Euler(pitch, yaw, 0f));
    }

    private Vector2 ReadLookInput()
    {
#if ENABLE_INPUT_SYSTEM
        if (lookAction != null)
        {
            Vector2 raw = lookAction.ReadValue<Vector2>();
            bool isPointer = lookAction.activeControl != null && lookAction.activeControl.device is Pointer;
            return isPointer ? raw * 0.1f : raw * (60f * Time.deltaTime);
        }

        if (Mouse.current != null)
        {
            return Mouse.current.delta.ReadValue() * 0.1f;
        }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
        return new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y"));
#else
        return Vector2.zero;
#endif
    }

    private static bool WasEscapePressed()
    {
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null)
        {
            return Keyboard.current.escapeKey.wasPressedThisFrame;
        }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetKeyDown(KeyCode.Escape);
#else
        return false;
#endif
    }

    private static bool WasLeftClickPressed()
    {
#if ENABLE_INPUT_SYSTEM
        if (Mouse.current != null)
        {
            return Mouse.current.leftButton.wasPressedThisFrame;
        }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetMouseButtonDown(0);
#else
        return false;
#endif
    }

    private void LockCursor(bool locked)
    {
        isCursorLocked = locked;
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }
}