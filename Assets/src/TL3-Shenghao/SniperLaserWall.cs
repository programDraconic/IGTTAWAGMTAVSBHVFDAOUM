
using UnityEngine;

[DefaultExecutionOrder(1000)]
public class SniperLaserWall : MonoBehaviour
{
    public Transform laserOrigin;
    public SpriteRenderer laserSprite;
    public LayerMask wallLayer;

    public float maxDistance = 20f;
    public bool reverseDirection = false;

    public float CurrentDistance { get; private set; }

    void LateUpdate()
    {
        if (laserOrigin == null ||
            laserSprite == null ||
            laserSprite.sprite == null)
            return;

        Transform laser = laserSprite.transform;
        // start point from laser
        Vector3 origin = laserOrigin.position;

        // Account for negative parent scale.
        Vector3 axis = laser.parent != null
            ? laser.parent.TransformVector(
                laser.localRotation * Vector3.right)
            : laser.localRotation * Vector3.right;
        // Direction for laser
        Vector2 direction = ((Vector2)axis).normalized;

        if (reverseDirection)
            direction = -direction;

        // Detect the first wall.
        RaycastHit2D hit = Physics2D.Raycast(
            origin,
            direction,
            maxDistance,
            wallLayer
        );
        // if hit the wall the laser length
        CurrentDistance = hit.collider != null
            ? hit.distance
            : maxDistance;

        // Calculate the correct sprite length.
        float spriteWidth =
            laserSprite.sprite.bounds.size.x;

        float axisScale = axis.magnitude;

        if (axisScale < 0.0001f || spriteWidth <= 0)
            return;

        Vector3 scale = laser.localScale;

        scale.x = CurrentDistance /
                  (spriteWidth * axisScale);

        laser.localScale = scale;

        // Keep one end connected to the gun.
        Vector3 center = origin +
            (Vector3)direction *
            (CurrentDistance / 2f);

        laser.position = center -
            laser.TransformVector(
                laserSprite.sprite.bounds.center);

        // Debug line.
        Debug.DrawRay(
            origin,
            direction * CurrentDistance,
            hit.collider != null
                ? Color.green
                : Color.red
        );
    }
}
