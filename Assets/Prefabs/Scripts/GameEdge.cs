using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(BoxCollider2D))]
public class GameEdge : MonoBehaviour
{
    public enum EdgeSide
    {
        Left,
        Right
    }

    static readonly List<GameEdge> RegisteredEdges = new();

    [SerializeField] EdgeSide side;
    [SerializeField] bool autoAssignSide = true;

    BoxCollider2D edgeCollider;

    public EdgeSide Side => side;

    void Awake()
    {
        edgeCollider = GetComponent<BoxCollider2D>();
        edgeCollider.isTrigger = true;
    }

    void OnEnable()
    {
        if (!RegisteredEdges.Contains(this))
            RegisteredEdges.Add(this);

        RefreshEdgeSides();
    }

    void OnDisable()
    {
        RegisteredEdges.Remove(this);
    }

    public float GetInnerBoundaryX()
    {
        if (edgeCollider == null)
            edgeCollider = GetComponent<BoxCollider2D>();

        Bounds bounds = edgeCollider.bounds;
        return side == EdgeSide.Left ? bounds.max.x : bounds.min.x;
    }

    public static bool TryGetBounds(out Bounds bounds)
    {
        if (!TryGetPlayableBounds(out float minX, out float maxX, out float minY, out float maxY))
        {
            bounds = default;
            return false;
        }

        Vector3 center = new((minX + maxX) * 0.5f, (minY + maxY) * 0.5f, 0f);
        Vector3 size = new(maxX - minX, maxY - minY, 0f);
        bounds = new Bounds(center, size);
        return true;
    }

    public static bool TryGetPlayableBounds(out float minX, out float maxX, out float minY, out float maxY)
    {
        minX = maxX = minY = maxY = 0f;

        if (RegisteredEdges.Count < 2)
            return false;

        RefreshEdgeSides();

        GameEdge leftEdge = null;
        GameEdge rightEdge = null;

        foreach (GameEdge edge in RegisteredEdges)
        {
            if (edge.side == EdgeSide.Left)
                leftEdge = edge;

            if (edge.side == EdgeSide.Right)
                rightEdge = edge;
        }

        if (leftEdge == null || rightEdge == null)
            return false;

        minX = leftEdge.GetInnerBoundaryX();
        maxX = rightEdge.GetInnerBoundaryX();

        Bounds leftBounds = leftEdge.edgeCollider.bounds;
        Bounds rightBounds = rightEdge.edgeCollider.bounds;
        minY = Mathf.Min(leftBounds.min.y, rightBounds.min.y);
        maxY = Mathf.Max(leftBounds.max.y, rightBounds.max.y);

        return minX < maxX;
    }

    static void RefreshEdgeSides()
    {
        if (RegisteredEdges.Count < 2)
            return;

        RegisteredEdges.Sort((a, b) => a.transform.position.x.CompareTo(b.transform.position.x));

        for (int i = 0; i < RegisteredEdges.Count; i++)
        {
            GameEdge edge = RegisteredEdges[i];

            if (!edge.autoAssignSide)
                continue;

            if (i == 0)
                edge.side = EdgeSide.Left;
            else if (i == RegisteredEdges.Count - 1)
                edge.side = EdgeSide.Right;
        }
    }

    public static Vector3 ClampCameraPosition(Vector3 cameraPosition, UnityEngine.Camera cameraComponent)
    {
        if (!TryGetPlayableBounds(out float minX, out float maxX, out float minY, out float maxY)
            || cameraComponent == null
            || !cameraComponent.orthographic)
            return cameraPosition;

        float halfHeight = cameraComponent.orthographicSize;
        float halfWidth = halfHeight * cameraComponent.aspect;

        float clampMinX = minX + halfWidth;
        float clampMaxX = maxX - halfWidth;
        float clampMinY = minY + halfHeight;
        float clampMaxY = maxY - halfHeight;

        if (clampMinX > clampMaxX)
            cameraPosition.x = (minX + maxX) * 0.5f;
        else
            cameraPosition.x = Mathf.Clamp(cameraPosition.x, clampMinX, clampMaxX);

        if (clampMinY > clampMaxY)
            cameraPosition.y = (minY + maxY) * 0.5f;
        else
            cameraPosition.y = Mathf.Clamp(cameraPosition.y, clampMinY, clampMaxY);

        return cameraPosition;
    }

    public static Vector2 ClampPlayerPosition(Vector2 worldPosition, Vector2 margin)
    {
        if (!TryGetPlayableBounds(out float minX, out float maxX, out _, out _))
            return worldPosition;

        return new Vector2(
            Mathf.Clamp(worldPosition.x, minX + margin.x, maxX - margin.x),
            worldPosition.y);
    }

    public static Vector2 ClampPositionToCamera(Vector2 worldPosition, UnityEngine.Camera cameraComponent, Vector2 margin)
    {
        if (cameraComponent == null || !cameraComponent.orthographic)
            return worldPosition;

        Vector3 bottomLeft = cameraComponent.ViewportToWorldPoint(new Vector3(0f, 0f, 0f));
        Vector3 topRight = cameraComponent.ViewportToWorldPoint(new Vector3(1f, 1f, 0f));

        float minX = bottomLeft.x + margin.x;
        float maxX = topRight.x - margin.x;
        float minY = bottomLeft.y + margin.y;
        float maxY = topRight.y - margin.y;

        return new Vector2(
            Mathf.Clamp(worldPosition.x, minX, maxX),
            Mathf.Clamp(worldPosition.y, minY, maxY));
    }

#if UNITY_EDITOR
    void OnValidate()
    {
        edgeCollider = GetComponent<BoxCollider2D>();
        if (edgeCollider != null)
            edgeCollider.isTrigger = true;
    }

    void OnDrawGizmos()
    {
        BoxCollider2D collider = GetComponent<BoxCollider2D>();
        if (collider == null)
            return;

        Bounds bounds = collider.bounds;
        Gizmos.color = side == EdgeSide.Right
            ? new Color(1f, 0.2f, 0.2f, 0.35f)
            : new Color(1f, 0.45f, 0f, 0.35f);

        Gizmos.DrawCube(bounds.center, bounds.size);
        Gizmos.color = side == EdgeSide.Right
            ? new Color(1f, 0.2f, 0.2f, 1f)
            : new Color(1f, 0.45f, 0f, 1f);
        Gizmos.DrawWireCube(bounds.center, bounds.size);

        float boundaryX = side == EdgeSide.Left ? bounds.max.x : bounds.min.x;
        Vector3 lineStart = new(boundaryX, bounds.min.y, 0f);
        Vector3 lineEnd = new(boundaryX, bounds.max.y, 0f);
        Gizmos.DrawLine(lineStart, lineEnd);
    }
#endif
}
