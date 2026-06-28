using UnityEngine;

[DefaultExecutionOrder(100)]
public class Background : MonoBehaviour
{
    [Header("Layer")]
    [Tooltip("Lower numbers move faster. Higher numbers move slower.")]
    [SerializeField] int layerOrder;

    [Tooltip("If enabled, uses this SpriteRenderer's sorting order as the layer value.")]
    [SerializeField] bool useSpriteSortingOrder = true;

    [Header("Parallax")]
    [SerializeField] Transform cameraTransform;
    [SerializeField] float factorPerLayer = 0.08f;
    [SerializeField] float minimumParallaxFactor = 0.05f;

    float parallaxFactor;
    Vector3 startPosition;
    Vector3 startCameraPosition;
    bool hasCachedStartPositions;

    void Awake()
    {
        if (cameraTransform == null && UnityEngine.Camera.main != null)
            cameraTransform = UnityEngine.Camera.main.transform;

        if (useSpriteSortingOrder)
        {
            SpriteRenderer spriteRenderer = GetComponent<SpriteRenderer>();
            if (spriteRenderer != null)
                layerOrder = spriteRenderer.sortingOrder;
        }

        parallaxFactor = CalculateParallaxFactor(layerOrder);
    }

    void Start()
    {
        CacheStartPositions();
    }

    void LateUpdate()
    {
        if (cameraTransform == null)
        {
            if (UnityEngine.Camera.main != null)
                cameraTransform = UnityEngine.Camera.main.transform;

            if (cameraTransform == null)
                return;

            CacheStartPositions();
        }

        if (!hasCachedStartPositions)
            CacheStartPositions();

        Vector3 cameraDelta = cameraTransform.position - startCameraPosition;
        Vector3 targetPosition = startPosition;
        targetPosition.x += cameraDelta.x * parallaxFactor;
        transform.position = targetPosition;
    }

    void CacheStartPositions()
    {
        startPosition = transform.position;

        if (cameraTransform != null)
            startCameraPosition = cameraTransform.position;

        hasCachedStartPositions = cameraTransform != null;
    }

    float CalculateParallaxFactor(int order)
    {
        float factor = 1f - (order * factorPerLayer);
        return Mathf.Clamp(factor, minimumParallaxFactor, 1f);
    }

#if UNITY_EDITOR
    void OnValidate()
    {
        if (useSpriteSortingOrder)
        {
            SpriteRenderer spriteRenderer = GetComponent<SpriteRenderer>();
            if (spriteRenderer != null)
                layerOrder = spriteRenderer.sortingOrder;
        }

        parallaxFactor = CalculateParallaxFactor(layerOrder);
    }
#endif
}
