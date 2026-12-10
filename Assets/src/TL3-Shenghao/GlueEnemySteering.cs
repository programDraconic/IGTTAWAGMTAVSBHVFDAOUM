using UnityEngine;

namespace BuildGlue
{
    // Wall sliding for chasing enemies. TL3's EnemyController moves in a straight line at the player and
    // sets its velocity every physics step, so it gets pinned on walls. This runs right AFTER it
    // (DefaultExecutionOrder) and, when a wall is directly ahead, redirects the velocity along the wall.
    // If the enemy still barely moves, it flips the side it slides to and sidesteps for a moment.
    // Only static geometry counts as a wall (walls, tilemaps); the player, enemies and projectiles don't.
    // The spawner adds this automatically.
    [DefaultExecutionOrder(100)]
    [RequireComponent(typeof(Rigidbody2D))]
    public class GlueEnemySteering : MonoBehaviour
    {
        [SerializeField, Min(0.1f)] private float lookAhead = 0.8f;
        [SerializeField, Min(0.1f)] private float stuckCheckSeconds = 0.4f;
        [SerializeField, Min(0.1f)] private float sidestepSeconds = 0.6f;

        private EnemyController controller;
        private Rigidbody2D body;
        private Collider2D bodyCollider;
        private ContactFilter2D filter;
        private readonly RaycastHit2D[] hits = new RaycastHit2D[8];

        private float slideSign = 1f;
        private Vector2 checkPosition;
        private float checkTimer;
        private float sidestepTimer;

        private void Awake()
        {
            controller = GetComponent<EnemyController>();
            body = GetComponent<Rigidbody2D>();
            bodyCollider = GetComponent<Collider2D>();

            filter = new ContactFilter2D();
            filter.NoFilter();
            filter.useTriggers = false;

            slideSign = Random.value < 0.5f ? 1f : -1f;
        }

        private void OnEnable()
        {
            if (body != null) checkPosition = body.position;
            checkTimer = 0f;
            sidestepTimer = 0f;
        }

        private void FixedUpdate()
        {
            if (controller == null || controller.IsDead || !controller.HasTarget) return;
            if (controller.IsMovementLocked)
            {
                controller.StopMoving();
                return;
            }

            if (controller.IsTargetInAttackRange())
            {
                checkPosition = body.position;
                checkTimer = 0f;
                sidestepTimer = 0f;
                return;
            }

            float speed = controller.MoveSpeed;
            if (speed <= 0f) return;

            Vector2 toTarget = (Vector2)controller.Target.position - body.position;
            if (toTarget.sqrMagnitude < 0.0001f) return;
            Vector2 direction = toTarget.normalized;

            // Barely moved while chasing? Flip sides and sidestep for a moment.
            checkTimer += Time.fixedDeltaTime;
            if (checkTimer >= stuckCheckSeconds)
            {
                float moved = (body.position - checkPosition).magnitude;
                if (sidestepTimer <= 0f && moved < speed * checkTimer * 0.25f)
                {
                    slideSign = -slideSign;
                    sidestepTimer = sidestepSeconds;
                }
                checkPosition = body.position;
                checkTimer = 0f;
            }

            if (sidestepTimer > 0f)
            {
                sidestepTimer -= Time.fixedDeltaTime;
                body.linearVelocity = Vector2.Perpendicular(direction) * slideSign * speed;
                return;
            }

            RaycastHit2D wall;
            if (!FindWall(direction, out wall)) return;     // clear path: leave the controller's velocity alone

            Vector2 tangent = Vector2.Perpendicular(wall.normal);
            float along = Vector2.Dot(tangent, direction);
            float side = Mathf.Abs(along) < 0.15f ? slideSign : Mathf.Sign(along);   // head-on: use our side
            Vector2 slide = (tangent * side + direction * 0.15f).normalized;
            body.linearVelocity = slide * speed;
        }

        private bool FindWall(Vector2 direction, out RaycastHit2D wall)
        {
            wall = default(RaycastHit2D);

            float radius = 0.3f;
            if (bodyCollider != null)
            {
                Vector3 extents = bodyCollider.bounds.extents;
                radius = Mathf.Max(0.05f, Mathf.Min(extents.x, extents.y) * 0.9f);
            }

            int count = Physics2D.CircleCast(body.position, radius, direction, filter, hits, lookAhead);
            float nearest = float.MaxValue;
            bool found = false;

            for (int i = 0; i < count; i++)
            {
                Collider2D other = hits[i].collider;
                if (other == null || other == bodyCollider || other.isTrigger) continue;

                // Dynamic bodies (player, other enemies, bullets) are not walls.
                Rigidbody2D otherBody = other.attachedRigidbody;
                if (otherBody != null && otherBody.bodyType != RigidbodyType2D.Static) continue;

                if (hits[i].distance < nearest)
                {
                    nearest = hits[i].distance;
                    wall = hits[i];
                    found = true;
                }
            }
            return found;
        }
    }
}
