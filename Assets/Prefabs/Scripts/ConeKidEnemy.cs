using UnityEngine;

public class ConeKidEnemy : ParameterAnimatedEnemy
{
    [Header("Cone Kid")]
    [SerializeField] GameObject conePrefab;
    [SerializeField] GameObject managedCone;
    [SerializeField] Vector3 coneSpawnOffset = new(21.95f, 2.52f, 0f);
    [SerializeField] Vector3 coneSpawnEulerAngles = new(0f, 0f, 16.167f);

    bool spawnedManagedCone;

    protected override void Awake()
    {
        enemyType = EnemyType.ConeKid;
        if (string.IsNullOrWhiteSpace(enemyTypeId))
            enemyTypeId = "Cone Kid";

        base.Awake();
    }

    protected override void Start()
    {
        base.Start();
        EnsureManagedCone();
        UpdateConeVisibility(currentState);
    }

    protected override float GetFacingScaleForDirection(float horizontalDelta)
    {
        // Cone Kid sprites face right; flip when the target is to the left.
        return horizontalDelta > 0f ? 1f : -1f;
    }

    protected override void OnStateChanged(EnemyState newState)
    {
        base.OnStateChanged(newState);
        UpdateConeVisibility(newState);
    }

    protected override void RefreshTypeBehavior()
    {
        base.RefreshTypeBehavior();
        UpdateConeVisibility(currentState);
    }

    void OnDestroy()
    {
        if (!spawnedManagedCone || managedCone == null)
            return;

        if (Application.isPlaying)
            Destroy(managedCone);
    }

    void EnsureManagedCone()
    {
        if (managedCone != null)
        {
            DetachConeToWorld();
            return;
        }

        if (currentState != EnemyState.Unsatisfied)
            return;

        Transform existingCone = transform.Find("Cone");
        if (existingCone != null)
        {
            managedCone = existingCone.gameObject;
            DetachConeToWorld();
            return;
        }

        if (conePrefab == null)
            return;

        Vector3 spawnPosition = transform.position + coneSpawnOffset;
        Quaternion spawnRotation = Quaternion.Euler(coneSpawnEulerAngles);
        managedCone = Instantiate(conePrefab, spawnPosition, spawnRotation);
        managedCone.name = "Cone";
        spawnedManagedCone = true;
    }

    void DetachConeToWorld()
    {
        if (managedCone == null)
            return;

        managedCone.transform.SetParent(null, true);
    }

    void UpdateConeVisibility(EnemyState state)
    {
        if (managedCone == null)
            return;

        managedCone.SetActive(state == EnemyState.Unsatisfied);
    }

#if UNITY_EDITOR
    void OnDrawGizmosSelected()
    {
        DrawGroundCheckGizmo();

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position + coneSpawnOffset, 0.35f);
    }
#endif
}
