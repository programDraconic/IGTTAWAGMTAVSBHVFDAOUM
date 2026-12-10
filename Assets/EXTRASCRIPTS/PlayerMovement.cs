using UnityEngine;
using UnityEngine.InputSystem; // Required for the new Input System
using TL6.PlayerCore;

public class PlayerController : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 5f;

    private Rigidbody2D rb;
    private Animator animator;
    private Vector2 movementInput;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();
    }

    private void Update()
    {
        Vector2 movement = PhoneInput.Move;
        if (Keyboard.current != null)
        {
            // Check Horizontal Input (A/D or Left/Right Arrows)
            if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed)
                movement.x += 1f;
            if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed)
                movement.x -= 1f;

            // Check Vertical Input (W/S or Up/Down Arrows)
            if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed)
                movement.y += 1f;
            if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed)
                movement.y -= 1f;
        }

        // Normalize vector so diagonal movement isn't faster
        movement = Vector2.ClampMagnitude(movement, 1f);

        // Send parameters to Animator
        animator.SetFloat("MoveX", movement.x, 0.1f, Time.deltaTime);
        animator.SetFloat("MoveY", movement.y, 0.1f, Time.deltaTime);

        movementInput = movement;
    }

    private void FixedUpdate()
    {
        // Move the player using physics
        rb.MovePosition(rb.position + movementInput * CurrentSpeed() * Time.fixedDeltaTime);
    }

    // TL4's PlayerStats.MoveSpeed defaults to 5, which is this controller's moveSpeed,
    // so a stat of 5 = normal speed, 6 = 20% faster, 2.5 = half speed.
    // If the stat's default ever changes, change this 5f to match.
    private float CurrentSpeed()
    {
        return moveSpeed * Mathf.Max(0f, PlayerStats.Shared.MoveSpeed) / 5f;
    }
}
