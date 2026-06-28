using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public enum EnemyType
{
    ConeKid,
    AppleGal,
    PlaceHolderDude
}

[RequireComponent(typeof(Collider2D))]
public abstract class Enemy : MonoBehaviour
{
    static readonly List<Enemy> registeredEnemies = new();
    static readonly List<MonoBehaviour> registeredHazards = new();
    static int nextStableEnemyId;
    static GameObject cachedPlayer;

    [SerializeField] int stableId;

    public enum EnemyState
    {
        Unsatisfied,
        Satisfied,
        Distracted
    }

    [Header("Identity")]
    [SerializeField] protected EnemyType enemyType;
    [SerializeField] protected string enemyTypeId;
    [SerializeField] protected string instanceId;

    [Header("RPG")]
    [SerializeField] protected GameObject rpgEnemyPrefab;

    [Header("Platformer Behavior")]
    [SerializeField] protected string platformerSceneName = "platforming mode";
    [SerializeField] protected float chaseRadius = 6f;
    [SerializeField] protected float chaseSpeed = 3f;

    [Header("Animation")]
    [SerializeField] protected Animator animator;
    [SerializeField] protected string runStateName = "Run";
    [SerializeField] protected string idleStateName = "Idle";
    [SerializeField] protected string satisfiedStateName = "Satisfied";

    [Header("State")]
    [SerializeField] protected EnemyState currentState = EnemyState.Unsatisfied;

    [Header("Interaction")]
    [SerializeField] protected Collider2D encounterTrigger;

    protected Collider2D interactionCollider;
    protected Rigidbody2D rb;
    protected Transform playerTransform;
    protected bool isChasing;
    Collider2D[] solidColliders;

    public EnemyType Type => enemyType;
    public string EnemyTypeId => enemyTypeId;
    public string InstanceId => instanceId;
    public int StableId => stableId;
    public GameObject RpgEnemyPrefab => rpgEnemyPrefab;
    public EnemyState CurrentState => currentState;
    public bool CanInteract => currentState == EnemyState.Unsatisfied && IsInPlatformerScene();

    protected virtual void Awake()
    {
        interactionCollider = GetComponent<Collider2D>();
        rb = GetComponent<Rigidbody2D>();

        if (encounterTrigger == null)
            encounterTrigger = FindEncounterTrigger();

        if (animator == null)
            animator = GetComponent<Animator>();

        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        AssignStableId();
        EnsureInstanceId();
        CacheSolidColliders();
        ApplyInteractionSettings();
        ApplyPlayerPhaseThrough();
    }

    protected virtual void Start()
    {
        RegisterEnemyPhaseThrough();

        if (PlatformerSession.Instance.TryGetSavedState(StableId, out EnemyState savedState))
            SetState(savedState);
        else
            RefreshTypeBehavior();

        StartCoroutine(EnsurePlayerPhaseThroughApplied());
    }

    void OnEnable()
    {
        if (!Application.isPlaying)
            return;

        ApplyPlayerPhaseThrough();
    }

    void OnDestroy()
    {
        registeredEnemies.Remove(this);
    }

    public static void NotifyPlayerSpawned()
    {
        cachedPlayer = GameObject.FindGameObjectWithTag("Player");
        RefreshAllPlayerPhaseThrough();
    }

    public static void RefreshAllPlayerPhaseThrough()
    {
        foreach (Enemy enemy in registeredEnemies)
        {
            if (enemy != null)
                enemy.ApplyPlayerPhaseThrough();
        }
    }

    public static void ResetStaticStateForNewRun()
    {
        nextStableEnemyId = 0;
        cachedPlayer = null;
        registeredEnemies.RemoveAll(enemy => enemy == null);
    }

    protected virtual void FixedUpdate()
    {
        isChasing = false;

        if (!ShouldChase())
        {
            UpdateMovementAnimation(false);
            return;
        }

        if (playerTransform == null)
            playerTransform = FindPlayerTransform();

        if (playerTransform == null)
        {
            UpdateMovementAnimation(false);
            return;
        }

        Vector2 toPlayer = (Vector2)playerTransform.position - (Vector2)transform.position;
        if (toPlayer.sqrMagnitude > chaseRadius * chaseRadius)
        {
            UpdateMovementAnimation(false);
            return;
        }

        isChasing = true;
        Vector2 direction = toPlayer.normalized;
        float speed = GetChaseSpeed();
        Vector2 nextPosition = (Vector2)transform.position + direction * (speed * Time.fixedDeltaTime);

        if (rb != null)
            rb.MovePosition(nextPosition);
        else
            transform.position = nextPosition;

        UpdateMovementAnimation(true);
        TickTypeBehavior();
    }

