using System;
using System.Collections.Generic;

public enum FlowResult { InProgress, Won, Lost }

// Decides which stage comes next. Plain C# (no scenes, no Unity objects) so it
// is fully unit-testable; SceneFlow does the actual scene loading.
public class StageSequencer
{
    private readonly IList<StageStep> steps;
    private readonly StageStep lossStep;
    private readonly RunData data;
    private readonly RunProgressData progress;

    public StageStep Current { get; private set; }
    public FlowResult Result { get; private set; }

    // RunData as it was when the current stage started. "Save and Exit" writes
    // this, so a save is always the START of a stage (no save-scumming).
    public string StartSnapshot { get; private set; }

    public bool IsEnded { get { return Result != FlowResult.InProgress; } }
    public int Index { get { return progress.stageIndex; } }
    public int StepCount { get { return steps.Count; } }

    public StageSequencer(IList<StageStep> steps, StageStep lossStep, RunData data)
    {
        if (steps == null || steps.Count == 0) throw new ArgumentException("The flow needs at least one step.", "steps");
        if (data == null) throw new ArgumentNullException("data");

        this.steps = steps;
        this.lossStep = lossStep;
        this.data = data;
        progress = data.Get<RunProgressData>();   // kept for the sequencer's lifetime
        Result = FlowResult.InProgress;
    }

    // New game from the first step.
    public StageStep Begin(Difficulty difficulty)
    {
        return BeginAt(difficulty, 0);
    }

    // New game from a given step (used by the dev bootstrap and tests).
    public StageStep BeginAt(Difficulty difficulty, int index)
    {
        data.ResetForNewRun();
        progress.difficulty = difficulty;
        progress.stageIndex = ClampIndex(index);
        Result = FlowResult.InProgress;
        return Enter(steps[progress.stageIndex]);
    }

    // Continue: restores everything (including the stage index) from a saved snapshot.
    public StageStep Resume(string snapshotJson)
    {
        data.LoadJson(snapshotJson);
        progress.stageIndex = ClampIndex(progress.stageIndex);
        Result = FlowResult.InProgress;
        return Enter(steps[progress.stageIndex]);
    }

    // Reports how the current stage went. Returns the step to load next,
    // or null when the flow is over (go back to the main menu).
    public StageStep Complete(StageOutcome outcome)
    {
        if (Current == null) return null;
        if (Current.type == StageType.Win || Current.type == StageType.Loss) return null;

        if (outcome == StageOutcome.Success)
        {
            if (Current.type == StageType.Dating) progress.datesPassed++;
            return Advance();
        }

        if (Current.type == StageType.Dating) progress.datesFailed++;

        switch (Current.onFailure)
        {
            case FailureBehavior.Continue:
                return Advance();

            case FailureBehavior.Retry:
                data.LoadJson(StartSnapshot);   // roll back to how the stage started
                return Enter(Current);

            default:
                return EndRunLost();
        }
    }

    private StageStep Advance()
    {
        int next = progress.stageIndex + 1;
        if (next >= steps.Count)
        {
            Result = FlowResult.Won;   // ran out of steps without a Win step
            return null;
        }

        progress.stageIndex = next;
        return Enter(steps[next]);
    }

    private StageStep EndRunLost()
    {
        Result = FlowResult.Lost;
        Current = lossStep;
        StartSnapshot = null;
        return lossStep;
    }

    private StageStep Enter(StageStep step)
    {
        Current = step;
        ApplySpawnPool(step);
        if (step.type == StageType.Win) Result = FlowResult.Won;
        StartSnapshot = data.ToJson();
        return step;
    }

    private void ApplySpawnPool(StageStep step)
    {
        double pool = RunProgressData.BasePoolFor(progress.difficulty) * step.spawnPoolMultiplier;
        progress.enemySpawnPool = (int)Math.Round(pool);
    }

    private int ClampIndex(int index)
    {
        return Math.Max(0, Math.Min(index, steps.Count - 1));
    }
}
