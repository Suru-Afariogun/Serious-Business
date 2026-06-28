using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class ScreenFade : MonoBehaviour
{
    static ScreenFade instance;

    [SerializeField] float defaultFadeDuration = 0.5f;

    CanvasGroup canvasGroup;
    Coroutine fadeRoutine;

    public static ScreenFade Instance
    {
        get
        {
            if (instance == null)
                CreateInstance();

            return instance;
        }
    }

    public float CurrentAlpha => canvasGroup != null ? canvasGroup.alpha : 0f;
    public bool IsBlack => CurrentAlpha >= 0.99f;

    static void CreateInstance()
    {
        var fadeObject = new GameObject(nameof(ScreenFade));
        instance = fadeObject.AddComponent<ScreenFade>();
        DontDestroyOnLoad(fadeObject);
        instance.BuildOverlay();
    }

    void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);

        if (canvasGroup == null)
            BuildOverlay();
    }

    void BuildOverlay()
    {
        var canvasObject = new GameObject("ScreenFadeCanvas");
        canvasObject.transform.SetParent(transform, false);

        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10000;
        canvasObject.AddComponent<GraphicRaycaster>();

        var imageObject = new GameObject("FadeImage");
        imageObject.transform.SetParent(canvasObject.transform, false);

        RectTransform rectTransform = imageObject.AddComponent<RectTransform>();
        rectTransform.anchorMin = Vector2.zero;
        rectTransform.anchorMax = Vector2.one;
        rectTransform.offsetMin = Vector2.zero;
        rectTransform.offsetMax = Vector2.zero;

        Image image = imageObject.AddComponent<Image>();
        image.color = Color.black;
        image.raycastTarget = false;

        canvasGroup = imageObject.AddComponent<CanvasGroup>();
        canvasGroup.alpha = 0f;
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;
    }

    public void SetBlackImmediate()
    {
        StopFadeRoutine();
        canvasGroup.alpha = 1f;
    }

    public void SetClearImmediate()
    {
        StopFadeRoutine();
        canvasGroup.alpha = 0f;
    }

    public Coroutine FadeToBlack(float duration, Action onComplete = null)
    {
        return StartFade(1f, duration, onComplete);
    }

    public Coroutine FadeFromBlack(float duration, Action onComplete = null)
    {
        return StartFade(0f, duration, onComplete);
    }

    public IEnumerator FadeToBlackRoutine(float duration)
    {
        yield return FadeRoutine(1f, duration);
    }

    public IEnumerator FadeFromBlackRoutine(float duration)
    {
        yield return FadeRoutine(0f, duration);
    }

    Coroutine StartFade(float targetAlpha, float duration, Action onComplete)
    {
        StopFadeRoutine();
        fadeRoutine = StartCoroutine(FadeRoutine(targetAlpha, duration, onComplete));
        return fadeRoutine;
    }

    IEnumerator FadeRoutine(float targetAlpha, float duration, Action onComplete = null)
    {
        float startAlpha = canvasGroup.alpha;
        float elapsed = 0f;
        float fadeDuration = duration >= 0f ? duration : defaultFadeDuration;
        fadeDuration = Mathf.Max(fadeDuration, 0.01f);

        while (elapsed < fadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / fadeDuration);
            canvasGroup.alpha = Mathf.Lerp(startAlpha, targetAlpha, t);
            yield return null;
        }

        canvasGroup.alpha = targetAlpha;
        fadeRoutine = null;
        onComplete?.Invoke();
    }

    void StopFadeRoutine()
    {
        if (fadeRoutine != null)
        {
            StopCoroutine(fadeRoutine);
            fadeRoutine = null;
        }
    }
}