    protected virtual void OnTriggerEnter2D(Collider2D other)
    {
        if (!CanInteract || !other.CompareTag("Player"))
            return;

        if (PlatformerSession.IsTransitioning || PlatformerSceneIntro.IsBlockingGameplay ||
            PlatformerSlideBar.IsBlockingGameplay)
            return;

        PlatformerSession.Instance.BeginEncounter(this);
    }

    public void SetState(EnemyState newState)
    {
        if (currentState == newState)
            return;

        currentState = newState;
        ApplyInteractionSettings();
        ApplyPlayerPhaseThrough();
        OnStateChanged(newState);
        RefreshTypeBehavior();
        UpdateStateAnimation(newState);

        if (isActiveAndEnabled)
            StartCoroutine(ReapplyPlayerPhaseThroughNextFrame());
    }

    IEnumerator ReapplyPlayerPhaseThroughNextFrame()
    {
        yield return null;
        ApplyPlayerPhaseThrough();
    }

    protected virtual float GetChaseSpeed()
    {
        return chaseSpeed;
    }

    protected virtual void TickTypeBehavior()
    {
    }

    protected virtual void OnStateChanged(EnemyState newState)
    {
    }

    protected virtual void RefreshTypeBehavior()
    {
    }

    protected virtual bool UsesSatisfiedAnimation()
    {
        return false;
    }

    protected void ApplyInteractionSettings()
    {
        if (encounterTrigger == null)
            return;

        encounterTrigger.enabled = currentState == EnemyState.Unsatisfied;
    }

    void CacheSolidColliders()
    {
        Collider2D[] colliders = GetComponentsInChildren<Collider2D>(true);
        int solidCount = 0;

        foreach (Collider2D collider2D in colliders)
        {
            if (collider2D != null && !collider2D.isTrigger)
                solidCount++;
        }

        if (solidCount == 0)
        {
            solidColliders = System.Array.Empty<Collider2D>();
            return;
        }

        solidColliders = new Collider2D[solidCount];
        int index = 0;

        foreach (Collider2D collider2D in colliders)
        {
            if (collider2D != null && !collider2D.isTrigger)
                solidColliders[index++] = collider2D;
        }
    }

    public void ApplyPlayerPhaseThrough()
    {
        if (solidColliders == null || solidColliders.Length == 0)
            CacheSolidColliders();

        Collider2D[] playerColliders = GetPlayerColliders();
        if (playerColliders.Length == 0)
            return;

        foreach (Collider2D enemyCollider in solidColliders)
        {
            if (enemyCollider == null)
                continue;

            foreach (Collider2D playerCollider in playerColliders)
            {
                if (playerCollider != null)
                    Physics2D.IgnoreCollision(enemyCollider, playerCollider, true);
            }
        }
    }

    void RegisterEnemyPhaseThrough()
    {
        CacheSolidColliders();

        foreach (Enemy other in registeredEnemies)
        {
            if (other == null || other == this)
                continue;

            ApplyEnemyPhaseThroughBetween(this, other, true);
        }

        if (!registeredEnemies.Contains(this))
            registeredEnemies.Add(this);

        foreach (MonoBehaviour hazard in registeredHazards)
        {
            if (hazard != null)
                ApplyPhaseThroughWithHazard(hazard);
        }
    }

    public static void RegisterHazard(MonoBehaviour hazard)
    {
        if (hazard == null || registeredHazards.Contains(hazard))
            return;

        registeredHazards.Add(hazard);

        foreach (Enemy enemy in registeredEnemies)
        {
            if (enemy != null)
                enemy.ApplyPhaseThroughWithHazard(hazard);
        }
    }

    public static void UnregisterHazard(MonoBehaviour hazard)
    {
        registeredHazards.Remove(hazard);
    }

