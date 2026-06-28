using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[DefaultExecutionOrder(-550)]
public class GameDisplayAspect : MonoBehaviour
{
    static GameDisplayAspect instance;

    [SerializeField] Vector2 referenceResolution = new(1920f, 1080f);
    [SerializeField] bool lockAspectRatio = true;
    [SerializeField] [Range(0f, 1f)] float matchWidthOrHeight = 0.5f;

    Vector2Int lastScreenSize = Vector2Int.zero;
    Rect lastViewportRect = new(0f, 0f, 1f, 1f);

    public static GameDisplayAspect Instance => instance;
    public Vector2 ReferenceResolution => referenceResolution;
    public bool LockAspectRatio => lockAspectRatio;
    public Rect ViewportRect => lastViewportRect;

    public static event Action DisplayApplied;

    void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);
    }

    void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
        ApplyDisplaySettings();
    }

    void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    void Update()
    {
        Vector2Int screenSize = new(Screen.width, Screen.height);
        if (screenSize != lastScreenSize)
            ApplyDisplaySettings();
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        ApplyDisplaySettings();
    }

    public void Configure(Vector2 configuredReferenceResolution, bool configuredLockAspectRatio, float configuredMatch)
    {
        referenceResolution = configuredReferenceResolution;
        lockAspectRatio = configuredLockAspectRatio;
        matchWidthOrHeight = Mathf.Clamp01(configuredMatch);
        ApplyDisplaySettings();
    }

    public void ApplyDisplaySettings()
    {
        lastScreenSize = new Vector2Int(Screen.width, Screen.height);
        lastViewportRect = CalculateViewportRect();

        ApplyCameraViewports(lastViewportRect);
        ApplyCanvasSettings();
        RefreshSceneCameras();

        Canvas.ForceUpdateCanvases();

        DisplayApplied?.Invoke();
    }

    Rect CalculateViewportRect()
    {
        if (!lockAspectRatio || Screen.height <= 0)
            return new Rect(0f, 0f, 1f, 1f);

        float referenceAspect = referenceResolution.x / referenceResolution.y;
        float windowAspect = (float)Screen.width / Screen.height;

        if (windowAspect > referenceAspect)
        {
            float width = referenceAspect / windowAspect;
            return new Rect((1f - width) * 0.5f, 0f, width, 1f);
        }

        float height = windowAspect / referenceAspect;
        return new Rect(0f, (1f - height) * 0.5f, 1f, height);
    }

    void ApplyCameraViewports(Rect viewportRect)
    {
        Camera[] cameras = FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (Camera camera in cameras)
        {
            if (camera == null || !camera.enabled)
                continue;

            camera.rect = viewportRect;
        }
    }

    void ApplyCanvasSettings()
    {
        Camera primaryCamera = Camera.main;
        Canvas[] canvases = FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);

        foreach (Canvas canvas in canvases)
        {
            if (canvas == null)
                continue;

            ConfigureCanvasScaler(canvas);

            if (ShouldUseCameraSpace(canvas))
                BindCanvasToCamera(canvas, primaryCamera);
        }
    }

    static bool ShouldUseCameraSpace(Canvas canvas)
    {
        if (canvas.renderMode != RenderMode.ScreenSpaceOverlay)
            return false;

        if (canvas.sortingOrder >= 10000)
            return false;

        return true;
    }

    void ConfigureCanvasScaler(Canvas canvas)
    {
        CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
        if (scaler == null)
            return;

        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = referenceResolution;
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = matchWidthOrHeight;
    }

    static void BindCanvasToCamera(Canvas canvas, Camera primaryCamera)
    {
        Camera targetCamera = canvas.worldCamera != null ? canvas.worldCamera : primaryCamera;
        if (targetCamera == null)
            return;

        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = targetCamera;
        canvas.planeDistance = canvas.planeDistance > 0f ? canvas.planeDistance : 100f;
    }

    static void RefreshSceneCameras()
    {
        CameraFollow[] cameraFollows = FindObjectsByType<CameraFollow>(FindObjectsSortMode.None);
        foreach (CameraFollow cameraFollow in cameraFollows)
        {
            if (cameraFollow != null)
                cameraFollow.ConfigureRpgCamera();
        }
    }
}
