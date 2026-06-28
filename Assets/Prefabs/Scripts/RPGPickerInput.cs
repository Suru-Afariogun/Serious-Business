using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public static class RPGPickerInput
{
    public static bool WasPrimaryClickThisFrame()
    {
        return Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
    }

    public static bool TryGetHoveredTarget(Camera camera, Transform planeReference, out IRPGPickerClickable clickable)
    {
        clickable = null;

        if (Mouse.current == null || camera == null)
            return false;

        Vector2 screenPosition = Mouse.current.position.ReadValue();
        if (!IsScreenPositionInsideCamera(camera, screenPosition))
            return false;

        Vector2 worldPosition = ScreenToWorldPoint2D(camera, screenPosition, planeReference);
        return TryFindBestClickable(worldPosition, camera, out clickable);
    }

    public static bool TryGetClickedTarget(Camera camera, Transform planeReference, out IRPGPickerClickable clickable)
    {
        clickable = null;

        if (Mouse.current == null || !Mouse.current.leftButton.wasPressedThisFrame || camera == null)
            return false;

        Vector2 screenPosition = Mouse.current.position.ReadValue();
        if (!IsScreenPositionInsideCamera(camera, screenPosition))
            return false;

        Vector2 worldPosition = ScreenToWorldPoint2D(camera, screenPosition, planeReference);
        return TryFindBestClickable(worldPosition, camera, out clickable);
    }

    public static bool TryProcessClick(Camera camera, Transform planeReference, out IRPGPickerClickable clickable)
    {
        if (!TryGetClickedTarget(camera, planeReference, out clickable))
            return false;

        GoodBeepSound.Play();
        clickable.NotifyPickerClick();
        return true;
    }

    static bool IsScreenPositionInsideCamera(Camera camera, Vector2 screenPosition)
    {
        Rect pixelRect = camera.pixelRect;

        return screenPosition.x >= pixelRect.xMin &&
               screenPosition.x <= pixelRect.xMax &&
               screenPosition.y >= pixelRect.yMin &&
               screenPosition.y <= pixelRect.yMax;
    }

    static Vector2 ScreenToWorldPoint2D(Camera camera, Vector2 screenPosition, Transform planeReference)
    {
        Vector3 probe = screenPosition;
        probe.z = ResolveScreenDepth(camera, planeReference);
        return camera.ScreenToWorldPoint(probe);
    }

    static float ResolveScreenDepth(Camera camera, Transform planeReference)
    {
        if (planeReference != null)
            return camera.WorldToScreenPoint(planeReference.position).z;

        return Mathf.Abs(camera.transform.position.z);
    }

    static bool TryFindBestClickable(Vector2 worldPosition, Camera camera, out IRPGPickerClickable clickable)
    {
        clickable = null;

        float probeRadius = Mathf.Max(0.05f, camera.orthographicSize * 0.015f);
        Collider2D[] hits = Physics2D.OverlapCircleAll(worldPosition, probeRadius);

        if (hits == null || hits.Length == 0)
        {
            Collider2D pointHit = Physics2D.OverlapPoint(worldPosition);
            if (pointHit == null)
                return false;

            hits = new[] { pointHit };
        }

        IRPGPickerClickable bestClickable = null;
        int bestSortingOrder = int.MinValue;

        foreach (Collider2D hit in hits)
        {
            if (hit == null || !TryResolveClickable(hit, out IRPGPickerClickable candidate))
                continue;

            if (!candidate.IsClickEnabled)
                continue;

            int sortingOrder = GetSortingOrder(hit);
            if (sortingOrder >= bestSortingOrder)
            {
                bestSortingOrder = sortingOrder;
                bestClickable = candidate;
            }
        }

        clickable = bestClickable;
        return bestClickable != null;
    }

    static bool TryResolveClickable(Collider2D hit, out IRPGPickerClickable clickable)
    {
        clickable = null;
        if (hit == null)
            return false;

        if (hit.TryGetComponent(out clickable))
            return true;

        clickable = hit.GetComponentInParent<IRPGPickerClickable>();
        return clickable != null;
    }

    static int GetSortingOrder(Collider2D hit)
    {
        if (hit == null)
            return int.MinValue;

        if (hit.TryGetComponent(out SpriteRenderer spriteRenderer))
            return spriteRenderer.sortingOrder;

        spriteRenderer = hit.GetComponentInParent<SpriteRenderer>();
        if (spriteRenderer != null)
            return spriteRenderer.sortingOrder;

        if (hit.TryGetComponent(out TextMeshPro text))
            return text.sortingOrder;

        text = hit.GetComponentInParent<TextMeshPro>();
        return text != null ? text.sortingOrder : 0;
    }
}

public interface IRPGPickerClickable
{
    bool IsClickEnabled { get; }
    void NotifyPickerClick();
}
