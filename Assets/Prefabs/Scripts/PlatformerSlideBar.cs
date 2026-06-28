using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[RequireComponent(typeof(RectTransform))]
public class PlatformerSlideBar : MonoBehaviour
{
    public enum BarKind
    {
        IntroInfo,
        Lose,
        EndGame
    }

    static bool introInfoDismissed;
    static PlatformerSlideBar loseBarInstance;

    [SerializeField] BarKind barKind;
    [SerializeField] RectTransform[] extraSlideTargets;
    [SerializeField] float hiddenOffsetY = -1400f;
    [SerializeField] float slideDuration = 0.45f;
    [SerializeField] Button actionButton;
    [SerializeField] string startScreenSceneName = "Start Screen";

    RectTransform[] slideTargets;
    Vector2[] shownPositions;
    Vector2[] hiddenPositions;
    bool isVisible;
    bool isBusy;
    Coroutine routine;
    static int blockingBarCount;

    public BarKind Kind => barKind;
    public static bool IsBlockingGameplay => blockingBarCount > 0;

    void Awake()
    {
        EnsureRootCanvasScale();
        ResolveSlideTargets();
        CacheSlidePositions();
        HideImmediate();
        WireActionButton();

        if (barKind == BarKind.Lose)
            loseBarInstance = this;
    }

    void OnDestroy()
    {
        if (loseBarInstance == this)
            loseBarInstance = null;
    }

    void OnEnable()
    {
        if (barKind == BarKind.Lose)
            Clock.Expired += HandleClockExpired;
    }

    void OnDisable()
    {
        if (barKind == BarKind.Lose)
            Clock.Expired -= HandleClockExpired;
    }

    public static void ResetForNewRun()
    {
        introInfoDismissed = false;
        blockingBarCount = 0;
        loseBarInstance = null;
    }

    public static void NotifyIntroFinished()
    {
        if (introInfoDismissed)
            return;

        PlatformerSlideBar introBar = FindIntroBar();
        introBar?.Show();
    }

    public void Show()
    {
        if (isVisible || isBusy)
            return;

        if (barKind == BarKind.IntroInfo && introInfoDismissed)
            return;

        if (barKind != BarKind.IntroInfo && IsBlockingGameplay)
            return;

        if (routine != null)
            StopCoroutine(routine);

        routine = StartCoroutine(ShowRoutine());
    }

    void HandleClockExpired()
    {
        if (barKind != BarKind.Lose || isVisible || isBusy)
            return;

        Show();
    }

    void HandleActionClicked()
    {
        if (!isVisible || isBusy)
            return;

        GoodBeepSound.Play();

        switch (barKind)
        {
            case BarKind.IntroInfo:
                if (routine != null)
                    StopCoroutine(routine);
                routine = StartCoroutine(DismissIntroRoutine());
                break;
            case BarKind.Lose:
            case BarKind.EndGame:
                LoadStartScreen();
                break;
        }
    }

    IEnumerator ShowRoutine()
    {
        isBusy = true;
        SetCompanionRootsActive(true);
        EnterBlocking();
        SetGameplayPaused(true);
        yield return SlideToPositions(shownPositions);
        isVisible = true;
        isBusy = false;
        routine = null;
    }

    IEnumerator DismissIntroRoutine()
    {
        isBusy = true;
        yield return SlideToPositions(hiddenPositions);
        isVisible = false;
        introInfoDismissed = true;
        HideImmediate();
        ExitBlocking();
        SetGameplayPaused(false);
        isBusy = false;
        routine = null;
    }

    IEnumerator SlideToPositions(Vector2[] destinations)
    {
        if (slideTargets == null || destinations == null || slideTargets.Length == 0)
            yield break;

        var startPositions = new Vector2[slideTargets.Length];
        for (int i = 0; i < slideTargets.Length; i++)
            startPositions[i] = slideTargets[i].anchoredPosition;

        float elapsed = 0f;
        float duration = Mathf.Max(slideDuration, 0.01f);

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float eased = EaseOutBack(t);

            for (int i = 0; i < slideTargets.Length; i++)
            {
                if (slideTargets[i] == null)
                    continue;

                slideTargets[i].anchoredPosition = Vector2.LerpUnclamped(
                    startPositions[i],
                    destinations[i],
                    eased);
            }

            yield return null;
        }

