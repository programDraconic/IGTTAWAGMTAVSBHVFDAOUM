using UnityEngine;

// Drop on a trigger collider (end of the RunGun level, a door, a "leave" zone).
// When the Player enters, the stage is reported complete.
[RequireComponent(typeof(Collider2D))]
public class StageExitTrigger : MonoBehaviour
{
    [SerializeField] private StageOutcome outcome = StageOutcome.Success;

    private bool fired;

    void Reset()
    {
        GetComponent<Collider2D>().isTrigger = true;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (fired || !other.CompareTag("Player")) return;

        if (SceneFlow.Instance == null)
        {
            Debug.LogWarning("StageExitTrigger: no SceneFlow found (is RuntimeEnvironment loaded?).");
            return;
        }

        fired = SceneFlow.Instance.CompleteStage(outcome);
    }
}
