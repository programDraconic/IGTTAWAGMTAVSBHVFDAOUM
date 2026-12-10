using UnityEngine;
using UnityEngine.InputSystem;
using TL6.PlayerCore;

// Side-scrolling (run-and-gun) movement for S3-RunGun. NOT for the top-down
// stages: use your existing PlayerController there, and never put both on the
// same object (they would fight over the Rigidbody2D).
//
// Setup on the player:
//  - Rigidbody2D: Dynamic, Gravity Scale ~3, Freeze Rotation Z (Interpolate + Continuous help)
//  - a Collider2D (Capsule or Box) and the tag "Player"
//  - "Ground Layers" below = the layer(s) your floor and platforms are on
//    (keep the player itself off those layers)
//
// Animator parameters (all optional, only the ones that exist get set):
//   Speed (float 0..1), IsGrounded (bool), VelocityY (float), Jump (trigger)
[RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
public class PlayerMovement2D : MonoBehaviour
{
    [Header("Run")]
    [SerializeField] private float moveSpeed = 8f;
    [SerializeField] private float acceleration = 90f;
    [SerializeField] private float deceleration = 110f;
    [SerializeField, Range(0f, 1f)] private float airControl = 0.7f;   // share of acceleration while airborne

    [Header("Jump")]
    [SerializeField] private float jumpHeight = 3.2f;          // world units
    [SerializeField] private float coyoteTime = 0.1f;          // can still jump this long after leaving a ledge
    [SerializeField] private float jumpBufferTime = 0.12f;     // a jump pressed this early before landing still counts
    [SerializeField, Range(0f, 1f)] private float jumpCutMultiplier = 0.5f;   // releasing early = shorter hop
    [SerializeField] private float fallGravityMultiplier = 1.6f;
    [SerializeField] private float maxFallSpeed = 20f;

    [Header("Ground check")]
    [SerializeField] private LayerMask groundLayers = ~0;
    [SerializeField] private float groundCheckDistance = 0.06f;

    [Header("Facing")]
    [SerializeField] private bool spriteFacesRight = true;

    // For other scripts (weapons aim and fire in this direction).
    public int FacingDirection { get; private set; } = 1;     // 1 = right, -1 = left
    public bool IsGrounded { get; private set; }
    public bool InputEnabled { get; set; } = true;            // set false for death, cutscenes, dialogue

    private static readonly int SpeedId = Animator.StringToHash("Speed");
    private static readonly int GroundedId = Animator.StringToHash("IsGrounded");
    private static readonly int VelocityYId = Animator.StringToHash("VelocityY");
    private static readonly int JumpId = Animator.StringToHash("Jump");

    private Rigidbody2D rb;
    private Collider2D col;
    private Animator animator;
    private SpriteRenderer spriteRenderer;

    private bool hasSpeed, hasGrounded, hasVelocityY, hasJump;

    private ContactFilter2D groundFilter;
    private readonly Collider2D[] groundHits = new Collider2D[4];

    private float moveInput;
    private float jumpBuffer;
    private float coyote;
    private bool cutJump;
    private float jumpVelocity;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<Collider2D>();
        animator = GetComponent<Animator>();
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();

        rb.freezeRotation = true;
        if (rb.gravityScale <= 0f)
        {
            rb.gravityScale = 3f;
            Debug.LogWarning("PlayerMovement2D: Gravity Scale was 0 (a top-down setting). Set it to 3 for side-scrolling.");
        }

        // Zero friction so the player doesn't stick to walls while pressing into them.
        if (col.sharedMaterial == null)
            col.sharedMaterial = new PhysicsMaterial2D("PlayerNoFriction") { friction = 0f, bounciness = 0f };

        groundFilter = new ContactFilter2D();
        groundFilter.SetLayerMask(groundLayers);
        groundFilter.useTriggers = false;

        // v = sqrt(2 * g * h)
        jumpVelocity = Mathf.Sqrt(2f * Mathf.Abs(Physics2D.gravity.y * rb.gravityScale) * jumpHeight);

        CacheAnimatorParameters();
    }

    void Update()
    {
        bool canAct = InputEnabled && GameIsRunning();

        float horizontal = 0f;
        bool jumpPressed = false;
        bool jumpReleased = false;
        if (canAct) ReadInput(out horizontal, out jumpPressed, out jumpReleased);

        moveInput = horizontal;
        jumpBuffer = jumpPressed ? jumpBufferTime : Mathf.Max(0f, jumpBuffer - Time.deltaTime);
        if (jumpReleased) cutJump = true;

        UpdateFacing();
        UpdateAnimator();
    }

    void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;

        IsGrounded = CheckGrounded();
        coyote = IsGrounded ? coyoteTime : Mathf.Max(0f, coyote - dt);

        Vector2 v = rb.linearVelocity;

        // Horizontal: accelerate toward the target speed, brake when there's no input.
        float target = moveInput * CurrentSpeed();
        float rate = Mathf.Abs(target) > 0.01f ? acceleration : deceleration;
        if (!IsGrounded) rate *= airControl;
        v.x = Mathf.MoveTowards(v.x, target, rate * dt);

        // Jump (buffered press + coyote time), with a shorter hop if the button is released early.
        if (jumpBuffer > 0f && coyote > 0f)
        {
            v.y = jumpVelocity;
            jumpBuffer = 0f;
            coyote = 0f;
            if (hasJump) animator.SetTrigger(JumpId);
        }
        else if (cutJump)
        {
            if (v.y > 0f) v.y *= jumpCutMultiplier;
            cutJump = false;
        }

        // Falling feels better when it's a little heavier than rising.
        if (v.y < 0f)
            v.y += Physics2D.gravity.y * rb.gravityScale * (fallGravityMultiplier - 1f) * dt;
        v.y = Mathf.Max(v.y, -maxFallSpeed);

        rb.linearVelocity = v;
    }

    // ---------- Speed stat ----------

    // TL4's PlayerStats.MoveSpeed defaults to 5. This controller's own Move Speed is the
    // speed AT that baseline, so a stat of 5 = normal, 6 = 20% faster, 2.5 = half speed.
    // If the stat's default ever changes, change this one number to match.
    private const float StatBaseline = 5f;

    private float CurrentSpeed()
    {
        return moveSpeed * Mathf.Max(0f, PlayerStats.Shared.MoveSpeed) / StatBaseline;
    }

    // ---------- Input ----------

    // While the game isn't in a running state (pause, shop, countdown, level-up)
    // the player ignores input. With no run session at all (a lone test scene) it just works.
    private static bool GameIsRunning()
    {
        RunSessionRunner runner = RunSessionRunner.Instance;
        return runner == null || runner.Session.CurrentState.RunsSimulation;
    }

    private void ReadInput(out float horizontal, out bool jumpPressed, out bool jumpReleased)
    {
        horizontal = PhoneInput.Move.x;
        jumpPressed = PhoneInput.TakeJumpPress();
        jumpReleased = PhoneInput.TakeJumpRelease();

        Keyboard kb = Keyboard.current;
        if (kb != null)
        {
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) horizontal += 1f;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) horizontal -= 1f;

            jumpPressed |= kb.spaceKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame;
            jumpReleased |= kb.spaceKey.wasReleasedThisFrame || kb.wKey.wasReleasedThisFrame || kb.upArrowKey.wasReleasedThisFrame;
        }

        Gamepad pad = Gamepad.current;
        if (pad != null)
        {
            float stick = pad.leftStick.x.ReadValue();
            if (Mathf.Abs(stick) > 0.2f) horizontal += stick;

            jumpPressed |= pad.buttonSouth.wasPressedThisFrame;
            jumpReleased |= pad.buttonSouth.wasReleasedThisFrame;
        }

        horizontal = Mathf.Clamp(horizontal, -1f, 1f);
    }

    // ---------- Ground check ----------

    private bool CheckGrounded()
    {
        Bounds b = col.bounds;
        Vector2 center = new Vector2(b.center.x, b.min.y - groundCheckDistance * 0.5f);
        Vector2 size = new Vector2(b.size.x * 0.9f, groundCheckDistance);

        int count = Physics2D.OverlapBox(center, size, 0f, groundFilter, groundHits);
        for (int i = 0; i < count; i++)
        {
            if (groundHits[i] != col) return true;   // ignore our own collider
        }
        return false;
    }

    // ---------- Facing and animation ----------

    private void UpdateFacing()
    {
        if (moveInput > 0.01f) FacingDirection = 1;
        else if (moveInput < -0.01f) FacingDirection = -1;

        if (spriteRenderer != null)
            spriteRenderer.flipX = spriteFacesRight ? FacingDirection < 0 : FacingDirection > 0;
    }

    private void CacheAnimatorParameters()
    {
        if (animator == null || animator.runtimeAnimatorController == null) return;

        foreach (AnimatorControllerParameter p in animator.parameters)
        {
            if (p.name == "Speed" && p.type == AnimatorControllerParameterType.Float) hasSpeed = true;
            else if (p.name == "IsGrounded" && p.type == AnimatorControllerParameterType.Bool) hasGrounded = true;
            else if (p.name == "VelocityY" && p.type == AnimatorControllerParameterType.Float) hasVelocityY = true;
            else if (p.name == "Jump" && p.type == AnimatorControllerParameterType.Trigger) hasJump = true;
        }
    }

    private void UpdateAnimator()
    {
        if (animator == null) return;

        Vector2 v = rb.linearVelocity;
        if (hasSpeed) animator.SetFloat(SpeedId, Mathf.Clamp01(Mathf.Abs(v.x) / Mathf.Max(0.01f, CurrentSpeed())));
        if (hasGrounded) animator.SetBool(GroundedId, IsGrounded);
        if (hasVelocityY) animator.SetFloat(VelocityYId, v.y);
    }

    // Shows the ground check box in the Scene view when the player is selected.
    void OnDrawGizmosSelected()
    {
        Collider2D c = col != null ? col : GetComponent<Collider2D>();
        if (c == null) return;

        Bounds b = c.bounds;
        Gizmos.color = Color.green;
        Gizmos.DrawWireCube(
            new Vector3(b.center.x, b.min.y - groundCheckDistance * 0.5f, 0f),
            new Vector3(b.size.x * 0.9f, groundCheckDistance, 0f));
    }
}
