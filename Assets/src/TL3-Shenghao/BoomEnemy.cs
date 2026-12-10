// Created for the Shrimp Game project.
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(EnemyController), typeof(EnemyHealth), typeof(Rigidbody2D))]
public class BoomEnemy : MonoBehaviour
{
    [Header("Explosion Settings")]
    [SerializeField, Min(0f)] private float explosionDelay = 1f;
    [SerializeField, Min(0.1f)] private float explosionRadius = 3f;
    [SerializeField, Min(1)] private int enemyDamage = 2;
    [SerializeField, Min(1)] private int playerDamage = 5;

    [SerializeField] private float triggerRadius = 0.8f;
    [Header("Warning and Effects")]
    [SerializeField, Min(0.01f)] private float flashInterval = 0.1f;
    [SerializeField] private Color warningColor = Color.red;
    [SerializeField] private GameObject explosionEffect;
    [SerializeField, Min(0.1f)] private float effectLifetime = 2f;
    [SerializeField] private AudioClip explosionSound;
    [SerializeField, Range(0f, 1f)] private float soundVolume = 0.7f;

    private EnemyController controller;
    private EnemyHealth health;
    private Rigidbody2D body;
    private SpriteRenderer spriteRenderer;
    private Animator animator;
    private Color originalColor;
    private bool hasExploded;
    private float countdown;
    private float flashTimer;
    private bool flashing;

    public bool IsArmed { get; private set; }

    private void Awake()
    {
        controller = GetComponent<EnemyController>();
        health = GetComponent<EnemyHealth>();
        body = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        animator = GetComponent<Animator>();
        if (spriteRenderer != null) originalColor = spriteRenderer.color;
        health.Died += Explode;
    }

    private void Start()
    {
        // The pool and placed-enemy activator normally assign this target.
        if (!controller.HasTarget)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null) controller.SetTarget(player.transform);
        }
    }

    private void OnDestroy()
    {
        if (health != null) health.Died -= Explode;
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (IsPlayer(collision.collider)) Arm();
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        if (IsPlayer(collision.collider)) Arm();
    }

    private bool IsPlayer(Collider2D other)
    {
        if (other == null || other.isTrigger) return false;
        Transform target = controller.Target;
        if (target != null && (other.transform == target || other.transform.IsChildOf(target)))
            return true;
        return other.CompareTag("Player") ||
            (other.attachedRigidbody != null && other.attachedRigidbody.CompareTag("Player"));
    }

    private void Arm()
    {
        if (IsArmed || hasExploded || health.IsDead) return;
        IsArmed = true;
        countdown = Mathf.Max(0f, explosionDelay);
        flashTimer = Mathf.Max(0.01f, flashInterval);
        flashing = true;
        if (spriteRenderer != null) spriteRenderer.color = warningColor;
        if (animator != null) animator.speed = 0f;
        controller.ChangeState(new BoomCountdownState(controller));
        controller.StopMoving();
        body.constraints = RigidbodyConstraints2D.FreezeAll;
    }

    private void Update()
    {
        if (!IsArmed || hasExploded || health.IsDead) return;
        countdown -= Time.deltaTime;
        if (countdown <= 0f)
        {
            // Use normal death path: loot, death events and removal are preserved.
            health.TakeDamage(health.HitsRemaining);
            return;
        }
        flashTimer -= Time.deltaTime;
        if (flashTimer <= 0f)
        {
            flashTimer = Mathf.Max(0.01f, flashInterval);
            flashing = !flashing;
            if (spriteRenderer != null)
                spriteRenderer.color = flashing ? warningColor : originalColor;
        }
    }

    // Runs on every death, including player attacks and other explosions.
    private void Explode()
    {
        if (hasExploded) return;
        hasExploded = true; // Guard before applying damage: chain reactions are safe.
        controller.EnterDeadState();
        controller.StopMoving();
        Vector2 center = body.position;
        Collider2D[] nearby = Physics2D.OverlapCircleAll(center, explosionRadius);
        HashSet<EnemyHealth> enemies = new HashSet<EnemyHealth>();
        bool playerInRange = false;
        foreach (Collider2D other in nearby)
        {
            if (other == null || other.isTrigger) continue;
            if (IsPlayer(other)) playerInRange = true;
            EnemyHealth targetHealth = other.GetComponentInParent<EnemyHealth>();
            if (targetHealth != null && targetHealth != health && !targetHealth.IsDead)
                enemies.Add(targetHealth);
        }

        if (explosionEffect != null)
        {
            GameObject effect = Instantiate(explosionEffect, center, Quaternion.identity);
            Destroy(effect, effectLifetime);
        }
        if (explosionSound != null)
            AudioSource.PlayClipAtPoint(explosionSound, transform.position, soundVolume);

        foreach (EnemyHealth targetHealth in enemies)
        {
            if (targetHealth != null && !targetHealth.IsDead)
                targetHealth.TakeDamage(enemyDamage);
        }
        if (playerInRange)
        {
            PlayerStats stats = PlayerStats.Shared;
            if (stats != null && !stats.IsDead)
                stats.ApplyHealthDamage(playerDamage, 0.5f);
        }
        Debug.Log($"{name}: exploded, affected {enemies.Count} enemies.", this);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, explosionRadius);
    }
}

// The original chase state is reused until actual player contact.
public class BoomCountdownState : EnemyState
{
    public BoomCountdownState(EnemyController enemy) : base(enemy) { }
    public override void Enter() => enemy.StopMoving();
    public override void Tick() => enemy.StopMoving();
    public override void FixedTick() => enemy.StopMoving();
}
