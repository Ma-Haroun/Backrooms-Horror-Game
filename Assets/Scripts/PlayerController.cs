using System;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float walkSpeed = 3f;
    [SerializeField] private float sprintSpeed = 6f;
    [SerializeField] private float gravity = -20f;
    [SerializeField] private float jumpHeight = 1.2f;

    [Header("Dash Jump")]
    [SerializeField] private float dashJumpHeight = 1.55f;
    [SerializeField] private float dashForwardSpeed = 11.5f;
    [SerializeField] private float dashDuration = 0.48f;
    [SerializeField] private float dashCooldown = 0.85f;
    [SerializeField] private float dashStaminaCost = 20f;

    [Header("Camera")]
    [SerializeField] private float eyeHeight = 1.65f;

    [Header("Animation")]
    [SerializeField] private Animator animator;
    [SerializeField] private float fallTimeout = 0.15f;

    private CharacterController controller;
    private PlayerStamina stamina;
    private float verticalVelocity;
    private float fallTimeoutDelta;
    private float dashTimer;
    private float dashCooldownRemaining;
    private Vector3 dashDirection;
    private bool wasGroundedLastFrame = true;
    private bool pendingHeavyLanding;
    private float airborneDuration;
    private float smoothedAnimSpeed;

#if ENABLE_INPUT_SYSTEM
    private PlayerInput playerInput;
    private InputAction moveAction;
    private InputAction jumpAction;
    private InputAction sprintAction;
#endif

    public event Action OnJumped;
    public event Action OnDashJumped;
    public event Action<bool> OnLanded;

    public bool IsSprinting { get; private set; }
    public bool CanSprint { get; set; } = true;
    public float EyeHeight => eyeHeight;
    public bool IsGrounded => controller != null && controller.isGrounded;
    public bool IsMoving { get; private set; }
    public bool IsDashing => dashTimer > 0f;
    public float HorizontalSpeed { get; private set; }

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        stamina = GetComponent<PlayerStamina>();
        fallTimeoutDelta = fallTimeout;

        if (animator == null)
            animator = GetComponentInChildren<Animator>();

#if ENABLE_INPUT_SYSTEM
        playerInput = GetComponent<PlayerInput>();
#endif
    }

    private void Start()
    {
#if ENABLE_INPUT_SYSTEM
        ResolveInputActions();
#endif
        wasGroundedLastFrame = controller != null && controller.isGrounded;
    }

    private void OnEnable()
    {
#if ENABLE_INPUT_SYSTEM
        ResolveInputActions();
        if (playerInput != null && playerInput.actions != null && !playerInput.actions.enabled)
        {
            playerInput.actions.Enable();
        }
#endif
    }

#if ENABLE_INPUT_SYSTEM
    private void ResolveInputActions()
    {
        if (playerInput == null)
            playerInput = GetComponent<PlayerInput>();

        if (playerInput != null && playerInput.actions != null)
        {
            if (moveAction == null) moveAction = playerInput.actions.FindAction("Move");
            if (jumpAction == null) jumpAction = playerInput.actions.FindAction("Jump");
            if (sprintAction == null) sprintAction = playerInput.actions.FindAction("Sprint");
        }
    }