        for (int i = 0; i < slideTargets.Length; i++)
        {
            if (slideTargets[i] != null)
                slideTargets[i].anchoredPosition = destinations[i];
        }
    }

    void HideImmediate()
    {
        ApplyHiddenPositions();
        SetCompanionRootsActive(false);
        isVisible = false;
    }

    void ApplyHiddenPositions()
    {
        if (slideTargets == null || hiddenPositions == null)
            return;

        for (int i = 0; i < slideTargets.Length; i++)
        {
            if (slideTargets[i] != null)
                slideTargets[i].anchoredPosition = hiddenPositions[i];
        }
    }

    void SetCompanionRootsActive(bool active)
    {
        if (slideTargets == null)
            return;

        RectTransform self = transform as RectTransform;
        for (int i = 0; i < slideTargets.Length; i++)
        {
            RectTransform target = slideTargets[i];
            if (target == null || target == self)
                continue;

            target.gameObject.SetActive(active);
        }
    }

    void ResolveSlideTargets()
    {
        var targets = new List<RectTransform>();
        RectTransform self = transform as RectTransform;
        if (self != null)
            targets.Add(self);

        Transform parent = transform.parent;
        if (parent != null)
        {
            Transform textCanvas = parent.Find("Text Canvas");
            if (textCanvas != null && textCanvas is RectTransform textRect &&
                !targets.Contains(textRect))
            {
                targets.Add(textRect);
            }
        }

        if (extraSlideTargets != null)
        {
            foreach (RectTransform extraTarget in extraSlideTargets)
            {
                if (extraTarget != null && !targets.Contains(extraTarget))
                    targets.Add(extraTarget);
            }
        }

        slideTargets = targets.ToArray();
    }

    void CacheSlidePositions()
    {
        if (slideTargets == null || slideTargets.Length == 0)
            return;

        shownPositions = new Vector2[slideTargets.Length];
        hiddenPositions = new Vector2[slideTargets.Length];

        for (int i = 0; i < slideTargets.Length; i++)
        {
            shownPositions[i] = slideTargets[i].anchoredPosition;
            hiddenPositions[i] = shownPositions[i] + Vector2.down * Mathf.Abs(hiddenOffsetY);
        }
    }

    void WireActionButton()
    {
        if (actionButton == null)
            actionButton = FindActionButtonInHierarchy();

        if (actionButton != null)
            actionButton.onClick.AddListener(HandleActionClicked);
    }

    Button FindActionButtonInHierarchy()
    {
        Transform searchRoot = transform.parent != null ? transform.parent : transform;
        Button[] buttons = searchRoot.GetComponentsInChildren<Button>(true);
        return buttons.Length > 0 ? buttons[0] : null;
    }

    void EnsureRootCanvasScale()
    {
        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null)
            return;

        RectTransform canvasRect = canvas.transform as RectTransform;
        if (canvasRect != null && canvasRect.localScale.sqrMagnitude < 0.0001f)
            canvasRect.localScale = Vector3.one;
    }

    static PlatformerSlideBar FindIntroBar()
    {
        PlatformerSlideBar[] bars = FindObjectsByType<PlatformerSlideBar>(FindObjectsSortMode.None);
        foreach (PlatformerSlideBar bar in bars)
        {
            if (bar != null && bar.barKind == BarKind.IntroInfo)
                return bar;
        }

        return null;
    }

    static void EnterBlocking()
    {
        blockingBarCount++;
    }

    static void ExitBlocking()
    {
        blockingBarCount = Mathf.Max(0, blockingBarCount - 1);
    }

    static void SetGameplayPaused(bool paused)
    {
        Time.timeScale = paused ? 0f : 1f;

        Clock clock = FindClock();
        if (clock == null)
            return;

        clock.SetRunning(!paused);
    }

    static Clock FindClock()
    {
        Clock[] clocks = FindObjectsByType<Clock>(FindObjectsSortMode.None);
        return clocks != null && clocks.Length > 0 ? clocks[0] : null;
    }

    void LoadStartScreen()
    {
        PlatformerSession.ResetAllPersistedRunState();
        SceneManager.LoadScene(startScreenSceneName);
    }

    static float EaseOutBack(float t)
    {
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;
        float f = t - 1f;
        return 1f + c3 * f * f * f + c1 * f * f;
    }
}
