using UnityEngine;

public class RPGEnemy : MonoBehaviour
{
    [Header("Identity")]
    [SerializeField] string instanceId;
    [SerializeField] string enemyTypeId;
    [SerializeField] EnemyType enemyType;

    public string InstanceId => instanceId;
    public string EnemyTypeId => enemyTypeId;
    public EnemyType Type => enemyType;

    void Awake()
    {
        ApplyEncounterContext();
        EnsureStats();
        EnsurePresentation();
    }

    void EnsurePresentation()
    {
        if (TryGetComponent(out RPGSpritePresentation _))
            return;

        SpriteRenderer bodyRenderer = GetComponent<SpriteRenderer>();
        if (bodyRenderer == null)
            bodyRenderer = GetComponentInChildren<SpriteRenderer>();

        if (bodyRenderer == null)
            return;

        RPGSpritePresentation presentation = gameObject.AddComponent<RPGSpritePresentation>();
        presentation.ApplyEnemyDefaults(bodyRenderer);
    }

    void EnsureStats()
    {
        if (!TryGetComponent(out RPGEnemyStats _))
            gameObject.AddComponent<RPGEnemyStats>();
    }

    void ApplyEncounterContext()
    {
        PlatformerSession.EncounterContext encounter = PlatformerSession.Instance.CurrentEncounter;
        if (encounter == null)
            return;

        instanceId = encounter.EnemyInstanceId;
        enemyTypeId = encounter.EnemyTypeId;
        enemyType = ResolveEnemyType(enemyTypeId);
    }

    static EnemyType ResolveEnemyType(string typeId)
    {
        if (string.Equals(typeId, "Cone Kid", System.StringComparison.OrdinalIgnoreCase))
            return EnemyType.ConeKid;

        if (string.Equals(typeId, "Apple Gal", System.StringComparison.OrdinalIgnoreCase))
            return EnemyType.AppleGal;

        if (string.Equals(typeId, "Place Holder Dude", System.StringComparison.OrdinalIgnoreCase))
            return EnemyType.PlaceHolderDude;

        return EnemyType.PlaceHolderDude;
    }

    public void CompleteSatisfied()
    {
        PlatformerSession.Instance.CompleteEncounterSatisfied();
    }

    public void CompleteDistracted()
    {
        PlatformerSession.Instance.CompleteEncounterDistracted();
    }
}
