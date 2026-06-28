using System.Collections.Generic;
using UnityEngine;

public class RPGSpritePresentation : MonoBehaviour
{
    static readonly Vector2[] BorderDirections =
    {
        Vector2.up,
        Vector2.down,
        Vector2.left,
        Vector2.right,
        new(1f, 1f),
        new(1f, -1f),
        new(-1f, 1f),
        new(-1f, -1f)
    };

    [Header("Sprite Source")]
    [SerializeField] SpriteRenderer bodyRenderer;

    [Header("Border Pulse")]
    [SerializeField] Color borderLightColor = new(0.65f, 1f, 0.68f, 1f);
    [SerializeField] Color borderDarkColor = new(0.12f, 0.42f, 0.18f, 1f);
    [SerializeField] float borderColorCycleDuration = 1f;

    [Header("Border")]
    [SerializeField] Vector2 borderOffset = Vector2.zero;
    [SerializeField] float borderWidth = 0.08f;
    [SerializeField] int borderThicknessSteps = 3;

    [Header("Squash Stretch")]
    [SerializeField] Transform squashStretchPoint;
    [SerializeField] float beatInterval = 0.5f;
    [SerializeField] float squashAmount = 0.012f;

    Transform borderGroup;
    SpriteRenderer[] borderRenderers;
    Vector2[] borderOffsets;
    Material borderMaterial;
    float borderColorPhase;

    Transform squashTarget;
    Vector3 baseScale;
    Vector3 basePosition;
    float cycleStartTime;
    bool idleMotionPaused;

    public SpriteRenderer BodyRenderer => bodyRenderer;

    public void SetIdleMotionPaused(bool paused)
    {
        if (idleMotionPaused == paused)
            return;

        idleMotionPaused = paused;

        if (squashTarget == null)
            return;

        if (paused)
        {
            squashTarget.localScale = baseScale;
            return;
        }

        baseScale = squashTarget.localScale;
        basePosition = squashTarget.position;
        cycleStartTime = Time.time;
    }

    public void ApplySettings(
        SpriteRenderer renderer,
        Color lightBorderColor,
        Color darkBorderColor,
        float colorCycleDuration,
        Vector2 offset,
        float width,
        int thicknessSteps,
        Transform stretchPoint,
        float interval,
        float stretchAmount)
    {
        bodyRenderer = renderer;
        borderLightColor = lightBorderColor;
        borderDarkColor = darkBorderColor;
        borderColorCycleDuration = colorCycleDuration;
        borderOffset = offset;
        borderWidth = width;
        borderThicknessSteps = thicknessSteps;
        squashStretchPoint = stretchPoint;
        beatInterval = interval;
        squashAmount = stretchAmount;

        if (isActiveAndEnabled)
            Rebuild();
    }

    public void ApplyEnemyDefaults(SpriteRenderer renderer)
    {
        ApplySettings(
            renderer,
            new Color(0.65f, 1f, 0.68f, 1f),
            new Color(0.12f, 0.42f, 0.18f, 1f),
            1f,
            Vector2.zero,
            0.08f,
            3,
            null,
            0.5f,
            0.012f);
    }

    void Awake()
    {
        if (bodyRenderer == null)
            bodyRenderer = GetComponent<SpriteRenderer>() ?? GetComponentInChildren<SpriteRenderer>();

        Rebuild();
    }

    void OnEnable()
    {
        cycleStartTime = Time.time;

        if (squashTarget == null && bodyRenderer != null)
            squashTarget = bodyRenderer.transform;

        if (squashTarget != null)
        {
            baseScale = squashTarget.localScale;
            basePosition = squashTarget.position;
            ApplySquashStretch(baseScale);
        }
    }

    void OnDisable()
    {
        if (squashTarget == null)
            return;

        squashTarget.localScale = baseScale;
        squashTarget.position = basePosition;
    }

    void OnDestroy()
    {
        if (borderMaterial != null)
            Destroy(borderMaterial);
    }

    void OnValidate()
    {
        borderThicknessSteps = Mathf.Max(1, borderThicknessSteps);

        if (bodyRenderer == null)
            bodyRenderer = GetComponent<SpriteRenderer>() ?? GetComponentInChildren<SpriteRenderer>();
    }

    void Update()
    {
        UpdateSquashStretch();
    }

    void LateUpdate()
    {
        if (bodyRenderer == null || borderRenderers == null)
            return;

        borderGroup.localPosition = borderOffset;
        borderColorPhase += Time.deltaTime / Mathf.Max(borderColorCycleDuration, 0.01f);

        float blend = (Mathf.Sin(borderColorPhase * Mathf.PI * 2f) + 1f) * 0.5f;
        Color borderColor = Color.Lerp(borderDarkColor, borderLightColor, blend);
        borderColor.a = 1f;

        for (int i = 0; i < borderRenderers.Length; i++)
        {
            SyncSpriteRenderer(borderRenderers[i], bodyRenderer);
            borderRenderers[i].transform.localPosition = borderOffsets[i];
            borderRenderers[i].transform.localScale = Vector3.one;
            borderRenderers[i].color = borderColor;
        }

        ApplyBorderSorting();
    }

