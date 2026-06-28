using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(PlatformerPlayer))]
public class PlatformerPlayerControls : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] float moveSpeed = 6f;
    [SerializeField] float jumpForce = 12f;

    [Header("Ground Check")]
    [SerializeField] Transform groundCheck;
    [SerializeField] float groundCheckRadius = 0.2f;
    [SerializeField] LayerMask groundLayers;

    [Header("Animation")]
    [SerializeField] Animator animator;
    [SerializeField] float movingThreshold = 0.1f;
    [SerializeField] float fallingVelocityThreshold = -0.05f;

    static readonly int IsMovingId = Animator.StringToHash("IsMoving");
    static readonly int IsStunnedId = Animator.StringToHash("IsStunned");
    static readonly int IsInAirId = Animator.StringToHash("IsInAir");
    static readonly int IsFallingId = Animator.StringToHash("IsFalling");
    static readonly int IsGroundedId = Animator.StringToHash("IsGrounded");
    static readonly int JumpId = Animator.StringToHash("Jump");

    [Header("Platformer Bounds")]
    [SerializeField] string platformerSceneName = "platforming mode";
    [SerializeField] bool clampToGameEdgeInPlatformer = true;
    [SerializeField] Vector2 edgeMargin = new(0.35f, 0.35f);

    Rigidbody2D rb;
    PlatformerPlayer platformerPlayer;
    InputActions inputActions;
    bool jumpQueued;
    bool isGrounded;

    public bool IsGrounded => isGrounded;

    void Awake()
    {
        inputActions = new InputActions();
        rb = GetComponent<Rigidbody2D>();
        platformerPlayer = GetComponent<PlatformerPlayer>();

        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        // Sprites face left at positive scale.x.
        Vector3 scale = transform.localScale;
        scale.x = Mathf.Abs(scale.x);
        transform.localScale = scale;
    }

    void OnEnable()
    {
        inputActions.PlatformingPlayerControls.Enable();
    }

    void OnDisable()
    {
        inputActions.PlatformingPlayerControls.Disable();
    }

    void OnDestroy()
    {
        inputActions?.Dispose();
    }

    void Update()
    {
        if (ReadJumpPressed())
            jumpQueued = true;
    }

    void FixedUpdate()
    {
        isGrounded = CheckGrounded();

        if (PlatformerSceneIntro.IsBlockingGameplay || PlatformerSlideBar.IsBlockingGameplay)
            return;

        if (platformerPlayer.IsStunned)
        {
            jumpQueued = false;
            return;
        }

        float horizontalInput = ReadHorizontalInput();
        ApplyFacing(horizontalInput);

        Vector2 velocity = rb.linearVelocity;
        velocity.x = horizontalInput * moveSpeed;
        rb.linearVelocity = velocity;

        if (jumpQueued && isGrounded)
        {
            rb.linearVelocity = new Vector2(velocity.x, jumpForce);
            jumpQueued = false;

            if (animator != null)
            {
                animator.SetBool(IsGroundedId, false);
                animator.SetTrigger(JumpId);
            }
        }

        ClampToHorizontalBounds();
    }

    void LateUpdate()
    {
        UpdateAnimatorParameters();
    }

    void ClampToHorizontalBounds()
    {
        if (!clampToGameEdgeInPlatformer || !IsInPlatformerScene())
            return;

        if (!GameEdge.TryGetPlayableBounds(out float minX, out float maxX, out _, out _))
            return;

        Vector2 position = rb.position;
        float clampedX = Mathf.Clamp(position.x, minX + edgeMargin.x, maxX - edgeMargin.x);

        if (Mathf.Abs(clampedX - position.x) <= 0.001f)
            return;

        rb.position = new Vector2(clampedX, position.y);

        Vector2 velocity = rb.linearVelocity;
        velocity.x = 0f;
        rb.linearVelocity = velocity;
    }

    bool IsInPlatformerScene()
    {
        return string.Equals(
            SceneManager.GetActiveScene().name,
            platformerSceneName,
            System.StringComparison.OrdinalIgnoreCase);
    }

    float ReadHorizontalInput()
    {
        float horizontal = inputActions.PlatformingPlayerControls.Movement.ReadValue<Vector2>().x;

        if (inputActions.PlatformingPlayerControls.Left.IsPressed())
            horizontal = -1f;

        if (inputActions.PlatformingPlayerControls.Right.IsPressed())
            horizontal = 1f;

        if (Mathf.Abs(horizontal) < 0.1f)
            return 0f;

        return Mathf.Sign(horizontal);
    }

    bool ReadJumpPressed()
    {
        return inputActions.PlatformingPlayerControls.Jump.WasPressedThisFrame()
            || inputActions.PlatformingPlayerControls.Up.WasPressedThisFrame();
    }

    bool CheckGrounded()
    {
        if (groundCheck == null)
            return Mathf.Abs(rb.linearVelocity.y) < 0.01f;

        return Physics2D.OverlapCircle(groundCheck.position, groundCheckRadius, groundLayers);
    }

    void ApplyFacing(float horizontalInput)
    {
        if (Mathf.Abs(horizontalInput) < 0.01f)
            return;

        // Sprites are drawn facing left; flip when moving right.
        Vector3 scale = transform.localScale;
        scale.x = Mathf.Abs(scale.x) * (horizontalInput > 0f ? -1f : 1f);
        transform.localScale = scale;
    }

    void UpdateAnimatorParameters()
    {
        if (animator == null)
            return;

        Vector2 velocity = rb.linearVelocity;
        bool isStunned = platformerPlayer.IsStunned;
        bool isInAir = !isGrounded;
        bool isMoving = isGrounded && !isStunned && Mathf.Abs(velocity.x) > movingThreshold;
        bool isFalling = isInAir && !isStunned && velocity.y < fallingVelocityThreshold;

        animator.SetBool(IsStunnedId, isStunned);
        animator.SetBool(IsGroundedId, isGrounded);
        animator.SetBool(IsInAirId, isInAir);
        animator.SetBool(IsFallingId, isFalling);
        animator.SetBool(IsMovingId, isMoving);
    }

#if UNITY_EDITOR
    void OnDrawGizmosSelected()
    {
        if (groundCheck == null)
            return;

        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(groundCheck.position, groundCheckRadius);
    }
#endif
}
