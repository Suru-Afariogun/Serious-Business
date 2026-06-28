using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class EndGameTrigger : MonoBehaviour
{
    [SerializeField] PlatformerSlideBar endGameBar;

    bool hasTriggered;

    void Awake()
    {
        Collider2D collider = GetComponent<Collider2D>();
        collider.isTrigger = true;

        if (endGameBar == null)
        {
            PlatformerSlideBar[] bars = FindObjectsByType<PlatformerSlideBar>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (PlatformerSlideBar bar in bars)
            {
                if (bar != null && bar.Kind == PlatformerSlideBar.BarKind.EndGame)
                {
                    endGameBar = bar;
                    break;
                }
            }
        }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (hasTriggered || !other.CompareTag("Player"))
            return;

        if (PlatformerSession.IsTransitioning ||
            PlatformerSceneIntro.IsBlockingGameplay ||
            PlatformerSlideBar.IsBlockingGameplay)
        {
            return;
        }

        hasTriggered = true;
        endGameBar?.Show();
    }
}
