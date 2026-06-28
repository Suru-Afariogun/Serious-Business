using UnityEngine;
using UnityEngine.SceneManagement;

public class CameraFollow : MonoBehaviour
{
    [Header("Scenes")]
    [SerializeField] string platformerSceneName = "platforming mode";
    [SerializeField] string rpgSceneName = "rpg mode";

    [Header("Targets")]
    [Tooltip("Optional. If empty in platformer mode, the script looks for a GameObject tagged Player.")]
    [SerializeField] Transform platformerTarget;

    [Tooltip("The Camera Target object used in RPG mode.")]
    [SerializeField] Transform rpgTarget;

    [Header("Follow")]
    [SerializeField] Vector3 offset = new(0f, 0f, -10f);
    [SerializeField] float smoothTime = 0.15f;
    [SerializeField] bool followX = true;
    [SerializeField] bool followY = true;

    [Header("Platformer Bounds")]
    [SerializeField] bool clampToGameEdgeInPlatformer = true;

    [Header("RPG Background Fit")]
    [SerializeField] bool fitToBackgroundInRpg = true;
    [SerializeField] bool clampToBackgroundInRpg = true;
    [Tooltip("Optional. Used if BackgroundBounds is not in the RPG scene.")]
    [SerializeField] SpriteRenderer[] rpgBackgroundSprites;
    [SerializeField] float rpgFitPadding = 0.05f;

    Transform followTarget;
    Vector3 velocity;
    UnityEngine.Camera unityCamera;

    void Awake()
    {
        unityCamera = GetComponent<UnityEngine.Camera>();
    }

