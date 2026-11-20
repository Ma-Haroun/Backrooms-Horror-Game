
using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float walkSpeed = 3f;
    [SerializeField] private float sprintSpeed = 6f;
    [SerializeField] private float gravity = -20f;
    [SerializeField] private float jumpHeight = 1.2f;

    [Header("Camera")]
    [SerializeField] private float eyeHeight = 1.7f;

    [Header("Animation")]
    [SerializeField] private Animator animator;

    private CharacterController controller;
    private float verticalVelocity;

    public bool IsSprinting { get; private set; }
    public bool CanSprint { get; set; } = true;
    public float EyeHeight => eyeHeight;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();

        if (animator == null)
            animator = GetComponent<Animator>();
    }

    private void Update()
    {
        // Read movement input
        float h = Input.GetAxisRaw("Horizontal");
        float v = Input.GetAxisRaw("Vertical");

        Vector3 move = Vector3.ClampMagnitude(
            transform.right * h + transform.forward * v, 1f
        );

        bool hasInput = move.sqrMagnitude > 0.01f;

        // Sprint
        IsSprinting = hasInput &&
                      CanSprint &&
                      (Input.GetKey(KeyCode.LeftShift) ||
                       Input.GetKey(KeyCode.RightShift));

        float currentSpeed = IsSprinting ? sprintSpeed : walkSpeed;

        Vector3 horizontalMove = move * currentSpeed;

        // Ground check and jump
        bool grounded = controller.isGrounded;

        if (grounded)
        {
            if (verticalVelocity < 0f)
                verticalVelocity = -2f;

            if (Input.GetButtonDown("Jump"))
            {
                verticalVelocity = Mathf.Sqrt(
                    jumpHeight * -2f * gravity
                );

                if (animator != null)
                    animator.SetTrigger("Jump");
            }
        }

        // Gravity
        verticalVelocity += gravity * Time.deltaTime;

        Vector3 velocity =
            horizontalMove + Vector3.up * verticalVelocity;

        controller.Move(velocity * Time.deltaTime);

        // Dance
        if (Input.GetKeyDown(KeyCode.Q))
        {
            if (animator != null)
                animator.SetTrigger("Dance");
        }

        // Update animations
        UpdateAnimator(hasInput);
    }

    private void UpdateAnimator(bool hasInput)
    {
        if (animator == null) return;

        animator.SetFloat("Speed", hasInput ? 1f : 0f);

        animator.SetBool("IsSprinting", IsSprinting);

        animator.SetBool("IsGrounded", controller.isGrounded);
    }
}
