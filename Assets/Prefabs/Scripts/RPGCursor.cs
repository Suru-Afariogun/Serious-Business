using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class RPGCursor : MonoBehaviour
{
    [Header("Cursor")]
    [SerializeField] Sprite cursorSprite;
    [SerializeField] float cursorScale = 10f;
    [SerializeField] Vector2 pivot = new(0.5f, 0.5f);
    [SerializeField] bool hideSystemCursor = true;

    Canvas canvas;
    RectTransform cursorTransform;
    Image cursorImage;

    void Awake()
    {
        canvas = GetComponentInParent<Canvas>();
        if (canvas == null)
            canvas = FindFirstObjectByType<Canvas>();

        EnsureCursorVisual();
    }

    void OnEnable()
    {
        if (hideSystemCursor)
            Cursor.visible = false;
    }

    void OnDisable()
    {
        Cursor.visible = true;
    }

    void LateUpdate()
    {
        if (cursorTransform == null || Mouse.current == null || canvas == null)
            return;

        cursorTransform.SetAsLastSibling();
        cursorTransform.localScale = Vector3.one * cursorScale;

        RectTransform canvasRect = canvas.transform as RectTransform;
        Camera eventCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        Vector2 screenPosition = Mouse.current.position.ReadValue();

        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
            canvasRect,
            screenPosition,
            eventCamera,
            out Vector2 localPoint))
        {
            cursorTransform.anchoredPosition = localPoint;
        }
    }

    void EnsureCursorVisual()
    {
        if (canvas == null)
            return;

        if (cursorTransform == null)
        {
            var cursorObject = new GameObject("RPG Cursor");
            cursorTransform = cursorObject.AddComponent<RectTransform>();
            cursorTransform.SetParent(canvas.transform, false);
            cursorTransform.anchorMin = Vector2.zero;
            cursorTransform.anchorMax = Vector2.zero;
            cursorTransform.pivot = pivot;

            cursorImage = cursorObject.AddComponent<Image>();
            cursorImage.raycastTarget = false;
        }

        if (cursorImage != null && cursorSprite != null)
            cursorImage.sprite = cursorSprite;
    }
}
