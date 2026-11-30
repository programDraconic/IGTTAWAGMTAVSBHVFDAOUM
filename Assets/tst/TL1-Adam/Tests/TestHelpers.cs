using System;
using System.Collections.Generic;

// Shared builders so new tests stay short. To add a test: build what you need
// with these, act, assert. Copy any existing test as a starting point.
public static class TestHelpers
{
    // A session that has started a run and is already in PlayingState.
    public static RunSession PlayingSession(RunConfig config = null)
    {
        RunSession session = new RunSession();
        session.Initialize(config ?? new RunConfig { CountdownSeconds = 0f });
        session.StartRun(Guid.NewGuid());
        session.Tick(new FrameContext(0.016f));   // Ready -> Playing (countdown is 0)
        return session;
    }

    // Index: 0 Tutorial, 1 Hub, 2 RunGun, 3 Combat1, 4 Date1, 5 Combat2, 6 Date2,
    //        7 Combat3, 8 Date3, 9 Combat4, 10 Date4, 11 Combat5, 12 Date5 (mother-in-law), 13 Verdict
    public static List<StageStep> StandardFlow()
    {
        List<StageStep> steps = new List<StageStep>
        {
            new StageStep("Tutorial", StageType.Tutorial, FailureBehavior.Retry),
            new StageStep("Hub", StageType.Hub, FailureBehavior.Continue),
            new StageStep("RunGun", StageType.RunGun),
        };

        for (int round = 1; round <= 5; round++)
        {
            steps.Add(new StageStep("Combat" + round, StageType.Combat));
            steps.Add(new StageStep("Date" + round, StageType.Dating,
                round == 5 ? FailureBehavior.EndRun : FailureBehavior.Continue));
        }

        steps.Add(new StageStep("Verdict", StageType.Win, FailureBehavior.Continue, 1f, false));
        return steps;
    }

    public static StageStep LossStep()
    {
        return new StageStep("Loss", StageType.Loss, FailureBehavior.Continue, 1f, false);
    }

    public static StageSequencer NewSequencer(out RunData data)
    {
        data = new RunData();
        return new StageSequencer(StandardFlow(), LossStep(), data);
    }

    // Completes `count` stages successfully.
    public static void Advance(StageSequencer sequencer, int count)
    {
        for (int i = 0; i < count; i++)
            sequencer.Complete(StageOutcome.Success);
    }
}

// A fake feature that just counts how often it is ticked.
public class CountingFeature : IGameplayFeature
{
    public int Ticks;
    public bool WasShutDown;

    public bool Initialize(object context) { return true; }
    public void Tick(FrameContext frame) { Ticks++; }
    public void Shutdown() { WasShutDown = true; }
}
