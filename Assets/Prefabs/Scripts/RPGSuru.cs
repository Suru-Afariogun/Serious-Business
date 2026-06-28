using System.Collections;
using UnityEngine;

public enum RPGSuruMood
{
    Calm,
    Fail,
    Success
}

public class RPGSuru : MonoBehaviour
{
    static RPGSuru activeInstance;

    [Header("Sprite Source")]
    [Tooltip("The main RPG Suru sprite. Auto-finds on this object or a child if empty.")]
    [SerializeField] SpriteRenderer bodyRenderer;

    [Header("Moods")]
    [SerializeField] Sprite calmSprite;
    [SerializeField] Sprite failSprite;
    [SerializeField] Sprite successSprite;
    [SerializeField] RPGSuruMood startingMood = RPGSuruMood.Calm;

    [Header("Mood Reactions")]
    [SerializeField] float failReactionDuration = 0.85f;
    [SerializeField] float failShakeDistance = 0.06f;
    [SerializeField] int failShakeCycles = 4;
    [SerializeField] float bombFailShakeDistance = 0.16f;
    [SerializeField] float bombFailShakeSpeed = 10f;
    [SerializeField] float successHopHeight = 0.08f;
    [SerializeField] float successHopDuration = 0.12f;
    [SerializeField] float successHopPause = 0.04f;

    [Header("Border Pulse")]
    [SerializeField] Color borderLightBlue = new(0.55f, 0.9f, 1f, 1f);
    [SerializeField] Color borderDarkBlue = new(0.1f, 0.35f, 0.95f, 1f);
    [SerializeField] float borderColorCycleDuration = 4f;

    [Header("Border")]
    [Tooltip("Shift the whole border. Negative X moves left, positive X moves right.")]
    [SerializeField] Vector2 borderOffset = Vector2.zero;
    [Tooltip("Edge thickness in world units. Copies sit around the sprite so only the rim shows behind the body.")]
    [SerializeField] float borderWidth = 0.08f;
    [SerializeField] int borderThicknessSteps = 3;

    [Header("Squash Stretch")]
    [Tooltip("Place an empty at the floor contact. Matches the traffic light 1-2 rhythm.")]
    [SerializeField] Transform squashStretchPoint;
    [SerializeField] float beatInterval = 0.5f;
    [SerializeField] float squashAmount = 0.012f;

    RPGSpritePresentation presentation;
    RPGSuruMood currentMood;
    Coroutine activeReaction;

    public RPGSuruMood CurrentMood => currentMood;

    public static RPGSuru GetActive()
    {
        if (activeInstance != null)
            return activeInstance;

        return FindFirstObjectByType<RPGSuru>();
    }

    public void SetMood(RPGSuruMood mood)
    {
        if (currentMood == mood)
            return;

        currentMood = mood;
        ApplyMoodSprite();
    }

    public IEnumerator PlayFailReaction()
    {
        yield return RunReaction(FailReactionRoutine());
    }

    public IEnumerator PlaySuccessReaction()
    {
        yield return RunReaction(SuccessReactionRoutine());
    }

    public IEnumerator PlayFailShakeDuring(IEnumerator during)
    {
        if (during == null)
            yield break;

        yield return RunReaction(FailShakeDuringRoutine(during, failShakeDistance, failShakeCycles));
    }

    public IEnumerator PlayBombFailShakeDuring(IEnumerator during)
    {
        if (during == null)
            yield break;

        yield return RunReaction(BombFailShakeDuringRoutine(during));
    }

    IEnumerator RunReaction(IEnumerator reactionRoutine)
    {
        if (activeReaction != null)
            StopCoroutine(activeReaction);

        var finished = false;
        activeReaction = StartCoroutine(ReactionWrapper(reactionRoutine, () => finished = true));

        while (!finished)
            yield return null;

        activeReaction = null;
    }

    IEnumerator ReactionWrapper(IEnumerator reactionRoutine, System.Action onFinished)
    {
        SetPresentationPaused(true);
        yield return reactionRoutine;
        SetMood(RPGSuruMood.Calm);
        SetPresentationPaused(false);
        onFinished?.Invoke();
    }

