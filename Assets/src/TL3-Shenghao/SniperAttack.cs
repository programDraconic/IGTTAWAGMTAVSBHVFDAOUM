
// Created by ChatGPT for the Shrimp Game project.
using UnityEngine;
using UnityEngine.Events;

[DefaultExecutionOrder(1100)]
public class SniperAttack : MonoBehaviour
{
    [Header("References")]
    public SniperGunRotation gunRotation;
    public SniperLaserWall laserWall;
    public Transform player;

    [Header("Attack Settings")]
    public int attackDamage = 25;
    public float detectionRadius = 1f;
    public float warningTime = 1.5f;
    public float flashInterval = 0.15f;
    public float cooldownTime = 2f;

    [Header("Damage Event")]
    public UnityEvent<int> onPlayerHit;

    public enum AttackState
    {
        Scanning,
        Warning,
        Cooldown
    }

    [Header("Current Status")]
    [SerializeField]
    private AttackState state = AttackState.Scanning;

    [SerializeField]
    private float timer;

    private float flashTimer;
    private bool laserVisible = true;
    private Color originalColor;

    private void Start()
    {
        if (laserWall != null &&
            laserWall.laserSprite != null)
        {
            originalColor = laserWall.laserSprite.color;
        }

        if (gunRotation != null)
        {
            gunRotation.ResumeRotation();
        }
    }

    private void LateUpdate()
    {
        if (laserWall == null ||
            laserWall.laserOrigin == null ||
            laserWall.laserSprite == null ||
            gunRotation == null ||
            player == null)
        {
            return;
        }

        switch (state)
        {
            case AttackState.Scanning:

                if (PlayerOnLaser())
                {
                    BeginWarning();
                }

                break;

            case AttackState.Warning:

                timer -= Time.deltaTime;
                flashTimer -= Time.deltaTime;

                // Flash the warning laser.
                if (flashTimer <= 0f)
                {
                    laserVisible = !laserVisible;

                    SetLaserVisible(laserVisible);

                    flashTimer = Mathf.Max(
                        0.01f, flashInterval);
                }

                // Attack after the warning.
                if (timer <= 0f)
                {
                    Fire();
                }

                break;

            case AttackState.Cooldown:

                timer -= Time.deltaTime;

                if (timer <= 0f)
                {
                    ResumeScanning();
                }

                break;
        }
    }

    private bool PlayerOnLaser()
    {
        Vector2 origin =
            laserWall.laserOrigin.position;

        Transform laser =
            laserWall.laserSprite.transform;

        // Support mirrored sniper sprites.
        Vector3 axis = laser.parent != null
            ? laser.parent.TransformVector(
                laser.localRotation * Vector3.right)
            : laser.localRotation * Vector3.right;

        Vector2 direction =
            ((Vector2)axis).normalized;

        if (laserWall.reverseDirection)
        {
            direction = -direction;
        }

        // Detect the first wall.
        RaycastHit2D wallHit = Physics2D.Raycast(
            origin,
            direction,
            laserWall.maxDistance,
            laserWall.wallLayer
        );

        float distance = wallHit.collider != null
            ? wallHit.distance
            : laserWall.maxDistance;

        if (distance <= 0f)
            return false;

        // Detect the player.
        RaycastHit2D[] hits = Physics2D.CircleCastAll(
            origin,
            Mathf.Max(0f, detectionRadius),
            direction,
            distance
        );

        foreach (RaycastHit2D hit in hits)
        {
            if (hit.collider == null)
                continue;

            Transform target = hit.collider.transform;

            if (target != player &&
                !target.IsChildOf(player))
            {
                continue;
            }

            Vector2 targetPoint =
                hit.collider.ClosestPoint(hit.centroid);

            Vector2 toPlayer = targetPoint - origin;

            float forwardDistance =
                Vector2.Dot(toPlayer, direction);

            if (forwardDistance < 0f ||
                forwardDistance > distance)
            {
                continue;
            }

            // Do not attack through walls.
            RaycastHit2D blockingWall = Physics2D.Raycast(
                origin,
                toPlayer.normalized,
                toPlayer.magnitude,
                laserWall.wallLayer
            );

            if (blockingWall.collider != null)
                continue;

            Debug.DrawLine(
                origin,
                targetPoint,
                Color.yellow
            );

            return true;
        }

        return false;
    }

    private void BeginWarning()
    {
        state = AttackState.Warning;

        // Stop the gun immediately.
        gunRotation.PauseRotation();

        timer = warningTime;
        flashTimer = flashInterval;

        laserVisible = true;
        SetLaserVisible(true);

        Debug.Log("Sniper: Player detected!");
        Debug.Log("Sniper: Warning started!");
    }

    private void Fire()
    {
        // Check again because the player may dodge.
        if (PlayerOnLaser())
        {
            onPlayerHit?.Invoke(attackDamage);

            Debug.Log(
                "Sniper: Player hit! Damage: "
                + attackDamage
            );
        }
        else
        {
            Debug.Log("Sniper: Attack missed!");
        }

        state = AttackState.Cooldown;
        timer = cooldownTime;

        // Gun remains stationary during cooldown.
        SetLaserVisible(false);
    }

    private void ResumeScanning()
    {
        state = AttackState.Scanning;
        timer = 0f;

        laserVisible = true;
        SetLaserVisible(true);

        // Resume the original scanning movement.
        gunRotation.ResumeRotation();

        Debug.Log("Sniper: Scanning resumed!");
    }

    private void SetLaserVisible(bool visible)
    {
        Color color = originalColor;

        if (!visible)
        {
            color.a = 0f;
        }

        laserWall.laserSprite.color = color;
    }
}
