using System.Collections;
using UnityEngine;
using UnityEngine.UI;

[DefaultExecutionOrder(-50)]
public class RPGHUD : MonoBehaviour
{
    [Header("Scene Intro")]
    [SerializeField] float fadeInDuration = 0.5f;
    [SerializeField] float pickerDelayAfterFade = 0.3f;

    [Header("Item Picker")]
    [SerializeField] RectTransform itemPicker;
    [SerializeField] RPGItemPicker itemPickerController;
    [SerializeField] Vector2 itemPickerShownPosition = Vector2.zero;
    [SerializeField] Vector2 itemPickerHiddenPosition = new(0f, -900f);
    [SerializeField] float itemPickerSlideDuration = 0.45f;

    [Header("Trait Picker")]
    [SerializeField] RectTransform traitPicker;
    [SerializeField] RPGTraitPicker traitPickerController;
    [SerializeField] Vector2 traitPickerShownPosition = Vector2.zero;
    [SerializeField] Vector2 traitPickerHiddenPosition = new(0f, -900f);
    [SerializeField] float traitPickerSlideDuration = 0.45f;
    [SerializeField] float pickerHandoffDuration = 0.45f;

    [Header("Picker Layout")]
    [Tooltip("When on, the pickers use their scene positions as the shown positions for 1920x1080 layout.")]
    [SerializeField] bool useSceneLayoutForShownPositions = true;
    [Tooltip("How far below the shown position each picker slides when hidden. Uses reference resolution height when 0.")]
    [SerializeField] float hiddenSlideDistance = 0f;

    [Header("Action Picker")]
    [SerializeField] RPGActionPicker actionPickerController;

    [Header("Sequence")]
    [SerializeField] bool runPickerSequenceOnStart = true;

    Coroutine introRoutine;
    bool pickerLayoutCaptured;

    public RPGItemPicker ItemPicker => itemPickerController;
    public RPGTraitPicker TraitPicker => traitPickerController;
    public RPGActionPicker ActionPicker => actionPickerController;

    void Awake()
    {
        EnsureHudCanvasDisplay();
        ResolvePickerReferences();
        CapturePickerLayout();
        HidePickersImmediate();
    }

    void OnEnable()
    {
        GameDisplayAspect.DisplayApplied += HandleDisplayApplied;
    }

    void OnDisable()
    {
        GameDisplayAspect.DisplayApplied -= HandleDisplayApplied;
    }

    void HandleDisplayApplied()
    {
        EnsureHudCanvasDisplay();
        RefreshPickerHiddenPositions();
        HidePickersImmediate();
        StartCoroutine(RefreshPickersAfterDisplayFrame());
    }

    IEnumerator RefreshPickersAfterDisplayFrame()
    {
        yield return null;
        Canvas.ForceUpdateCanvases();

        itemPickerController?.RefreshClickTargetsAfterDisplayChange();
        traitPickerController?.RefreshClickTargetsAfterDisplayChange();
        actionPickerController?.RefreshClickTargetsAfterDisplayChange();
    }

    void ResolvePickerReferences()
    {
        if (itemPickerController == null && itemPicker != null)
            itemPickerController = itemPicker.GetComponent<RPGItemPicker>();

        if (traitPickerController == null && traitPicker != null)
            traitPickerController = traitPicker.GetComponent<RPGTraitPicker>();

        if (actionPickerController == null)
            actionPickerController = GetComponentInChildren<RPGActionPicker>(true);
    }

    void CapturePickerLayout()
    {
        if (itemPicker != null && useSceneLayoutForShownPositions && !pickerLayoutCaptured)
            itemPickerShownPosition = itemPicker.anchoredPosition;

        if (traitPicker != null && useSceneLayoutForShownPositions && !pickerLayoutCaptured)
            traitPickerShownPosition = traitPicker.anchoredPosition;

        pickerLayoutCaptured = true;
        RefreshPickerHiddenPositions();
    }

    void RefreshPickerHiddenPositions()
    {
        float slideDistance = ResolveHiddenSlideDistance();

        if (itemPicker != null)
            itemPickerHiddenPosition = itemPickerShownPosition + Vector2.down * slideDistance;

        if (traitPicker != null)
            traitPickerHiddenPosition = traitPickerShownPosition + Vector2.down * slideDistance;
    }

    void HidePickersImmediate()
    {
        if (itemPicker != null)
            itemPicker.anchoredPosition = itemPickerHiddenPosition;

        if (traitPicker != null)
            traitPicker.anchoredPosition = traitPickerHiddenPosition;
    }

    float ResolveHiddenSlideDistance()
    {
        if (hiddenSlideDistance > 0f)
            return hiddenSlideDistance;

        if (GameDisplayAspect.Instance != null)
            return GameDisplayAspect.Instance.ReferenceResolution.y;

        CanvasScaler scaler = GetComponent<CanvasScaler>();
        if (scaler != null && scaler.referenceResolution.y > 0f)
            return scaler.referenceResolution.y;

        RectTransform canvasRect = transform as RectTransform;
        if (canvasRect != null && canvasRect.rect.height > 0f)
            return canvasRect.rect.height;

        return 1080f;
    }

