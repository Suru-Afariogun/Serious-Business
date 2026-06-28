using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class StartScreen : MonoBehaviour
{
    [Header("Scene")]
    [SerializeField] string platformingSceneName = "platforming mode";

    [Header("UI")]
    [SerializeField] Button startButton;

    [Header("Input Actions")]
    [Tooltip("Optional. Assign your Select action if it is separate from UI Submit. Mouse clicks and UI Submit on the focused button already call Start via the Button.")]
    [SerializeField] InputActionReference selectAction;

    [Tooltip("Assign your Quit action here.")]
    [SerializeField] InputActionReference quitAction;

    bool isLoading;

    void Awake()
    {
        if (startButton != null)
        {
            startButton.onClick.AddListener(LoadPlatformingScene);

            if (startButton.GetComponent<BouncyUIButton>() == null)
                startButton.gameObject.AddComponent<BouncyUIButton>();
        }
    }

    void OnEnable()
    {
        if (selectAction != null)
        {
            selectAction.action.performed += OnSelectPerformed;
            selectAction.action.Enable();
        }

        if (quitAction != null)
        {
            quitAction.action.performed += OnQuitPerformed;
            quitAction.action.Enable();
        }
    }

    void OnDisable()
    {
        if (selectAction != null)
            selectAction.action.performed -= OnSelectPerformed;

        if (quitAction != null)
            quitAction.action.performed -= OnQuitPerformed;
    }

    void OnSelectPerformed(InputAction.CallbackContext context)
    {
        if (!context.performed || startButton == null || !startButton.interactable)
            return;

        if (IsStartButtonActive())
            LoadPlatformingScene();
    }

    bool IsStartButtonActive()
    {
        BouncyUIButton bouncyButton = startButton.GetComponent<BouncyUIButton>();
        if (bouncyButton != null && bouncyButton.IsHighlighted)
            return true;

        return EventSystem.current != null
            && EventSystem.current.currentSelectedGameObject == startButton.gameObject;
    }

    public void LoadPlatformingScene()
    {
        if (isLoading)
            return;

        isLoading = true;
        GoodBeepSound.Play();
        PlatformerSession.ResetAllPersistedRunState();
        SceneManager.LoadScene(platformingSceneName);
    }

    void OnQuitPerformed(InputAction.CallbackContext context)
    {
        if (!context.performed)
            return;

        QuitGame();
    }

    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}

[RequireComponent(typeof(Button))]
public class BouncyUIButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
{
    [SerializeField] float highlightedScale = 1.12f;
    [SerializeField] float bounceDuration = 0.35f;

    Vector3 normalScale;
    Coroutine scaleRoutine;
    bool isHovered;
    bool isSelected;

    public bool IsHighlighted => isHovered || isSelected;

    void Awake()
    {
        normalScale = transform.localScale;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        isHovered = true;
        RefreshScale();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isHovered = false;
        RefreshScale();
    }

    public void OnSelect(BaseEventData eventData)
    {
        isSelected = true;
        RefreshScale();
    }

    public void OnDeselect(BaseEventData eventData)
    {
        isSelected = false;
        RefreshScale();
    }

    void RefreshScale()
    {
        Vector3 targetScale = (isHovered || isSelected)
            ? normalScale * highlightedScale
            : normalScale;

        if (scaleRoutine != null)
            StopCoroutine(scaleRoutine);

        scaleRoutine = StartCoroutine(AnimateScale(targetScale));
    }

    IEnumerator AnimateScale(Vector3 targetScale)
    {
        Vector3 startScale = transform.localScale;
        float elapsed = 0f;

        while (elapsed < bounceDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / bounceDuration);
            float eased = EaseOutBack(t);
            transform.localScale = Vector3.LerpUnclamped(startScale, targetScale, eased);
            yield return null;
        }

        transform.localScale = targetScale;
        scaleRoutine = null;
    }

    static float EaseOutBack(float t)
    {
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;
        float f = t - 1f;
        return 1f + c3 * f * f * f + c1 * f * f;
    }
}
