using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class RPGInstructionText : MonoBehaviour
{
    [SerializeField] TMP_Text textComponent;
    [SerializeField] TMP_InputField inputField;
    [SerializeField] float charactersPerSecond = 28f;
    [SerializeField] float pauseBetweenLines = 0.9f;
    [SerializeField] float holdAfterTypingDuration = 1.35f;
    [SerializeField] float doubleClickWindow = 0.35f;

    Coroutine typingRoutine;
    string fullText = string.Empty;
    string lastCollectedInput = string.Empty;

    public bool IsTyping => typingRoutine != null;
    public float PauseBetweenLines => pauseBetweenLines;
    public string FullText => fullText;
    public string LastCollectedInput => lastCollectedInput;
    public TMP_Text TextComponent => textComponent;

    void Awake()
    {
        if (textComponent == null)
            textComponent = GetComponentInChildren<TMP_Text>(true);

        EnsureInputField();
        if (inputField != null)
            inputField.gameObject.SetActive(false);
    }

    public void ShowImmediate(string message)
    {
        StopTyping();
        HideInputField();
        fullText = message ?? string.Empty;

        if (textComponent != null)
            textComponent.text = fullText;
    }

    public Coroutine ShowTyped(string message)
    {
        StopTyping();
        HideInputField();
        fullText = message ?? string.Empty;
        typingRoutine = StartCoroutine(TypeRoutine(fullText));
        return typingRoutine;
    }

    public void SkipToEnd()
    {
        if (!IsTyping)
            return;

        StopTyping();

        if (textComponent != null)
            textComponent.text = fullText;
    }

    public IEnumerator WaitUntilFinishedTyping()
    {
        while (IsTyping)
            yield return null;

        if (holdAfterTypingDuration > 0f)
            yield return new WaitForSecondsRealtime(holdAfterTypingDuration);
    }

    public IEnumerator ShowTypedLines(IReadOnlyList<string> lines, float linePause = -1f)
    {
        if (lines == null || lines.Count == 0)
            yield break;

        float pause = linePause >= 0f ? linePause : pauseBetweenLines;

        for (int i = 0; i < lines.Count; i++)
        {
            ShowTyped(lines[i]);
            yield return WaitUntilFinishedTyping();

            if (i < lines.Count - 1)
                yield return new WaitForSecondsRealtime(pause);
        }
    }

    public IEnumerator CollectPlayerTextInput()
    {
        lastCollectedInput = string.Empty;
        EnsureInputField();

        if (inputField == null)
            yield break;

        inputField.gameObject.SetActive(true);
        inputField.text = string.Empty;
        inputField.Select();
        inputField.ActivateInputField();

        float lastClickTime = -1f;

        while (true)
        {
            if (WasEnterPressed())
            {
                lastCollectedInput = inputField.text.Trim();
                break;
            }

            if (WasDoubleClickOnTextBox(ref lastClickTime))
            {
                lastCollectedInput = inputField.text.Trim();
                break;
            }

            yield return null;
        }

        HideInputField();

        if (string.IsNullOrWhiteSpace(lastCollectedInput))
            lastCollectedInput = "...";
    }

    public IEnumerator WaitForPlayerConfirm()
    {
        float lastClickTime = -1f;

        while (true)
        {
            if (WasEnterPressed())
                yield break;

            if (WasDoubleClickOnTextBox(ref lastClickTime))
                yield break;

            yield return null;
        }
    }

    void EnsureInputField()
    {
        if (inputField != null || textComponent == null)
            return;

        Transform parent = textComponent.transform.parent != null
            ? textComponent.transform.parent
            : textComponent.transform;

        GameObject inputRoot = new GameObject("Joke Input Field", typeof(RectTransform));
        inputRoot.transform.SetParent(parent, false);

        RectTransform inputRect = inputRoot.GetComponent<RectTransform>();
        RectTransform textRect = textComponent.rectTransform;
        inputRect.anchorMin = textRect.anchorMin;
        inputRect.anchorMax = textRect.anchorMax;
        inputRect.offsetMin = textRect.offsetMin;
        inputRect.offsetMax = textRect.offsetMax;
        inputRect.localScale = Vector3.one;

        Image background = inputRoot.AddComponent<Image>();
        background.color = new Color(1f, 1f, 1f, 0.15f);

        inputField = inputRoot.AddComponent<TMP_InputField>();

        GameObject textArea = new GameObject("Text Area", typeof(RectTransform));
        textArea.transform.SetParent(inputRoot.transform, false);
        RectTransform textAreaRect = textArea.GetComponent<RectTransform>();
        textAreaRect.anchorMin = Vector2.zero;
        textAreaRect.anchorMax = Vector2.one;
        textAreaRect.offsetMin = new Vector2(8f, 4f);
        textAreaRect.offsetMax = new Vector2(-8f, -4f);

        GameObject placeholderObject = new GameObject("Placeholder", typeof(RectTransform));
        placeholderObject.transform.SetParent(textArea.transform, false);
        TMP_Text placeholder = placeholderObject.AddComponent<TextMeshProUGUI>();
        placeholder.text = "Type here...";
        placeholder.fontSize = textComponent.fontSize;
        placeholder.color = new Color(1f, 1f, 1f, 0.45f);
        placeholder.alignment = TextAlignmentOptions.MidlineLeft;
        RectTransform placeholderRect = placeholder.rectTransform;
        placeholderRect.anchorMin = Vector2.zero;
        placeholderRect.anchorMax = Vector2.one;
        placeholderRect.offsetMin = Vector2.zero;
        placeholderRect.offsetMax = Vector2.zero;

        GameObject entryObject = new GameObject("Text", typeof(RectTransform));
        entryObject.transform.SetParent(textArea.transform, false);
        TMP_Text entryText = entryObject.AddComponent<TextMeshProUGUI>();
        entryText.fontSize = textComponent.fontSize;
        entryText.color = textComponent.color;
        entryText.alignment = TextAlignmentOptions.MidlineLeft;
        RectTransform entryRect = entryText.rectTransform;
        entryRect.anchorMin = Vector2.zero;
        entryRect.anchorMax = Vector2.one;
        entryRect.offsetMin = Vector2.zero;
        entryRect.offsetMax = Vector2.zero;

        inputField.textViewport = textAreaRect;
        inputField.textComponent = entryText;
        inputField.placeholder = placeholder;
        inputField.lineType = TMP_InputField.LineType.SingleLine;
        inputField.gameObject.SetActive(false);
    }

    void HideInputField()
    {
        if (inputField != null)
            inputField.gameObject.SetActive(false);
    }

    bool WasEnterPressed()
    {
        if (Keyboard.current == null)
            return false;

        return Keyboard.current.enterKey.wasPressedThisFrame ||
               Keyboard.current.numpadEnterKey.wasPressedThisFrame;
    }

    bool WasDoubleClickOnTextBox(ref float lastClickTime)
    {
        if (Mouse.current == null || !Mouse.current.leftButton.wasPressedThisFrame)
            return false;

        if (!IsPointerOverTextBox())
            return false;

        float now = Time.unscaledTime;
        bool isDoubleClick = lastClickTime >= 0f && now - lastClickTime <= doubleClickWindow;
        lastClickTime = now;
        return isDoubleClick;
    }

    bool IsPointerOverTextBox()
    {
        if (textComponent == null)
            return false;

        Camera eventCamera = null;
        Canvas canvas = textComponent.GetComponentInParent<Canvas>();
        if (canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay)
            eventCamera = canvas.worldCamera;

        return RectTransformUtility.RectangleContainsScreenPoint(
            textComponent.rectTransform,
            Mouse.current.position.ReadValue(),
            eventCamera);
    }

    void StopTyping()
    {
        if (typingRoutine == null)
            return;

        StopCoroutine(typingRoutine);
        typingRoutine = null;
        TextBoxTypingSound.EndLine();
    }

    IEnumerator TypeRoutine(string message)
    {
        if (textComponent == null)
        {
            typingRoutine = null;
            yield break;
        }

        textComponent.text = string.Empty;
        float delay = 1f / Mathf.Max(charactersPerSecond, 1f);

        TextBoxTypingSound.BeginLine();

        foreach (char character in message)
        {
            textComponent.text += character;
            yield return new WaitForSecondsRealtime(delay);
        }

        TextBoxTypingSound.EndLine();
        typingRoutine = null;
    }
}
