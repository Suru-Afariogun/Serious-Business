using UnityEngine;

public class AppleGalEnemy : ParameterAnimatedEnemy
{
    static readonly int IsSatisfiedId = Animator.StringToHash("IsSatisfied");

    [Header("Apple Gal")]
    [SerializeField] Transform firePoint;
    [SerializeField] WahProjectile wahProjectilePrefab;
    [SerializeField] float projectileCooldown = 0.75f;
    [SerializeField] float jumpDetectionRadius = 8f;
    [SerializeField] float wahPullDistance = 2f;
    [SerializeField] float wahStunDuration = 0.35f;
    [SerializeField] float firePointForwardOffset = 1.1f;

    float nextFireTime;
    bool showBananaSatisfiedAnimation;

    protected override void Awake()
    {
        enemyType = EnemyType.AppleGal;
        if (string.IsNullOrWhiteSpace(enemyTypeId))
            enemyTypeId = "Apple Gal";

        if (firePoint == null)
        {
            Transform firePointTransform = transform.Find("Fire Point");
            if (firePointTransform != null)
                firePoint = firePointTransform;
        }

        base.Awake();
    }

    protected override void FixedUpdate()
    {
        base.FixedUpdate();
        TickWahProjectileBehavior();
    }

    protected override void OnStateChanged(EnemyState newState)
    {
        RefreshBananaSatisfiedAnimation();
    }

    protected override void RefreshTypeBehavior()
    {
        RefreshBananaSatisfiedAnimation();
    }

    void TickWahProjectileBehavior()
    {
        if (currentState != EnemyState.Unsatisfied || !IsInPlatformerScene() ||
            PlatformerSession.IsTransitioning || PlatformerSceneIntro.IsBlockingGameplay ||
            PlatformerSlideBar.IsBlockingGameplay)
            return;

        if (Time.time < nextFireTime)
            return;

        PlatformerPlayer player = FindPlayer();
        if (player == null)
            return;

        float distance = Vector2.Distance(transform.position, player.transform.position);
        if (distance > jumpDetectionRadius)
            return;

        if (!player.IsJumpingAwayFrom(transform))
            return;

        FireWahProjectile(player.transform);
        nextFireTime = Time.time + projectileCooldown;
    }

    void RefreshBananaSatisfiedAnimation()
    {
        showBananaSatisfiedAnimation =
            currentState == EnemyState.Satisfied &&
            PlatformerSession.Instance.TryGetSatisfyingSoldItem(StableId, out Inventory.ItemType soldItem) &&
            soldItem == Inventory.ItemType.BananaPhone;
    }

    protected override bool ShouldUseSatisfiedPatrol()
    {
        if (!PlatformerSession.Instance.ShouldUseSatisfiedPatrol(StableId))
            return false;

        if (PlatformerSession.Instance.TryGetSatisfyingSoldItem(StableId, out Inventory.ItemType soldItem) &&
            soldItem == Inventory.ItemType.BananaPhone)
        {
            return false;
        }

        return true;
    }

    protected override void UpdateAnimatorParameters()
    {
        base.UpdateAnimatorParameters();

        if (animator == null)
            return;

        animator.SetBool(IsSatisfiedId, showBananaSatisfiedAnimation);
    }

    void FireWahProjectile(Transform playerTarget)
    {
        if (wahProjectilePrefab == null)
            return;

        Vector2 toPlayer = ((Vector2)playerTarget.position - (Vector2)transform.position).normalized;
        if (toPlayer.sqrMagnitude <= 0.0001f)
            toPlayer = Vector2.right;

        Vector3 spawnPosition = firePoint != null
            ? firePoint.position + (Vector3)toPlayer * firePointForwardOffset
            : transform.position + (Vector3)toPlayer * firePointForwardOffset;

        float angle = Mathf.Atan2(toPlayer.y, toPlayer.x) * Mathf.Rad2Deg;
        Quaternion spawnRotation = Quaternion.Euler(0f, 0f, angle);

        WahProjectile projectile = Instantiate(wahProjectilePrefab, spawnPosition, spawnRotation);
        projectile.Initialize(playerTarget, this, wahPullDistance, wahStunDuration);
    }

#if UNITY_EDITOR
    void OnDrawGizmosSelected()
    {
        DrawGroundCheckGizmo();

        Gizmos.color = Color.magenta;
        Gizmos.DrawWireSphere(transform.position, jumpDetectionRadius);
    }
#endif
}
