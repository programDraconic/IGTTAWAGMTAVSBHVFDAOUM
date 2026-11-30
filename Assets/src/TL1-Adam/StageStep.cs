using System;

public enum StageType { Tutorial, Hub, RunGun, Combat, Dating, Win, Loss }

// What happens when the player fails a stage.
//   EndRun   - the run is over (goes to the loss step)
//   Retry    - reload the stage with the state it started with
//   Continue - carry on to the next step (failed early dates)
public enum FailureBehavior { EndRun, Retry, Continue }

public enum StageOutcome { Success, Failure }

// One entry in the game's flow. Plain data so tests can build flows without assets.
[Serializable]
public class StageStep
{
    public string sceneName;
    public StageType type = StageType.Combat;
    public FailureBehavior onFailure = FailureBehavior.EndRun;
    public float spawnPoolMultiplier = 1f;   // scales the difficulty's enemy spawn pool for this stage
    public bool usesCountdown = true;        // Ready 3-2-1 before play

    public StageStep() { }

    public StageStep(string sceneName, StageType type,
                     FailureBehavior onFailure = FailureBehavior.EndRun,
                     float spawnPoolMultiplier = 1f,
                     bool usesCountdown = true)
    {
        this.sceneName = sceneName;
        this.type = type;
        this.onFailure = onFailure;
        this.spawnPoolMultiplier = spawnPoolMultiplier;
        this.usesCountdown = usesCountdown;
    }
}
