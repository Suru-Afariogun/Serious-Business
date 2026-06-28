using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DefaultExecutionOrder(110)]
public class Clock : MonoBehaviour
{
    [Header("Follow")]
    [SerializeField] Transform cameraTransform;
    [SerializeField] Vector3 cameraOffset = new(0f, 4f, 0f);

    [Header("Display")]
    [SerializeField] TMP_Text clockText;
    [SerializeField] float startingSeconds = 5f;

    [Header("Hand")]
    [Tooltip("Pivot at the clock hub. The hand should be parented here so it spins from the attachment point.")]
    [SerializeField] Transform clockHandCenter;
    [Tooltip("The visible clock hand. If empty, the script finds Clock hand image under the canvas.")]
    [SerializeField] Transform clockHand;
    [SerializeField] float handStartAngle = 90f;
    [SerializeField] float handEndAngle = -270f;

    float remainingTime;
    float handReferenceDuration;
    bool isRunning = true;
    bool hasExpired;

    public static event System.Action Expired;

    public float RemainingTime => remainingTime;
    public bool IsExpired => remainingTime <= 0f;

    void Awake()
    {
        EnsureClockCanvasScale();
        ResolveClockHand();
        EnsureHandPivotHierarchy();

        if (clockText == null)
            clockText = GetComponentInChildren<TMP_Text>();

        if (cameraTransform == null && UnityEngine.Camera.main != null)
            cameraTransform = UnityEngine.Camera.main.transform;

        if (PlatformerSession.Instance.TryRestoreClockOnLoad(this))
            return;

        remainingTime = startingSeconds;
        handReferenceDuration = Mathf.Max(startingSeconds, 0.01f);
        RefreshClockVisuals();
    }

    void Start()
    {
        PlatformerSession.Instance.ApplyPendingClockRestore(this);
    }

    void Update()
    {
        if (!isRunning)
        {
            TryFireExpired();
            return;
        }

        if (remainingTime <= 0f)
        {
            remainingTime = 0f;
            isRunning = false;
            RefreshClockVisuals();
            TryFireExpired();
            return;
        }

        remainingTime -= Time.deltaTime;

        if (remainingTime < 0f)
            remainingTime = 0f;

        RefreshClockVisuals();

        if (remainingTime <= 0f)
        {
            isRunning = false;
            TryFireExpired();
        }
    }

    void TryFireExpired()
    {
        if (hasExpired || remainingTime > 0f)
            return;

        hasExpired = true;
        Expired?.Invoke();
    }

    void LateUpdate()
    {
        FollowCamera();
    }

    void FollowCamera()
    {
        if (cameraTransform == null)
        {
            if (UnityEngine.Camera.main != null)
                cameraTransform = UnityEngine.Camera.main.transform;

            if (cameraTransform == null)
                return;
        }

        transform.position = cameraTransform.position + cameraOffset;
    }

    public void SetRemainingTime(float seconds)
    {
        remainingTime = Mathf.Max(0f, seconds);
        hasExpired = remainingTime <= 0f;
        handReferenceDuration = Mathf.Max(handReferenceDuration, remainingTime, 0.01f);
        RefreshClockVisuals();
    }

    public void AddTime(float seconds)
    {
        if (seconds <= 0f)
            return;

        remainingTime += seconds;
        handReferenceDuration = Mathf.Max(handReferenceDuration, remainingTime, 0.01f);
        RefreshClockVisuals();
    }

    public void SetRunning(bool running)
    {
        isRunning = running;
    }

    void RefreshClockVisuals()
    {
        UpdateDisplay();
        UpdateHandRotation();
    }

    void UpdateHandRotation()
    {
        Transform rotationTarget = ResolveHandRotationTarget();
        if (rotationTarget == null || handReferenceDuration <= 0f)
            return;

        float progress = 1f - Mathf.Clamp01(remainingTime / handReferenceDuration);
        float angle = Mathf.Lerp(handStartAngle, handEndAngle, progress);
        rotationTarget.localRotation = Quaternion.Euler(0f, 0f, angle);
    }

    void UpdateDisplay()
    {
        if (clockText == null)
            return;

        int seconds = Mathf.FloorToInt(remainingTime);
        int hundredths = Mathf.FloorToInt((remainingTime - seconds) * 100f);
        clockText.text = $"{seconds}:{hundredths:D2}";
    }

    Transform ResolveHandRotationTarget()
    {
        if (clockHand != null && clockHandCenter != null && clockHand.IsChildOf(clockHandCenter))
            return clockHandCenter;

        if (clockHand != null)
            return clockHand;

        if (clockHandCenter != null && clockHandCenter.childCount > 0)
            return clockHandCenter;

        return clockHandCenter;
    }

    void ResolveClockHand()
    {
        if (clockHand != null)
            return;

        Transform canvasRoot = transform.Find("Canvas");
        if (canvasRoot == null)
            return;

        Transform foundHand = canvasRoot.Find("Clock hand image");
        if (foundHand != null)
            clockHand = foundHand;
    }

    void EnsureHandPivotHierarchy()
    {
        if (clockHand == null || clockHandCenter == null)
            return;

        if (clockHand.IsChildOf(clockHandCenter))
            return;

        clockHand.SetParent(clockHandCenter, true);
    }

    void EnsureClockCanvasScale()
    {
        Transform canvasRoot = transform.Find("Canvas");
        if (canvasRoot == null)
            return;

        if (canvasRoot.localScale.sqrMagnitude < 0.0001f)
            canvasRoot.localScale = Vector3.one;

        if (canvasRoot.TryGetComponent(out CanvasScaler scaler) &&
            scaler.uiScaleMode == CanvasScaler.ScaleMode.ConstantPixelSize)
        {
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = GameDisplayAspect.Instance != null
                ? GameDisplayAspect.Instance.ReferenceResolution
                : new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
        }
    }
}
