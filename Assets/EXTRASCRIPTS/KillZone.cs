using UnityEngine;

// A trigger that kills the player when they fall out of the level (the void).
// Put it on a wide, thick trigger collider BELOW the lowest platform.
//
// In a real run it reports the stage as failed, and the flow decides what that
// means (RunGun / Combat: run over; Tutorial: retry). In a lone test scene with
// no RuntimeEnvironment, it moves the player back to Respawn Point instead.
[RequireComponent(typeof(Collider2D))]
public class KillZone : MonoBehaviour
{
    [SerializeField] private string playerTag = "Player";

    [Tooltip("Optional: enemies, bullets, etc. on these layers are destroyed when they fall in, so they don't fall forever.")]
    [SerializeField] private LayerMask destroyLayers;

    [Tooltip("Only used when no RuntimeEnvironment is loaded (testing a scene on its own).")]
    [SerializeField] private Transform respawnPoint;

    private bool fired;

    void Reset()
    {
        GetComponent<Collider2D>().isTrigger = true;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag(playerTag))
        {
            KillPlayer(other);
            return;
        }

        if (((1 << other.gameObject.layer) & destroyLayers.value) != 0)
        {
            Rigidbody2D body = other.attachedRigidbody;
            Destroy(body != null ? body.gameObject : other.gameObject);
        }
    }

    // Stay as well as Enter: if the stage change was refused (e.g. a scene change was
    // already in progress), the player is still inside and we simply try again.
    void OnTriggerStay2D(Collider2D other)
    {
        if (other.CompareTag(playerTag)) KillPlayer(other);
    }

    private void KillPlayer(Collider2D player)
    {
        if (fired) return;

        SceneFlow flow = SceneFlow.Instance;
        if (flow == null || flow.CurrentStep == null)
        {
            RespawnForTesting(player);
            return;
        }

        // Keep the saved numbers consistent with what just happened.
        RunSessionRunner runner = RunSessionRunner.Instance;
        if (runner != null)
            runner.Session.Data.Get<PlayerStatsData>().health = 0;

        PlayerMovement2D movement = player.GetComponentInParent<PlayerMovement2D>();
        if (movement != null) movement.InputEnabled = false;

        fired = flow.CompleteStage(StageOutcome.Failure);
    }

    private void RespawnForTesting(Collider2D player)
    {
        if (respawnPoint == null)
        {
            Debug.LogWarning("KillZone: the player fell out of the level, but there is no RuntimeEnvironment and no Respawn Point assigned.");
            return;
        }

        Rigidbody2D body = player.attachedRigidbody;
        if (body != null)
        {
            body.position = respawnPoint.position;
            body.linearVelocity = Vector2.zero;
        }
        else
        {
            player.transform.position = respawnPoint.position;
        }
    }
}