    void EnsureHudCanvasDisplay()
    {
        RectTransform canvasRect = transform as RectTransform;
        if (canvasRect != null && canvasRect.localScale.sqrMagnitude < 0.0001f)
            canvasRect.localScale = Vector3.one;

        CanvasScaler scaler = GetComponent<CanvasScaler>();
        if (scaler != null)
        {
            Vector2 referenceResolution = GameDisplayAspect.Instance != null
                ? GameDisplayAspect.Instance.ReferenceResolution
                : new Vector2(1920f, 1080f);

            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = referenceResolution;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
        }

        Canvas canvas = GetComponent<Canvas>();
        if (canvas != null && canvas.renderMode == RenderMode.ScreenSpaceCamera && canvas.worldCamera == null && Camera.main != null)
            canvas.worldCamera = Camera.main;

        Canvas.ForceUpdateCanvases();
    }

    void Start()
    {
        if (introRoutine != null)
            StopCoroutine(introRoutine);

        introRoutine = StartCoroutine(PlaySceneIntro());
    }

    IEnumerator PlaySceneIntro()
    {
        ScreenFade fade = ScreenFade.Instance;
        fade.SetBlackImmediate();
        yield return fade.FadeFromBlackRoutine(fadeInDuration);

        if (runPickerSequenceOnStart)
        {
            yield return new WaitForSecondsRealtime(pickerDelayAfterFade);
            yield return RunItemAndTraitPickerSequence();
            yield return RunActionPickerSequence();
        }

        introRoutine = null;
    }

    IEnumerator RunItemAndTraitPickerSequence()
    {
        bool usedItemPicker = false;

        if (itemPicker != null && itemPickerController != null &&
            Inventory.Instance.HasAnyAvailableItems())
        {
            usedItemPicker = true;
            itemPickerController.BeginSelection();
            yield return null;
            Canvas.ForceUpdateCanvases();
            itemPickerController.RefreshClickTargetsAfterDisplayChange();
            yield return SlideRect(itemPicker, itemPickerShownPosition, itemPickerSlideDuration);

            while (!itemPickerController.IsSelectionComplete)
                yield return null;

            itemPickerController.EndSelection();
        }
        else if (itemPickerController != null)
        {
            itemPickerController.MarkSkipped();
        }

        if (traitPicker == null || traitPickerController == null)
            yield break;

        traitPickerController.BeginSelection();
        yield return null;
        Canvas.ForceUpdateCanvases();
        traitPickerController.RefreshClickTargetsAfterDisplayChange();

        if (usedItemPicker && itemPicker != null)
        {
            yield return SlideRectsTogether(
                itemPicker,
                itemPickerHiddenPosition,
                traitPicker,
                traitPickerShownPosition,
                pickerHandoffDuration);
        }
        else
        {
            yield return SlideRect(traitPicker, traitPickerShownPosition, traitPickerSlideDuration);
        }

        while (!traitPickerController.IsSelectionComplete)
            yield return null;

        traitPickerController.EndSelection();
        yield return SlideRect(traitPicker, traitPickerHiddenPosition, traitPickerSlideDuration);
    }

    IEnumerator RunActionPickerSequence()
    {
        if (actionPickerController == null || itemPickerController == null)
            yield break;

        actionPickerController.BeginActionPhase(itemPickerController);
        yield return actionPickerController.PlayIntroAndRevealPockets();
    }

    IEnumerator SlideRect(RectTransform target, Vector2 destination, float duration)
    {
        if (target == null)
            yield break;

        Vector2 startPosition = target.anchoredPosition;
        float elapsed = 0f;
        duration = Mathf.Max(duration, 0.01f);

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float eased = EaseOutCubic(t);
            target.anchoredPosition = Vector2.LerpUnclamped(startPosition, destination, eased);
            yield return null;
        }

        target.anchoredPosition = destination;
    }

    IEnumerator SlideRectsTogether(
        RectTransform first,
        Vector2 firstDestination,
        RectTransform second,
        Vector2 secondDestination,
        float duration)
    {
        if (first == null && second == null)
            yield break;

        Vector2 firstStart = first != null ? first.anchoredPosition : firstDestination;
        Vector2 secondStart = second != null ? second.anchoredPosition : secondDestination;
        float elapsed = 0f;
        duration = Mathf.Max(duration, 0.01f);

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float eased = EaseOutCubic(Mathf.Clamp01(elapsed / duration));

            if (first != null)
                first.anchoredPosition = Vector2.LerpUnclamped(firstStart, firstDestination, eased);

            if (second != null)
                second.anchoredPosition = Vector2.LerpUnclamped(secondStart, secondDestination, eased);

            yield return null;
        }

        if (first != null)
            first.anchoredPosition = firstDestination;

        if (second != null)
            second.anchoredPosition = secondDestination;
    }

    static float EaseOutCubic(float t)
    {
        float f = t - 1f;
        return f * f * f + 1f;
    }
}