    IEnumerator FailReactionRoutine()
    {
        SetMood(RPGSuruMood.Fail);

        Vector3 basePosition = transform.position;
        float elapsed = 0f;

        while (elapsed < failReactionDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float normalizedTime = elapsed / failReactionDuration;
            float dampening = 1f - normalizedTime;
            float shake = Mathf.Sin(normalizedTime * failShakeCycles * Mathf.PI * 2f) * failShakeDistance * dampening;
            transform.position = basePosition + Vector3.right * shake;
            yield return null;
        }

        transform.position = basePosition;
    }

    IEnumerator FailShakeDuringRoutine(IEnumerator during, float shakeDistance, int shakeCycles)
    {
        SetMood(RPGSuruMood.Fail);

        Vector3 basePosition = transform.position;
        float elapsed = 0f;
        float cycleDuration = failReactionDuration / Mathf.Max(shakeCycles, 1);

        while (during.MoveNext())
        {
            elapsed += Time.unscaledDeltaTime;
            float shake = Mathf.Sin(elapsed / cycleDuration * Mathf.PI * 2f) * shakeDistance;
            transform.position = basePosition + Vector3.right * shake;
            yield return during.Current;
        }

        transform.position = basePosition;
    }

    IEnumerator BombFailShakeDuringRoutine(IEnumerator during)
    {
        SetMood(RPGSuruMood.Fail);

        Vector3 basePosition = transform.position;
        float elapsed = 0f;

        while (during.MoveNext())
        {
            elapsed += Time.unscaledDeltaTime;
            float shake = Mathf.Sin(elapsed * bombFailShakeSpeed * Mathf.PI * 2f) * bombFailShakeDistance;
            transform.position = basePosition + Vector3.right * shake;
            yield return during.Current;
        }

        transform.position = basePosition;
    }

    IEnumerator SuccessReactionRoutine()
    {
        SetMood(RPGSuruMood.Success);

        Vector3 basePosition = transform.position;

        for (int hop = 0; hop < 2; hop++)
        {
            float elapsed = 0f;

            while (elapsed < successHopDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float normalizedTime = elapsed / successHopDuration;
                float height = Mathf.Sin(normalizedTime * Mathf.PI) * successHopHeight;
                transform.position = basePosition + Vector3.up * height;
                yield return null;
            }

            transform.position = basePosition;

            if (hop == 0 && successHopPause > 0f)
                yield return new WaitForSecondsRealtime(successHopPause);
        }
    }

    void Awake()
    {
        activeInstance = this;

        if (bodyRenderer == null)
            bodyRenderer = GetComponent<SpriteRenderer>() ?? GetComponentInChildren<SpriteRenderer>();

        currentMood = startingMood;
        ApplyMoodSprite();
        EnsurePresentation();
    }

    void OnDestroy()
    {
        if (activeInstance == this)
            activeInstance = null;
    }

    void OnValidate()
    {
        if (bodyRenderer == null)
            bodyRenderer = GetComponent<SpriteRenderer>() ?? GetComponentInChildren<SpriteRenderer>();

        if (!Application.isPlaying && bodyRenderer != null)
        {
            currentMood = startingMood;
            ApplyMoodSprite();
        }
    }

    void EnsurePresentation()
    {
        presentation = GetComponent<RPGSpritePresentation>();
        if (presentation == null)
            presentation = gameObject.AddComponent<RPGSpritePresentation>();

        presentation.ApplySettings(
            bodyRenderer,
            borderLightBlue,
            borderDarkBlue,
            borderColorCycleDuration,
            borderOffset,
            borderWidth,
            borderThicknessSteps,
            squashStretchPoint,
            beatInterval,
            squashAmount);
    }

    void SetPresentationPaused(bool paused)
    {
        if (presentation != null)
            presentation.SetIdleMotionPaused(paused);
    }

    void ApplyMoodSprite()
    {
        if (bodyRenderer == null)
            return;

        Sprite moodSprite = GetSpriteForMood(currentMood);
        if (moodSprite != null)
            bodyRenderer.sprite = moodSprite;
    }

    Sprite GetSpriteForMood(RPGSuruMood mood)
    {
        return mood switch
        {
            RPGSuruMood.Fail => failSprite,
            RPGSuruMood.Success => successSprite,
            _ => calmSprite
        };
    }
}
