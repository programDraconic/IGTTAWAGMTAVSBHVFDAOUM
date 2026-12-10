
// Created by ChatGPT for the Shrimp Game project.

using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class EnemyController : MonoBehaviour
{
    [Header("Target")]
    [SerializeField] private Transform target;

    [Header("Movement")]
    [SerializeField, Min(0f)]
    private float moveSpeed = 2f;

    [Header("Attack Settings")]
    [SerializeField, Min(0f)]
    private float attackRange = 3f;

    [SerializeField, Min(0.01f)]
    private float attackCooldown = 1f;

    [SerializeField, Min(1)]
    private int attackDamage = 5;

    [Header("Debug Status")]
    [SerializeField] private string currentStateName;
    [SerializeField] private float distanceToPlayer;
    [SerializeField] private bool playerInAttackRange;

    private const float FacingDeadZone = 0.05f;

    private Rigidbody2D rb;
    private SpriteRenderer enemySprite;
    private EnemyState currentState;
    private BoomEnemy boomEnemy;

    public bool IsBoomEnemy => boomEnemy != null && boomEnemy.isActiveAndEnabled;
    public bool IsMovementLocked => IsBoomEnemy && boomEnemy.IsArmed;

    private float nextAttackTime =
        float.NegativeInfinity;

    public Transform Target => target;
    public float MoveSpeed => moveSpeed;
    public float AttackRange => attackRange;
    public float AttackCooldown => attackCooldown;
    public int AttackDamage => attackDamage;

    public bool IsDead { get; private set; }

    public bool HasTarget =>
        target != null &&
        target.gameObject.activeInHierarchy;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        enemySprite = GetComponent<SpriteRenderer>();
        boomEnemy = GetComponent<BoomEnemy>();

        rb.gravityScale = 0f;
        rb.freezeRotation = true;
    }

    private void OnEnable()
    {
        IsDead = false;
        nextAttackTime = float.NegativeInfinity;

        ChangeState(new EnemyChaseState(this));
    }

    private void Update()
    {
        UpdateDebugStatus();

        currentState?.Tick();

        UpdateFacing();
    }

    private void FixedUpdate()
    {
        currentState?.FixedTick();
    }

    private void UpdateDebugStatus()
    {
        currentStateName = currentState != null
            ? currentState.GetType().Name
            : "None";

        if (HasTarget)
        {
            distanceToPlayer = Vector2.Distance(
                rb.position,
                (Vector2)target.position
            );

            playerInAttackRange =
                IsTargetInAttackRange();
        }
        else
        {
            distanceToPlayer = -1f;
            playerInAttackRange = false;
        }
    }

    private void UpdateFacing()
    {
        if (IsDead || IsMovementLocked || !HasTarget || enemySprite == null)
            return;

        float differenceX =
            target.position.x - transform.position.x;

        if (Mathf.Abs(differenceX) <= FacingDeadZone)
            return;

        enemySprite.flipX = differenceX > 0f;
    }

    public void SetTarget(Transform newTarget)
    {
        target = newTarget;
    }

    public void ChangeState(EnemyState nextState)
    {
        if (nextState == null ||
            nextState == currentState)
            return;

        if (IsDead && !(nextState is EnemyDeadState))
            return;

        currentState?.Exit();

        currentState = nextState;
        currentStateName = nextState.GetType().Name;

        currentState.Enter();
    }

    public bool IsTargetInAttackRange()
    {
        // Boom enemies chase until actual collider contact, not melee range.
        if (IsBoomEnemy || IsDead || !HasTarget)
            return false;

        Vector2 offset =
            (Vector2)target.position - rb.position;

        return offset.sqrMagnitude <=
               attackRange * attackRange;
    }

    public void MoveTowardsTarget()
    {
        if (IsDead || IsMovementLocked || !HasTarget)
        {
            StopMoving();
            return;
        }

        Vector2 direction =
            (Vector2)target.position - rb.position;

        rb.linearVelocity =
            direction.normalized * moveSpeed;
    }

    public void StopMoving()
    {
        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
        }
    }

    public bool TryAttackTarget()
    {
        // Check whether the enemy can attack.
        if (IsBoomEnemy || IsDead ||
            !isActiveAndEnabled ||
            !HasTarget ||
            !IsTargetInAttackRange())
        {
            return false;
        }

        // Check attack cooldown.
        if (Time.time < nextAttackTime)
            return false;

        PlayerStats stats = PlayerStats.Shared;

        if (stats == null || stats.IsDead)
            return false;

        // Start attack cooldown.
        nextAttackTime = Time.time +
            Mathf.Max(0.01f, attackCooldown);

        int previousHP = stats.Health;
        int maxHP = stats.MaxHealth;

        // Apply damage and obtain actual HP lost.
        int lostHP = stats.ApplyHealthDamage(
            attackDamage,
            0.5f
        );

        // Calculate HP before any stage restart.
        int remainingHP =
            Mathf.Max(0, previousHP - lostHP);

        Debug.Log(
            "[Normal Enemy] Attack Damage: " +
            attackDamage +
            " | Actual HP Lost: " + lostHP +
            " | Player HP After Hit: " +
            remainingHP + "/" + maxHP
        );

        if (lostHP > 0 && remainingHP == 0)
        {
            Debug.Log(
                "[Normal Enemy] Player defeated."
            );
        }

        return true;
    }

    public void EnterDeadState()
    {
        if (IsDead)
            return;

        IsDead = true;

        ChangeState(new EnemyDeadState(this));
    }

    private void OnDisable()
    {
        currentState?.Exit();
        currentState = null;

        StopMoving();
    }

    // Display attack range in Scene view.
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;

        Vector3 center = transform.position;

        if (Application.isPlaying && rb != null)
        {
            center = rb.position;
        }

        Gizmos.DrawWireSphere(center, attackRange);

        if (target != null)
        {
            Gizmos.color = Color.yellow;

            Gizmos.DrawLine(
                center,
                target.position
            );
        }
    }
}
