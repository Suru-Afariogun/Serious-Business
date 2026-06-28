using UnityEngine;

public abstract class ParameterAnimatedEnemy : Enemy
{
    static readonly int IsGroundedId = Animator.StringToHash("IsGrounded");
    static readonly int IsChasingId = Animator.StringToHash("IsChasing");

    [Header("Ground Check")]
    [SerializeField] protected Transform groundCheck;
    [SerializeField] protected float groundCheckRadius = 0.2f;
    [SerializeField] protected LayerMask groundLayers = ~0;

    [Header("Satisfied Patrol")]
    [SerializeField] protected float satisfiedPatrolDistance = 5f;
    [SerializeField] protected float satisfiedPatrolSpeedMultiplier = 0.65f;

    protected bool isGrounded;
    public bool IsGroundedNow => isGrounded;
    protected bool satisfiedPatrolActive;
    protected Vector2 satisfiedPatrolOrigin;
    protected int satisfiedPatrolDirection = 1;

    protected override void Start()
    {
        base.Start();
        TryBeginSatisfiedPatrolFromSession();
    }

    protected override void OnStateChanged(EnemyState newState)
    {
        if (newState == EnemyState.Satisfied)
            TryBeginSatisfiedPatrolFromSession();
        else
            satisfiedPatrolActive = false;
    }

    protected override void RefreshTypeBehavior()
    {
        if (currentState == EnemyState.Satisfied)
            TryBeginSatisfiedPatrolFromSession();
    }

    protected override void FixedUpdate()
    {
        if (currentState == EnemyState.Satisfied && satisfiedPatrolActive)
        {
            TickSatisfiedPatrol();
            isGrounded = CheckGrounded();
            UpdateAnimatorParameters();
            ApplyFacing();
            return;
        }

        base.FixedUpdate();
        isGrounded = CheckGrounded();
        UpdateAnimatorParameters();
        ApplyFacing();
    }

    protected override void UpdateMovementAnimation(bool moving)
    {
    }

    protected override void UpdateStateAnimation(EnemyState state)
    {
    }

    protected override bool UsesSatisfiedAnimation()
    {
        return false;
    }

    protected virtual void UpdateAnimatorParameters()
    {
        if (animator == null)
            return;

        bool chasing = isChasing &&
                       (currentState == EnemyState.Unsatisfied || satisfiedPatrolActive);

        animator.SetBool(IsGroundedId, isGrounded);
        animator.SetBool(IsChasingId, chasing);
    }

    protected void TryBeginSatisfiedPatrolFromSession()
    {
        if (currentState != EnemyState.Satisfied)
            return;

        if (!ShouldUseSatisfiedPatrol())
            return;

        BeginSatisfiedPatrol();
    }

    protected virtual bool ShouldUseSatisfiedPatrol()
    {
        return PlatformerSession.Instance.ShouldUseSatisfiedPatrol(StableId);
    }

    protected void BeginSatisfiedPatrol()
    {
        satisfiedPatrolActive = true;
        satisfiedPatrolOrigin = transform.position;
        satisfiedPatrolDirection = Random.value < 0.5f ? -1 : 1;
    }

    protected void TickSatisfiedPatrol()
    {
        isChasing = true;

        Vector2 position = transform.position;
        float minX = satisfiedPatrolOrigin.x - satisfiedPatrolDistance;
        float maxX = satisfiedPatrolOrigin.x + satisfiedPatrolDistance;
        float speed = GetSatisfiedPatrolSpeed();
        float nextX = position.x + satisfiedPatrolDirection * speed * Time.fixedDeltaTime;

        if (nextX <= minX)
        {
            nextX = minX;
            satisfiedPatrolDirection = 1;
        }
        else if (nextX >= maxX)
        {
            nextX = maxX;
            satisfiedPatrolDirection = -1;
        }

        Vector2 nextPosition = new(nextX, position.y);

        if (rb != null)
            rb.MovePosition(nextPosition);
        else
            transform.position = nextPosition;
    }

    protected virtual float GetSatisfiedPatrolSpeed()
    {
        return GetChaseSpeed() * satisfiedPatrolSpeedMultiplier;
    }

    protected bool CheckGrounded()
    {
        if (groundCheck == null)
            return rb == null || Mathf.Abs(rb.linearVelocity.y) < 0.01f;

        return Physics2D.OverlapCircle(groundCheck.position, groundCheckRadius, groundLayers);
    }

    protected virtual void ApplyFacing()
    {
        if (!isChasing)
            return;

        float horizontalDelta = GetHorizontalFacingDelta();
        if (Mathf.Abs(horizontalDelta) < 0.01f)
            return;

        Vector3 scale = transform.localScale;
        scale.x = Mathf.Abs(scale.x) * GetFacingScaleForDirection(horizontalDelta);
        transform.localScale = scale;
    }

    protected float GetHorizontalFacingDelta()
    {
        if (currentState == EnemyState.Satisfied && satisfiedPatrolActive)
            return satisfiedPatrolDirection;

        if (playerTransform == null)
            return 0f;

        return playerTransform.position.x - transform.position.x;
    }

    protected virtual float GetFacingScaleForDirection(float horizontalDelta)
    {
        // Default sprites face left; flip when the target is to the right.
        return horizontalDelta > 0f ? -1f : 1f;
    }

#if UNITY_EDITOR
    protected void DrawGroundCheckGizmo()
    {
        if (groundCheck == null)
            return;

        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(groundCheck.position, groundCheckRadius);
    }
#endif
}
