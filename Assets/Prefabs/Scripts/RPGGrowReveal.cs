using System.Collections;
using UnityEngine;

public class RPGGrowReveal : MonoBehaviour
{
    Vector3 shownLocalScale;
    bool hasCachedShownScale;

    void Awake()
    {
        CacheShownScale();
    }

    public void CacheShownScale()
    {
        if (hasCachedShownScale)
            return;

        if (transform.localScale.sqrMagnitude > 0.0001f)
        {
            shownLocalScale = transform.localScale;
            hasCachedShownScale = true;
        }
    }

    public void HideImmediate()
    {
        transform.localScale = Vector3.zero;
    }

    public IEnumerator GrowIntoView(float duration)
    {
        if (shownLocalScale == Vector3.zero)
            CacheShownScale();

        if (shownLocalScale == Vector3.zero)
        {
            Debug.LogWarning(
                $"{nameof(RPGGrowReveal)} on {name} has no cached shown scale. Using Vector3.one.",
                this);
            shownLocalScale = Vector3.one;
        }

        duration = Mathf.Max(duration, 0.01f);
        Vector3 startScale = Vector3.zero;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            transform.localScale = Vector3.LerpUnclamped(startScale, shownLocalScale, EaseOutBack(t));
            yield return null;
        }

        transform.localScale = shownLocalScale;
    }

    static float EaseOutBack(float t)
    {
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;
        float f = t - 1f;
        return 1f + c3 * f * f * f + c1 * f * f;
    }
}