    void Rebuild()
    {
        if (bodyRenderer == null)
            return;

        DestroyBorderVisuals();
        CreateBorderVisuals();
        RefreshBorderVisuals();

        squashTarget = bodyRenderer.transform;
        baseScale = squashTarget.localScale;
        basePosition = squashTarget.position;
    }

    void DestroyBorderVisuals()
    {
        if (borderGroup != null)
        {
            if (Application.isPlaying)
                Destroy(borderGroup.gameObject);
            else
                DestroyImmediate(borderGroup.gameObject);
        }

        borderGroup = null;
        borderRenderers = null;
        borderOffsets = null;
    }

    void UpdateSquashStretch()
    {
        if (idleMotionPaused || squashTarget == null)
            return;

        if (beatInterval <= 0f || squashAmount <= 0f)
        {
            ApplySquashStretch(baseScale);
            return;
        }

        float cycleLength = beatInterval * 2f;
        float cycleTime = (Time.time - cycleStartTime) % cycleLength;
        bool isBeatOne = cycleTime < beatInterval;
        float beatProgress = isBeatOne
            ? cycleTime / beatInterval
            : (cycleTime - beatInterval) / beatInterval;

        float envelope = Mathf.Sin(beatProgress * Mathf.PI);
        float amount = squashAmount * envelope;

        Vector3 targetScale = isBeatOne
            ? new Vector3(
                baseScale.x * (1f + amount),
                baseScale.y * (1f - amount),
                baseScale.z)
            : new Vector3(
                baseScale.x * (1f - amount),
                baseScale.y * (1f + amount),
                baseScale.z);

        ApplySquashStretch(targetScale);
    }

    void ApplySquashStretch(Vector3 targetScale)
    {
        if (squashStretchPoint == null)
        {
            squashTarget.localScale = targetScale;
            return;
        }

        Vector3 anchorWorld = squashStretchPoint.position;
        Vector3 localAnchor = squashTarget.InverseTransformPoint(anchorWorld);

        squashTarget.localScale = targetScale;

        Vector3 shiftedAnchor = squashTarget.TransformPoint(localAnchor);
        squashTarget.position += anchorWorld - shiftedAnchor;
    }

    void CreateBorderVisuals()
    {
        if (bodyRenderer == null)
            return;

        borderMaterial = CreateBorderMaterial();
        if (borderMaterial == null)
        {
            Debug.LogWarning($"{nameof(RPGSpritePresentation)}: Could not find SeriousBusiness/SpriteBorder shader. Border may look wrong.");
        }

        Transform anchor = bodyRenderer.transform;

        borderGroup = new GameObject("BorderGroup").transform;
        borderGroup.SetParent(anchor, false);
        borderGroup.localPosition = Vector3.zero;

        borderOffsets = BuildBorderOffsets();
        borderRenderers = new SpriteRenderer[borderOffsets.Length];

        for (int i = 0; i < borderOffsets.Length; i++)
        {
            GameObject borderObject = new($"Border_{i}");
            borderObject.transform.SetParent(borderGroup, false);
            borderObject.transform.localPosition = borderOffsets[i];
            borderObject.transform.localScale = Vector3.one;

            SpriteRenderer borderRenderer = borderObject.AddComponent<SpriteRenderer>();
            if (borderMaterial != null)
                borderRenderer.sharedMaterial = borderMaterial;

            borderRenderers[i] = borderRenderer;
        }
    }

    Material CreateBorderMaterial()
    {
        Shader shader = Shader.Find("SeriousBusiness/SpriteBorder");
        if (shader == null)
            return null;

        return new Material(shader)
        {
            name = "RPGSpriteBorder"
        };
    }

    Vector2[] BuildBorderOffsets()
    {
        var offsets = new List<Vector2>();
        int steps = Mathf.Max(1, borderThicknessSteps);

        for (int step = 1; step <= steps; step++)
        {
            float distance = borderWidth * step / steps;

            foreach (Vector2 direction in BorderDirections)
                offsets.Add(direction.normalized * distance);
        }

        return offsets.ToArray();
    }

    void RefreshBorderVisuals()
    {
        if (bodyRenderer == null || borderRenderers == null)
            return;

        foreach (SpriteRenderer borderRenderer in borderRenderers)
            SyncSpriteRenderer(borderRenderer, bodyRenderer);

        ApplyBorderSorting();
    }

    void ApplyBorderSorting()
    {
        int order = bodyRenderer.sortingOrder;
        int layer = bodyRenderer.sortingLayerID;

        foreach (SpriteRenderer borderRenderer in borderRenderers)
        {
            borderRenderer.sortingOrder = order - 1;
            borderRenderer.sortingLayerID = layer;
        }
    }

    static void SyncSpriteRenderer(SpriteRenderer target, SpriteRenderer source)
    {
        target.sprite = source.sprite;
        target.flipX = source.flipX;
        target.flipY = source.flipY;
        target.drawMode = source.drawMode;
        target.size = source.size;
    }
}