#endif

    private void OnDisable()
    {
        IsSprinting = false;
        IsMoving = false;
        HorizontalSpeed = 0f;
        dashTimer = 0f;
        smoothedAnimSpeed = 0f;

        if (animator != null)
        {
            animator.SetFloat("Speed", 0f);
            animator.SetBool("IsSprinting", false);
        }
    }

    private void Update()
    {
        if (dashCooldownRemaining > 0f)
        {
            dashCooldownRemaining = Mathf.Max(0f, dashCooldownRemaining - Time.deltaTime);
        }

        Vector2 moveInput = ReadMoveInput();
        Vector3 move = Vector3.ClampMagnitude(
            transform.right * moveInput.x + transform.forward * moveInput.y, 1f
        );

        bool hasInput = move.sqrMagnitude > 0.01f;
        IsMoving = hasInput;

        // Sprint
        IsSprinting = hasInput && CanSprint && ReadSprintHeld();
        float baseSpeed = IsSprinting ? sprintSpeed : walkSpeed;
        Vector3 horizontalMove = move * baseSpeed;

        // Ground check, jump, and forward Dash Jump
        bool grounded = controller.isGrounded;
        bool jumpedThisFrame = false;

        if (grounded)
        {
            fallTimeoutDelta = fallTimeout;

            if (verticalVelocity < 0f)
                verticalVelocity = -2f;

            bool jumpPressed = ReadJumpPressed();
            bool dashKeyPressed = ReadDashJumpPressed();
            bool wantsDashJump = (dashKeyPressed || (jumpPressed && IsSprinting)) && dashCooldownRemaining <= 0f;

            if (wantsDashJump && (stamina == null || stamina.TryConsume(dashStaminaCost)))
            {
                Vector3 dir = hasInput ? move.normalized : transform.forward;
                dir.y = 0f;
                dashDirection = dir.sqrMagnitude > 0.001f ? dir.normalized : transform.forward;
                dashTimer = dashDuration;
                dashCooldownRemaining = dashCooldown;
                verticalVelocity = Mathf.Sqrt(dashJumpHeight * -2f * gravity);
                fallTimeoutDelta = 0f;
                jumpedThisFrame = true;
                pendingHeavyLanding = true;

                if (animator != null)
                {
                    animator.SetTrigger("DashJump");
                }

                OnDashJumped?.Invoke();
            }
            else if (jumpPressed)
            {
                verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
                fallTimeoutDelta = 0f;
                jumpedThisFrame = true;
                pendingHeavyLanding = false;

                if (animator != null)
                {
                    animator.SetTrigger("Jump");
                }

                OnJumped?.Invoke();
            }
        }
        else if (fallTimeoutDelta > 0f)
        {
            fallTimeoutDelta -= Time.deltaTime;
        }

        // Apply active forward Dash Jump surge
        if (dashTimer > 0f)
        {
            dashTimer = Mathf.Max(0f, dashTimer - Time.deltaTime);
            float normalizedRemaining = dashDuration > 0f ? (dashTimer / dashDuration) : 0f;
            float surgeSpeed = Mathf.Lerp(baseSpeed, dashForwardSpeed, normalizedRemaining * normalizedRemaining);
            Vector3 dashVelocity = dashDirection * surgeSpeed;
            horizontalMove = Vector3.Lerp(dashVelocity, horizontalMove, 0.2f);
        }

        HorizontalSpeed = new Vector2(horizontalMove.x, horizontalMove.z).magnitude;

        // Gravity
        verticalVelocity += gravity * Time.deltaTime;

        Vector3 velocity = horizontalMove + Vector3.up * verticalVelocity;
        controller.Move(velocity * Time.deltaTime);

        bool postMoveGrounded = controller.isGrounded;
        if (postMoveGrounded && !jumpedThisFrame)
        {
            fallTimeoutDelta = fallTimeout;
            if (!wasGroundedLastFrame)
            {
                if (airborneDuration >= 0.14f)
                {
                    bool heavy = pendingHeavyLanding || airborneDuration >= 0.65f;
                    OnLanded?.Invoke(heavy);
                }
                pendingHeavyLanding = false;
                airborneDuration = 0f;
                if (dashTimer > 0.08f) dashTimer = 0.08f;
            }
        }
        else if (!postMoveGrounded)
        {
            airborneDuration += Time.deltaTime;
        }

        wasGroundedLastFrame = postMoveGrounded && !jumpedThisFrame;

        // Dance
        if (ReadDancePressed())
        {
            if (animator != null)
                animator.SetTrigger("Dance");
        }

        // Update animations
        bool animatorGrounded = !jumpedThisFrame && (postMoveGrounded || fallTimeoutDelta > 0f);
        UpdateAnimator(hasInput, animatorGrounded);
    }

    private Vector2 ReadMoveInput()
    {
#if ENABLE_INPUT_SYSTEM
        if (moveAction != null)
        {
            return moveAction.ReadValue<Vector2>();
        }

        if (Keyboard.current != null)
        {
            float x = 0f;
            float y = 0f;
            if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) x += 1f;
            if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) x -= 1f;
            if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed) y += 1f;
            if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed) y -= 1f;
            return new Vector2(x, y);
        }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
        return new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
#else
        return Vector2.zero;
#endif
    }

    private bool ReadSprintHeld()
    {
#if ENABLE_INPUT_SYSTEM
        bool actionHeld = sprintAction != null && sprintAction.IsPressed();
        bool shiftHeld = Keyboard.current != null &&
                         (Keyboard.current.leftShiftKey.isPressed || Keyboard.current.rightShiftKey.isPressed);
        if (actionHeld || shiftHeld) return true;
        if (sprintAction != null || Keyboard.current != null) return false;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
#else
        return false;
#endif
    }

    private bool ReadJumpPressed()
    {
#if ENABLE_INPUT_SYSTEM
        if (jumpAction != null)
        {
            return jumpAction.WasPressedThisFrame();
        }

        if (Keyboard.current != null)
        {
            return Keyboard.current.spaceKey.wasPressedThisFrame;
        }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetButtonDown("Jump");
#else
        return false;
#endif
    }

    private bool ReadDashJumpPressed()
    {
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null)
        {
            return Keyboard.current.fKey.wasPressedThisFrame;
        }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetKeyDown(KeyCode.F);
#else
        return false;
#endif
    }

    private bool ReadDancePressed()
    {
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null)
        {
            return Keyboard.current.qKey.wasPressedThisFrame;
        }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetKeyDown(KeyCode.Q);
#else
        return false;
#endif
    }

    private void UpdateAnimator(bool hasInput, bool animatorGrounded)
    {
        if (animator == null) return;

        float targetSpeed = hasInput ? (IsSprinting ? 1f : 0.5f) : 0f;
        smoothedAnimSpeed = Mathf.MoveTowards(smoothedAnimSpeed, targetSpeed, Time.deltaTime * 10f);

        animator.SetFloat("Speed", smoothedAnimSpeed);
        animator.SetBool("IsSprinting", IsSprinting);
        animator.SetBool("IsGrounded", animatorGrounded);
    }

    // Receiver for Starter Assets JumpLand animation event so Animator logs no missing-receiver warnings.
    private void OnLand(AnimationEvent animationEvent)
    {
    }
}
