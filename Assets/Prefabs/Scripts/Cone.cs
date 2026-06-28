using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class Cone : MonoBehaviour
{
    [SerializeField] float pushBackSpaces = 3f;
    [SerializeField] float spaceSize = 1f;
    [SerializeField] float stunDuration = 0.5f;

    void Awake()
    {
        Collider2D collider2D = GetComponent<Collider2D>();
        collider2D.isTrigger = true;
        Enemy.RegisterHazard(this);
    }

    void OnDestroy()
    {
        Enemy.UnregisterHazard(this);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player"))
            return;

        PlatformerPlayer player = other.GetComponent<PlatformerPlayer>();
        if (player == null)
            return;

        player.ApplyConeHit(pushBackSpaces, spaceSize, stunDuration);
    }
}