    void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
        RefreshTarget();
    }

    void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (!IsSceneMatch(scene.name, gameObject.scene.name))
            return;

        RefreshTarget();

        if (IsSceneMatch(scene.name, rpgSceneName))
            FitToRpgBackground();
    }

    void LateUpdate()
    {
        if (followTarget == null)
            RefreshTarget();

        if (UsesRpgCameraBehavior())
        {
            UpdateRpgCamera();
            return;
        }

        if (followTarget == null)
            return;

        Vector3 desiredPosition = followTarget.position + offset;

        if (!followX)
            desiredPosition.x = transform.position.x;

        if (!followY)
            desiredPosition.y = transform.position.y;

        transform.position = Vector3.SmoothDamp(
            transform.position,
            desiredPosition,
            ref velocity,
            smoothTime);

        if (ShouldClampToGameEdge())
            transform.position = GameEdge.ClampCameraPosition(transform.position, unityCamera);
    }

    void UpdateRpgCamera()
    {
        if (followTarget != null)
        {
            Vector3 desiredPosition = followTarget.position + offset;

            if (!followX)
                desiredPosition.x = transform.position.x;

            if (!followY)
                desiredPosition.y = transform.position.y;

            transform.position = Vector3.SmoothDamp(
                transform.position,
                desiredPosition,
                ref velocity,
                smoothTime);
        }

        if (clampToBackgroundInRpg)
            transform.position = ClampToRpgBackground(transform.position);
    }

    Vector3 ClampToRpgBackground(Vector3 cameraPosition)
    {
        if (!TryGetRpgBackgroundBounds(out Bounds bounds) || unityCamera == null)
            return cameraPosition;

        return BackgroundBounds.ClampCameraToBounds(cameraPosition, unityCamera, bounds);
    }

    bool ShouldClampToGameEdge()
    {
        return clampToGameEdgeInPlatformer
            && IsSceneMatch(gameObject.scene.name, platformerSceneName)
            && isActiveAndEnabled
            && GameEdge.TryGetBounds(out _);
    }

    bool UsesRpgCameraBehavior()
    {
        return IsSceneMatch(gameObject.scene.name, rpgSceneName) && isActiveAndEnabled;
    }

    void FitToRpgBackground()
    {
        if (!fitToBackgroundInRpg || unityCamera == null || !unityCamera.orthographic)
            return;

        EnsureRpgBackgroundBoundsComponent();

        if (!TryGetRpgBackgroundBounds(out Bounds bounds))
            return;

        float verticalHalfSize = bounds.extents.y + rpgFitPadding;
        float horizontalHalfSize = (bounds.extents.x + rpgFitPadding) / unityCamera.aspect;
        unityCamera.orthographicSize = Mathf.Max(verticalHalfSize, horizontalHalfSize);

        Vector3 cameraPosition = bounds.center;
        cameraPosition.z = transform.position.z;
        transform.position = cameraPosition;
        velocity = Vector3.zero;

        if (clampToBackgroundInRpg)
            transform.position = ClampToRpgBackground(transform.position);
    }

    bool TryGetRpgBackgroundBounds(out Bounds bounds)
    {
        BackgroundBounds sceneBounds = FindBackgroundBoundsInScene(gameObject.scene);
        if (sceneBounds != null && sceneBounds.HasBounds)
        {
            bounds = sceneBounds.LevelBounds;
            return true;
        }

        bounds = default;
        bool hasBounds = false;

        if (rpgBackgroundSprites != null)
        {
            foreach (SpriteRenderer spriteRenderer in rpgBackgroundSprites)
            {
                if (spriteRenderer == null)
                    continue;

                if (!hasBounds)
                {
                    bounds = spriteRenderer.bounds;
                    hasBounds = true;
                }
                else
                {
                    bounds.Encapsulate(spriteRenderer.bounds);
                }
            }
        }

        if (!hasBounds)
            hasBounds = TryGetNamedBackgroundBounds(gameObject.scene, "RPG background", ref bounds);

        return hasBounds;
    }

    void EnsureRpgBackgroundBoundsComponent()
    {
        Scene scene = gameObject.scene;
        if (!scene.IsValid() || !scene.isLoaded)
            return;

        if (FindBackgroundBoundsInScene(scene) != null)
            return;

        foreach (GameObject rootObject in scene.GetRootGameObjects())
        {
            if (!rootObject.name.Equals("RPG background", System.StringComparison.OrdinalIgnoreCase))
                continue;

            if (!rootObject.TryGetComponent(out BackgroundBounds backgroundBounds))
                backgroundBounds = rootObject.AddComponent<BackgroundBounds>();

            backgroundBounds.RecalculateBounds();
            return;
        }
    }

    static bool TryGetNamedBackgroundBounds(Scene scene, string objectName, ref Bounds bounds)
    {
        if (!scene.IsValid() || !scene.isLoaded)
            return false;

        bool hasBounds = false;

        foreach (GameObject rootObject in scene.GetRootGameObjects())
        {
            if (!rootObject.name.Equals(objectName, System.StringComparison.OrdinalIgnoreCase))
                continue;

            if (!rootObject.TryGetComponent(out SpriteRenderer spriteRenderer) || spriteRenderer == null)
                return false;

            bounds = spriteRenderer.bounds;
            return true;
        }

        return hasBounds;
    }

    public void RefreshTarget()
    {
        string cameraSceneName = gameObject.scene.name;

        if (IsSceneMatch(cameraSceneName, platformerSceneName))
        {
            followTarget = platformerTarget != null ? platformerTarget : FindPlayerTarget();
            return;
        }

        if (IsSceneMatch(cameraSceneName, rpgSceneName))
        {
            followTarget = rpgTarget;
            return;
        }

        followTarget = null;
    }

    public void ConfigureRpgCamera()
    {
        if (!UsesRpgCameraBehavior())
            return;

        RefreshTarget();
        FitToRpgBackground();
    }

    static BackgroundBounds FindBackgroundBoundsInScene(Scene scene)
    {
        if (!scene.IsValid() || !scene.isLoaded)
            return null;

        foreach (GameObject rootObject in scene.GetRootGameObjects())
        {
            BackgroundBounds bounds = rootObject.GetComponentInChildren<BackgroundBounds>(true);
            if (bounds != null)
                return bounds;
        }

        return null;
    }

    static bool TryEncapsulateSceneBackgroundSprites(Scene scene, ref Bounds bounds)
    {
        if (!scene.IsValid() || !scene.isLoaded)
            return false;

        bool hasBounds = false;

        foreach (GameObject rootObject in scene.GetRootGameObjects())
        {
            SpriteRenderer[] spriteRenderers = rootObject.GetComponentsInChildren<SpriteRenderer>(true);
            foreach (SpriteRenderer spriteRenderer in spriteRenderers)
            {
                if (spriteRenderer == null || spriteRenderer.GetComponentInParent<Canvas>() != null)
                    continue;

                if (!hasBounds)
                {
                    bounds = spriteRenderer.bounds;
                    hasBounds = true;
                }
                else
                {
                    bounds.Encapsulate(spriteRenderer.bounds);
                }
            }
        }

        return hasBounds;
    }

    static bool IsSceneMatch(string activeSceneName, string configuredSceneName)
    {
        return string.Equals(activeSceneName, configuredSceneName, System.StringComparison.OrdinalIgnoreCase);
    }

    static Transform FindPlayerTarget()
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        return player != null ? player.transform : null;
    }
}