    void ApplyPhaseThroughWithHazard(MonoBehaviour hazard)
    {
        if (hazard == null)
            return;

        CacheSolidColliders();

        Collider2D[] hazardColliders = hazard.GetComponentsInChildren<Collider2D>();
        foreach (Collider2D enemyCollider in solidColliders)
        {
            if (enemyCollider == null)
                continue;

            foreach (Collider2D hazardCollider in hazardColliders)
            {
                if (hazardCollider != null)
                    Physics2D.IgnoreCollision(enemyCollider, hazardCollider, true);
            }
        }
    }

    static void ApplyEnemyPhaseThroughBetween(Enemy a, Enemy b, bool ignore)
    {
        if (a.solidColliders == null || a.solidColliders.Length == 0)
            a.CacheSolidColliders();

        if (b.solidColliders == null || b.solidColliders.Length == 0)
            b.CacheSolidColliders();

        foreach (Collider2D aCollider in a.solidColliders)
        {
            if (aCollider == null)
                continue;

            foreach (Collider2D bCollider in b.solidColliders)
            {
                if (bCollider != null)
                    Physics2D.IgnoreCollision(aCollider, bCollider, ignore);
            }
        }
    }

    IEnumerator EnsurePlayerPhaseThroughApplied()
    {
        for (int i = 0; i < 60; i++)
        {
            ApplyPlayerPhaseThrough();

            if (GetPlayerColliders().Length > 0)
                yield break;

            yield return null;
        }
    }

    static Collider2D[] GetPlayerColliders()
    {
        if (cachedPlayer == null)
            cachedPlayer = GameObject.FindGameObjectWithTag("Player");

        if (cachedPlayer == null)
            return System.Array.Empty<Collider2D>();

        return cachedPlayer.GetComponentsInChildren<Collider2D>(true);
    }

    void AssignStableId()
    {
        if (stableId != 0)
            return;

        stableId = ++nextStableEnemyId;
    }

    protected void EnsureInstanceId()
    {
        if (!string.IsNullOrWhiteSpace(instanceId))
            return;

        string hierarchyPath = BuildHierarchyPath(transform);
        instanceId = string.IsNullOrWhiteSpace(enemyTypeId)
            ? hierarchyPath
            : $"{enemyTypeId}::{hierarchyPath}";
    }

    static string BuildHierarchyPath(Transform target)
    {
        string path = target.name;
        Transform current = target.parent;

        while (current != null)
        {
            path = $"{current.name}/{path}";
            current = current.parent;
        }

        return path;
    }

    Collider2D FindEncounterTrigger()
    {
        Collider2D[] colliders = GetComponents<Collider2D>();
        foreach (Collider2D collider2D in colliders)
        {
            if (collider2D != null && collider2D.isTrigger)
                return collider2D;
        }

        if (interactionCollider != null && interactionCollider.isTrigger)
            return interactionCollider;

        return interactionCollider;
    }

    protected bool ShouldChase()
    {
        return currentState == EnemyState.Unsatisfied &&
               IsInPlatformerScene() &&
               !PlatformerSession.IsTransitioning &&
               !PlatformerSceneIntro.IsBlockingGameplay &&
               !PlatformerSlideBar.IsBlockingGameplay;
    }

    protected bool IsInPlatformerScene()
    {
        return string.Equals(
            SceneManager.GetActiveScene().name,
            platformerSceneName,
            System.StringComparison.OrdinalIgnoreCase);
    }

    protected virtual void UpdateMovementAnimation(bool moving)
    {
        if (currentState != EnemyState.Unsatisfied)
            return;

        PlayAnimationState(moving ? runStateName : idleStateName);
    }

    protected virtual void UpdateStateAnimation(EnemyState state)
    {
        if (state == EnemyState.Satisfied && UsesSatisfiedAnimation())
        {
            PlayAnimationState(satisfiedStateName);
            return;
        }

        if (state != EnemyState.Unsatisfied)
            PlayAnimationState(idleStateName);
    }

    protected void PlayAnimationState(string stateName)
    {
        if (animator == null || string.IsNullOrWhiteSpace(stateName))
            return;

        animator.Play(stateName, 0, 0f);
    }


#if UNITY_EDITOR
    protected virtual void OnValidate()
    {
        ApplyInteractionSettings();
    }
#endif

    protected static Transform FindPlayerTransform()
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        return player != null ? player.transform : null;
    }

    protected PlatformerPlayer FindPlayer()
    {
        if (playerTransform == null)
            playerTransform = FindPlayerTransform();

        return playerTransform != null ? playerTransform.GetComponent<PlatformerPlayer>() : null;
    }
}
