using UnityEngine;

// Reject authored spawn points whose enemy-sized footprint would overlap a wall.
public static class EnemySpawnSafety
{
    public static bool IsClear(EnemyController prefab, Transform point)
    {
        if (prefab == null || point == null) return false;
        var collider = prefab.GetComponent<Collider2D>();
        Vector2 size = Vector2.one;
        if (collider is CircleCollider2D circle) size = Vector2.one * circle.radius * 2f;
        else if (collider is BoxCollider2D box) size = box.size;
        else if (collider is CapsuleCollider2D capsule) size = capsule.size;
        Vector3 scale = prefab.transform.lossyScale;
        size = Vector2.Scale(size, new Vector2(Mathf.Abs(scale.x), Mathf.Abs(scale.y))) + Vector2.one * 0.1f;
        Vector3 offset = collider != null ? (Vector3)collider.offset : Vector3.zero;
        Vector2 center = point.position + point.rotation * Vector3.Scale(offset, scale);
        // Initial groups spawn in one frame; include the bodies just instantiated.
        Physics2D.SyncTransforms();
        foreach (var obstacle in Physics2D.OverlapBoxAll(center, size, point.eulerAngles.z))
        {
            if (obstacle == null || obstacle.isTrigger || !obstacle.enabled) continue;
            // Stacked enemies can push each other into nearby walls on the next physics step.
            var occupant = obstacle.GetComponentInParent<EnemyController>();
            if (occupant != null && occupant != prefab) return false;
            if (obstacle.gameObject.layer == LayerMask.NameToLayer("Wall")) return false;
            for (var parent = obstacle.transform; parent != null; parent = parent.parent)
                if (parent.name == "Map Walls" || parent.name.StartsWith("Left Walls on the map")) return false;
        }
        return true;
    }
}
