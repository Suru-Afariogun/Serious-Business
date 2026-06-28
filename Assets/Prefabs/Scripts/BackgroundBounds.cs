using UnityEngine;

public class BackgroundBounds : MonoBehaviour
{
    public static BackgroundBounds Instance { get; private set; }

    [Tooltip("Sprite renderers that define the level edges. If empty, all child SpriteRenderers are used.")]
    [SerializeField] SpriteRenderer[] backgroundSprites;

    Bounds levelBounds;
    bool hasBounds;

    public bool HasBounds => hasBounds;
    public Bounds LevelBounds => levelBounds;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }

        Instance = this;
        RecalculateBounds();
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    public void RecalculateBounds()
    {
        hasBounds = false;

        SpriteRenderer[] sprites = backgroundSprites;
        if (sprites == null || sprites.Length == 0)
            sprites = GetComponentsInChildren<SpriteRenderer>();

        foreach (SpriteRenderer spriteRenderer in sprites)
        {
            if (spriteRenderer == null)
                continue;

            if (!hasBounds)
            {
                levelBounds = spriteRenderer.bounds;
                hasBounds = true;
            }
            else
            {
                levelBounds.Encapsulate(spriteRenderer.bounds);
            }
        }
    }

    public static bool TryGetBounds(out Bounds bounds)
    {
        if (GameEdge.TryGetBounds(out bounds))
            return true;

        return TryGetBackgroundBounds(out bounds);
    }

    public static bool TryGetBackgroundBounds(out Bounds bounds)
    {
        if (Instance != null && Instance.hasBounds)
        {
            bounds = Instance.levelBounds;
            return true;
        }

        bounds = default;
        return false;
    }

    public static Vector3 ClampCameraToBounds(Vector3 cameraPosition, UnityEngine.Camera cameraComponent, Bounds bounds)
    {
        if (cameraComponent == null || !cameraComponent.orthographic)
            return cameraPosition;

        float halfHeight = cameraComponent.orthographicSize;
        float halfWidth = halfHeight * cameraComponent.aspect;

        float minX = bounds.min.x + halfWidth;
        float maxX = bounds.max.x - halfWidth;
        float minY = bounds.min.y + halfHeight;
        float maxY = bounds.max.y - halfHeight;

        if (minX > maxX)
            cameraPosition.x = bounds.center.x;
        else
            cameraPosition.x = Mathf.Clamp(cameraPosition.x, minX, maxX);

        if (minY > maxY)
            cameraPosition.y = bounds.center.y;
        else
            cameraPosition.y = Mathf.Clamp(cameraPosition.y, minY, maxY);

        return cameraPosition;
    }

    public static Vector3 ClampCameraPosition(Vector3 cameraPosition, UnityEngine.Camera cameraComponent)
    {
        if (TryGetBounds(out Bounds bounds))
            return ClampCameraToBounds(cameraPosition, cameraComponent, bounds);

        return cameraPosition;
    }

    public static Vector2 ClampPositionToCamera(Vector2 worldPosition, UnityEngine.Camera cameraComponent, Vector2 margin)
    {
        return GameEdge.ClampPositionToCamera(worldPosition, cameraComponent, margin);
    }

#if UNITY_EDITOR
    void OnDrawGizmosSelected()
    {
        if (!Application.isPlaying)
            RecalculateBounds();

        if (!hasBounds)
            return;

        Gizmos.color = Color.cyan;
        Gizmos.DrawWireCube(levelBounds.center, levelBounds.size);
    }
#endif
}
