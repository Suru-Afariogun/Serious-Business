using UnityEngine;

public class PlaceHolderDudeEnemy : ParameterAnimatedEnemy
{
    [Header("Place Holder Dude")]
    [SerializeField] float chaseSpeedMultiplier = 1.25f;

    protected override void Awake()
    {
        enemyType = EnemyType.PlaceHolderDude;
        if (string.IsNullOrWhiteSpace(enemyTypeId))
            enemyTypeId = "Place Holder Dude";

        base.Awake();
    }

    protected override float GetChaseSpeed()
    {
        return chaseSpeed * chaseSpeedMultiplier;
    }

    protected override bool ShouldUseSatisfiedPatrol()
    {
        return currentState == EnemyState.Satisfied;
    }

#if UNITY_EDITOR
    void OnDrawGizmosSelected()
    {
        DrawGroundCheckGizmo();
    }
#endif
}
