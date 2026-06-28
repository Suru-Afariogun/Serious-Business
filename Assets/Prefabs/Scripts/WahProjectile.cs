using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class WahProjectile : MonoBehaviour
{
    [SerializeField] float speed = 7f;
    [SerializeField] float lifetime = 4f;

    Transform playerTarget;
    AppleGalEnemy owner;
    float pullDistance;
    float stunDuration;
    float expireTime;
    Rigidbody2D rb;
    Collider2D projectileCollider;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        projectileCollider = GetComponent<Collider2D>();

        if (projectileCollider != null)
            projectileCollider.isTrigger = true;

        if (rb != null)
        {
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.gravityScale = 0f;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        }

        Enemy.RegisterHazard(this);
    }

    void OnDestroy()
    {
        Enemy.UnregisterHazard(this);
    }

    public void Initialize(Transform target, AppleGalEnemy appleGalOwner, float pullDistanceAmount, float stunDurationAmount)
    {
        playerTarget = target;
        owner = appleGalOwner;
        pullDistance = pullDistanceAmount;
        stunDuration = stunDurationAmount;
        expireTime = Time.time + lifetime;

        if (projectileCollider != null)
            projectileCollider.isTrigger = true;
    }

    void Update()
    {
        if (Time.time >= expireTime)
        {
            Destroy(gameObject);
            return;
        }

        if (playerTarget == null)
        {
            Destroy(gameObject);
            return;
        }

        Vector2 direction = ((Vector2)playerTarget.position - (Vector2)transform.position).normalized;
        if (direction.sqrMagnitude <= 0.0001f)
            return;

        Vector2 nextPosition = (Vector2)transform.position + direction * (speed * Time.deltaTime);

        if (rb != null)
            rb.MovePosition(nextPosition);
        else
            transform.position = nextPosition;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player"))
            return;

        PlatformerPlayer player = other.GetComponent<PlatformerPlayer>();
        if (player == null || owner == null)
        {
            Destroy(gameObject);
            return;
        }

        player.ApplyWahHit(owner.transform.position, pullDistance, stunDuration);
        Destroy(gameObject);
    }
}
