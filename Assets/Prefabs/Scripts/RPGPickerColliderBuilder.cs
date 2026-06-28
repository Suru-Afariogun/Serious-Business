using System.Collections.Generic;
using TMPro;
using UnityEngine;

public static class RPGPickerColliderBuilder
{
    public static Collider2D ApplySpriteCollider(GameObject target, Sprite sprite, float padding = 0.2f)
    {
        if (target == null || sprite == null)
            return null;

        RemoveExistingColliders(target);

        if (TryApplyPolygonCollider(target, sprite, padding, out PolygonCollider2D polygonCollider))
            return polygonCollider;

        BoxCollider2D boxCollider = target.AddComponent<BoxCollider2D>();
        float pad = 1f + Mathf.Max(0f, padding);
        boxCollider.size = (Vector2)sprite.bounds.size * pad;
        boxCollider.offset = sprite.bounds.center;
        boxCollider.isTrigger = false;
        return boxCollider;
    }

    public static Collider2D ApplyTextCollider(GameObject target, TextMeshPro text, float padding = 0.2f)
    {
        if (target == null || text == null)
            return null;

        RemoveExistingColliders(target);
        text.ForceMeshUpdate();

        Bounds bounds = text.mesh != null ? text.mesh.bounds : new Bounds(Vector3.zero, Vector3.one * 1.2f);
        float pad = 1f + Mathf.Max(0f, padding);

        BoxCollider2D boxCollider = target.AddComponent<BoxCollider2D>();
        boxCollider.size = (Vector2)bounds.size * pad;
        boxCollider.offset = bounds.center;
        boxCollider.isTrigger = false;
        return boxCollider;
    }

    static bool TryApplyPolygonCollider(
        GameObject target,
        Sprite sprite,
        float padding,
        out PolygonCollider2D polygonCollider)
    {
        polygonCollider = null;

        int shapeCount = sprite.GetPhysicsShapeCount();
        if (shapeCount <= 0)
            return false;

        polygonCollider = target.AddComponent<PolygonCollider2D>();
        polygonCollider.isTrigger = false;

        for (int shapeIndex = 0; shapeIndex < shapeCount; shapeIndex++)
        {
            var path = new List<Vector2>();
            sprite.GetPhysicsShape(shapeIndex, path);

            if (padding > 0f)
                ExpandPath(path, padding);

            if (path.Count >= 3)
                polygonCollider.SetPath(shapeIndex, path);
        }

        return polygonCollider.pathCount > 0;
    }

    static void ExpandPath(List<Vector2> path, float padding)
    {
        if (path.Count == 0)
            return;

        Vector2 centroid = Vector2.zero;
        foreach (Vector2 point in path)
            centroid += point;

        centroid /= path.Count;

        for (int i = 0; i < path.Count; i++)
        {
            Vector2 direction = path[i] - centroid;
            if (direction.sqrMagnitude <= 0.000001f)
                path[i] += Vector2.right * padding;
            else
                path[i] += direction.normalized * padding;
        }
    }

    static void RemoveExistingColliders(GameObject target)
    {
        Collider2D[] colliders = target.GetComponents<Collider2D>();
        foreach (Collider2D collider in colliders)
        {
            if (collider != null)
                Object.Destroy(collider);
        }
    }
}
