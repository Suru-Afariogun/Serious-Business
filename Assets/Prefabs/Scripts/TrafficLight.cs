using UnityEngine;

public class TrafficLight : MonoBehaviour
{
    [Header("Anchor")]
    [Tooltip("Place an empty at the floor contact. Squash pulls down to this point; stretch grows up from it.")]
    [SerializeField] Transform squashStretchPoint;

    [Header("Pulse")]
    [SerializeField] float beatInterval = 0.5f;
    [SerializeField] float squashAmount = 0.04f;

    Vector3 baseScale;
    Vector3 basePosition;
    float cycleStartTime;

    void Awake()
    {
        baseScale = transform.localScale;
    }

    void OnEnable()
    {
        cycleStartTime = Time.time;
        basePosition = transform.position;
        ApplySquashStretch(baseScale);
    }

    void OnDisable()
    {
        transform.localScale = baseScale;
        transform.position = basePosition;
    }

    void Update()
    {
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
            transform.localScale = targetScale;
            return;
        }

        Vector3 anchorWorld = squashStretchPoint.position;
        Vector3 localAnchor = transform.InverseTransformPoint(anchorWorld);

        transform.localScale = targetScale;

        Vector3 shiftedAnchor = transform.TransformPoint(localAnchor);
        transform.position += anchorWorld - shiftedAnchor;
    }
}
