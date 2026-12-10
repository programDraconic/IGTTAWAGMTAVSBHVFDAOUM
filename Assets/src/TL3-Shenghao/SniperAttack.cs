
// Created by ChatGPT for the Shrimp Game project.

using UnityEngine;

[RequireComponent(typeof(EnemyHealth))]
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
    public float cooldownTime = 3f;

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
        if (gunRotation == null)
        {
            gunRotation =
                GetComponentInChildren<SniperGunRotation>();
        }

        if (laserWall == null)
        {
            laserWall = GetComponent<SniperLaserWall>();
        }

        if (laserWall != null &&
            laserWall.laserSprite != null)
        {
            originalColor = laserWall.laserSprite.color;
        }

        FindPlayer();

        state = AttackState.Scanning;
        timer = 0f;

        if (gunRotation != null)
        {
            gunRotation.ResumeRotation();
        }
    }

    private void FindPlayer()
    {
        if (player != null &&
            player.gameObject.activeInHierarchy &&
            player.CompareTag("Player"))
        {
            return;
        }

        player = null;

        GameObject foundPlayer =
            GameObject.FindGameObjectWithTag("Player");

        if (foundPlayer != null)
        {
            player = foundPlayer.transform;
        }
    }

    private void LateUpdate()
    {
        var health = GetComponent<EnemyHealth>();
        if (health != null && health.IsDead)
        {
            if (gunRotation != null) gunRotation.PauseRotation();
            SetLaserVisible(false);
            return;
        }
        FindPlayer();

        if (laserWall == null ||
            laserWall.laserOrigin == null ||
            laserWall.laserSprite == null ||
            gunRotation == null)
        {
            return;
        }

        PlayerStats stats = PlayerStats.Shared;

        // Stop attacking after the player dies.
        if (stats == null || stats.IsDead)
        {
            if (gunRotation.IsRotating)
            {
                gunRotation.PauseRotation();
            }

            SetLaserVisible(false);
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
                        0.01f, flashInterval
                    );
                }

                // Fire after the warning period.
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
        if (player == null ||
            !player.gameObject.activeInHierarchy)
        {
            return false;
        }

        Vector2 origin =
            laserWall.laserOrigin.position;

        Transform laser =
            laserWall.laserSprite.transform;

        // Support mirrored shrimp sprites.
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

        // Detect the player around the laser.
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

            Transform target =
                hit.collider.transform;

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

            // Check whether a wall protects the player.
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

        // Stop gun movement.
        gunRotation.PauseRotation();

        timer = Mathf.Max(0f, warningTime);
        flashTimer = Mathf.Max(0.01f, flashInterval);

        laserVisible = true;
        SetLaserVisible(true);

        Debug.Log("[Sniper] Player detected!");
        Debug.Log("[Sniper] Warning started!");
    }

    private void Fire()
    {
        // Check again because the player may dodge.
        bool playerHit = PlayerOnLaser();

        // Enter cooldown before dealing damage.
        state = AttackState.Cooldown;
        timer = Mathf.Max(0f, cooldownTime);

        SetLaserVisible(false);

        if (playerHit)
        {
            PlayerStats stats = PlayerStats.Shared;

            if (stats != null && !stats.IsDead)
            {
                int previousHP = stats.Health;
                int maxHP = stats.MaxHealth;

                // Apply damage and obtain actual HP lost.
                int lostHP = stats.ApplyHealthDamage(
                    attackDamage,
                    0.5f
                );

                // Calculate HP before any stage restart.
                int remainingHP = Mathf.Max(
                    0,
                    previousHP - lostHP
                );

                Debug.Log(
                    "[Sniper] Attack Damage: " +
                    attackDamage +
                    " | Actual HP Lost: " + lostHP +
                    " | Player HP After Hit: " +
                    remainingHP + "/" + maxHP
                );

                if (lostHP > 0 && remainingHP == 0)
                {
                    Debug.Log(
                        "[Sniper] Player defeated."
                    );
                }
            }
        }
        else
        {
            Debug.Log("[Sniper] Attack missed!");
        }
    }

    private void ResumeScanning()
    {
        state = AttackState.Scanning;
        timer = 0f;

        laserVisible = true;
        SetLaserVisible(true);

        gunRotation.ResumeRotation();

        Debug.Log("[Sniper] Scanning resumed!");
    }

    private void SetLaserVisible(bool visible)
    {
        if (laserWall == null ||
            laserWall.laserSprite == null)
        {
            return;
        }

        Color color = originalColor;

        if (!visible)
        {
            color.a = 0f;
        }

        laserWall.laserSprite.color = color;
    }
}
