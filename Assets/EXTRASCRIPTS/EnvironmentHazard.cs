using UnityEngine;

// Spikes, lava, poison gas, saw blades, lasers... anything in the level that hurts
// the player and isn't an enemy. Put it on an object with a Collider2D.
//
//  - Collider with Is Trigger ticked: the player walks THROUGH it and gets hurt (lava, gas).
//  - Collider NOT a trigger: the player is blocked by it and hurt on touch (solid spikes).
//
// Works in top-down and side-scrolling stages. Damage goes through TL4's
// PlayerStats.Shared.TakeDamage, so armor, the HUD, saving and death handling
// (stage failed) all just work.
[RequireComponent(typeof(Collider2D))]
public class EnvironmentHazard : MonoBehaviour
{
    [SerializeField] private string playerTag = "Player";

    [Header("Damage")]
    [SerializeField] private int damage = 10;
    [SerializeField] private bool ignoreArmor = false;

    [Tooltip("Seconds before THIS hazard can hurt the player again while they stay in contact. " +
             "Use ~0.5 for spikes, ~0.25 for damage-over-time like lava.")]
    [SerializeField] private float repeatInterval = 0.75f;

    [Tooltip("Seconds of immunity after ANY hazard hits, so overlapping hazards can't stack hits.")]
    [SerializeField] private float sharedInvulnerability = 0.3f;

    [Header("Optional")]
    [Tooltip("Played when the player is hurt (leave empty for none).")]
    [SerializeField] private AudioSource hitSound;

    // Scaled time on purpose: cooldowns freeze with the game during pause / shop / level-up.
    private float nextHitTime;
    private static float globalNextHitTime;

    // Static values survive "Enter Play Mode without domain reload", so clear them.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        globalNextHitTime = 0f;
    }

    // ---- Trigger hazards (walk-through) ----
    void OnTriggerEnter2D(Collider2D other) { TryHurt(other); }
    void OnTriggerStay2D(Collider2D other) { TryHurt(other); }

    // ---- Solid hazards (blocked by them) ----
    void OnCollisionEnter2D(Collision2D collision) { TryHurt(collision.collider); }
    void OnCollisionStay2D(Collision2D collision) { TryHurt(collision.collider); }

    private void TryHurt(Collider2D other)
    {
        if (!other.CompareTag(playerTag)) return;

        float now = Time.time;
        if (now < nextHitTime || now < globalNextHitTime) return;

        nextHitTime = now + repeatInterval;
        globalNextHitTime = now + sharedInvulnerability;

        // Don't hurt the player while the game isn't running (countdown, pause, transitions).
        RunSessionRunner runner = RunSessionRunner.Instance;
        if (runner != null && !runner.Session.CurrentState.RunsSimulation) return;

        PlayerStats.Shared.TakeDamage(damage, ignoreArmor);

        if (hitSound != null) hitSound.Play();
    }
}