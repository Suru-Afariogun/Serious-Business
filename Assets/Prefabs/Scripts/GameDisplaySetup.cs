using UnityEngine;

[DefaultExecutionOrder(-610)]
public class GameDisplaySetup : MonoBehaviour
{
    [SerializeField] Vector2 referenceResolution = new(1920f, 1080f);
    [SerializeField] bool lockAspectRatio = true;
    [SerializeField] [Range(0f, 1f)] float matchWidthOrHeight = 0.5f;

    void Awake()
    {
        EnsureDisplayAspect();
    }

    void EnsureDisplayAspect()
    {
        if (GameDisplayAspect.Instance != null)
            return;

        var displayObject = new GameObject("Game Display");
        GameDisplayAspect displayAspect = displayObject.AddComponent<GameDisplayAspect>();
        displayAspect.Configure(referenceResolution, lockAspectRatio, matchWidthOrHeight);
    }
}
