using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class PlatformerPlayer : MonoBehaviour
{
    [Header("Hit Reaction")]
    [SerializeField] float defaultStunDuration = 0.3f;
    [SerializeField] float defaultPushBackSpaces = 1f;
    [SerializeField] float spaceSize = 1f;

    Rigidbody2D rb;
    Vector2 lastMoveDirection = Vector2.right;
    float stunTimer;

    public Vector2 LastMoveDirection => lastMoveDirection;
    public bool IsStunned => stunTimer > 0f;

    public bool IsJumping => rb != null && rb.linearVelocity.y > 0.15f;

    public bool IsAirborne => rb != null && Mathf.Abs(rb.linearVelocity.y) > 0.05f;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    void Start()
    {
        Enemy.NotifyPlayerSpawned();
    }

    void FixedUpdate()
    {
        if (stunTimer > 0f)
        {
            stunTimer -= Time.fixedDeltaTime;
            if (rb != null)
                rb.linearVelocity = Vector2.zero;
            return;
        }

        if (rb == null)
            return;

        Vector2 velocity = rb.linearVelocity;
        if (velocity.sqrMagnitude > 0.04f)
            lastMoveDirection = velocity.normalized;
    }

    public bool IsJumpingAwayFrom(Transform threat)
    {
        if (threat == null || rb == null)
            return false;

        if (!IsAirborne)
            return false;

        Vector2 awayFromThreat = (Vector2)transform.position - (Vector2)threat.position;
        if (awayFromThreat.sqrMagnitude <= 0.001f)
            return false;

        awayFromThreat.Normalize();

        if (Vector2.Dot(rb.linearVelocity, awayFromThreat) > 0f)
            return true;

        return Vector2.Dot(lastMoveDirection, awayFromThreat) > 0.1f;
    }

    public void ApplyHit()
    {
        ApplyHit(defaultStunDuration, defaultPushBackSpaces);
    }

    public void ApplyHit(float stunDuration, float pushBackSpaces)
    {
        if (IsStunned)
            return;

        Vector2 pushDirection = -lastMoveDirection;
        if (pushDirection.sqrMagnitude <= 0.001f)
            pushDirection = Vector2.left;

        pushDirection.Normalize();
        ApplyPositionOffset(pushDirection * pushBackSpaces * spaceSize);
        StartStun(stunDuration);
    }

    public void ApplyConeHit(float spaces, float spaceSizeOverride, float stunDuration)
    {
        if (IsStunned)
            return;

        Vector2 pushDirection = -lastMoveDirection;
        if (pushDirection.sqrMagnitude <= 0.001f)
            pushDirection = Vector2.left;

        pushDirection.Normalize();
        ApplyPositionOffset(pushDirection * spaces * spaceSizeOverride);
        StartStun(stunDuration);
    }

    public void ApplyWahHit(Vector2 pullTarget, float pullDistance, float stunDuration)
    {
        if (IsStunned)
            return;

        Vector2 toAppleGal = ((Vector2)pullTarget - (Vector2)transform.position).normalized;
        if (toAppleGal.sqrMagnitude <= 0.001f)
            toAppleGal = -lastMoveDirection;

        ApplyPositionOffset(toAppleGal * pullDistance);
        StartStun(stunDuration);
    }

    void ApplyPositionOffset(Vector2 offset)
    {
        if (rb != null)
            rb.MovePosition(rb.position + offset);
        else
            transform.position += (Vector3)offset;
    }

    void StartStun(float duration)
    {
        stunTimer = Mathf.Max(stunTimer, duration);

        if (rb != null)
            rb.linearVelocity = Vector2.zero;
    }
}
