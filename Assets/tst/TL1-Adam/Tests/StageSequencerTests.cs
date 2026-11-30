using System.Collections.Generic;
using NUnit.Framework;

public class StageSequencerTests
{
    [Test]
    public void Begin_StartsAtTheTutorial()
    {
        RunData data;
        StageSequencer sequencer = TestHelpers.NewSequencer(out data);

        sequencer.Begin(Difficulty.Medium);

        Assert.AreEqual(StageType.Tutorial, sequencer.Current.type);
        Assert.AreEqual(0, sequencer.Index);
        Assert.AreEqual(FlowResult.InProgress, sequencer.Result);
    }

    [TestCase(1, StageType.Hub)]
    [TestCase(2, StageType.RunGun)]
    [TestCase(3, StageType.Combat)]
    [TestCase(4, StageType.Dating)]
    [TestCase(13, StageType.Win)]
    public void Success_AdvancesThroughTheFlow(int completed, StageType expected)
    {
        RunData data;
        StageSequencer sequencer = TestHelpers.NewSequencer(out data);
        sequencer.Begin(Difficulty.Medium);

        TestHelpers.Advance(sequencer, completed);

        Assert.AreEqual(expected, sequencer.Current.type);
        Assert.AreEqual(completed, sequencer.Index);
    }

    [Test]
    public void BeginAt_JumpsToTheRequestedStep()
    {
        RunData data;
        StageSequencer sequencer = TestHelpers.NewSequencer(out data);

        sequencer.BeginAt(Difficulty.Easy, 7);

        Assert.AreEqual("Combat3", sequencer.Current.sceneName);
        Assert.AreEqual(7, sequencer.Index);
    }

    [Test]
    public void Failure_InCombat_EndsTheRun()
    {
        RunData data;
        StageSequencer sequencer = TestHelpers.NewSequencer(out data);
        sequencer.Begin(Difficulty.Medium);
        TestHelpers.Advance(sequencer, 3);   // at Combat1

        StageStep next = sequencer.Complete(StageOutcome.Failure);

        Assert.AreEqual(FlowResult.Lost, sequencer.Result);
        Assert.AreEqual(StageType.Loss, next.type);
        Assert.AreSame(next, sequencer.Current);
    }

    [Test]
    public void Failure_InTutorial_RetriesAndRestoresStartState()
    {
        RunData data;
        StageSequencer sequencer = TestHelpers.NewSequencer(out data);
        sequencer.Begin(Difficulty.Medium);
        PlayerStatsData stats = data.Get<PlayerStatsData>();
        stats.xp = 75;   // earned during the failed attempt

        sequencer.Complete(StageOutcome.Failure);

        Assert.AreEqual(StageType.Tutorial, sequencer.Current.type);
        Assert.AreEqual(FlowResult.InProgress, sequencer.Result);
        Assert.AreEqual(0, stats.xp);
    }

    [Test]
    public void Failure_InAnEarlyDate_IsCountedAndTheRunContinues()
    {
        RunData data;
        StageSequencer sequencer = TestHelpers.NewSequencer(out data);
        sequencer.Begin(Difficulty.Medium);
        TestHelpers.Advance(sequencer, 4);   // at Date1

        StageStep next = sequencer.Complete(StageOutcome.Failure);

        Assert.AreEqual(StageType.Combat, next.type);
        Assert.AreEqual(1, data.Get<RunProgressData>().datesFailed);
        Assert.AreEqual(FlowResult.InProgress, sequencer.Result);
    }

    [Test]
    public void Success_InADate_IsCounted()
    {
        RunData data;
        StageSequencer sequencer = TestHelpers.NewSequencer(out data);
        sequencer.Begin(Difficulty.Medium);
        TestHelpers.Advance(sequencer, 4);   // at Date1

        sequencer.Complete(StageOutcome.Success);

        Assert.AreEqual(1, data.Get<RunProgressData>().datesPassed);
    }

    [Test]
    public void Failure_OnTheMotherInLaw_EndsTheRun()
    {
        RunData data;
        StageSequencer sequencer = TestHelpers.NewSequencer(out data);
        sequencer.Begin(Difficulty.Medium);
        TestHelpers.Advance(sequencer, 12);   // at Date5

        sequencer.Complete(StageOutcome.Failure);

        Assert.AreEqual(FlowResult.Lost, sequencer.Result);
        Assert.AreEqual(StageType.Loss, sequencer.Current.type);
    }

    [Test]
    public void FailingTwoEarlyDates_StillAllowsAWin()
    {
        RunData data;
        StageSequencer sequencer = TestHelpers.NewSequencer(out data);
        sequencer.Begin(Difficulty.Medium);
        TestHelpers.Advance(sequencer, 4);        // at Date1
        sequencer.Complete(StageOutcome.Failure); // -> Combat2
        sequencer.Complete(StageOutcome.Success); // -> Date2
        sequencer.Complete(StageOutcome.Failure); // -> Combat3
        TestHelpers.Advance(sequencer, 5);        // -> Date5
        sequencer.Complete(StageOutcome.Success); // pass the mother-in-law

        RunProgressData progress = data.Get<RunProgressData>();
        Assert.AreEqual(FlowResult.Won, sequencer.Result);
        Assert.AreEqual(StageType.Win, sequencer.Current.type);
        Assert.AreEqual(2, progress.datesFailed);
        Assert.AreEqual(3, progress.datesPassed);
    }

    [Test]
    public void CompletingTheWinStep_EndsTheFlow()
    {
        RunData data;
        StageSequencer sequencer = TestHelpers.NewSequencer(out data);
        sequencer.Begin(Difficulty.Medium);
        TestHelpers.Advance(sequencer, 13);   // at Verdict

        Assert.IsNull(sequencer.Complete(StageOutcome.Success));
    }

    [Test]
    public void CompletingTheLossStep_EndsTheFlow()
    {
        RunData data;
        StageSequencer sequencer = TestHelpers.NewSequencer(out data);
        sequencer.Begin(Difficulty.Medium);
        TestHelpers.Advance(sequencer, 3);
        sequencer.Complete(StageOutcome.Failure);   // lost

        Assert.IsNull(sequencer.Complete(StageOutcome.Success));
    }

    [TestCase(Difficulty.Easy, 50)]
    [TestCase(Difficulty.Medium, 200)]
    [TestCase(Difficulty.Hard, 350)]
    public void SpawnPool_FollowsDifficulty(Difficulty difficulty, int expected)
    {
        RunData data;
        StageSequencer sequencer = TestHelpers.NewSequencer(out data);

        sequencer.Begin(difficulty);

        Assert.AreEqual(expected, data.Get<RunProgressData>().enemySpawnPool);
    }

    [Test]
    public void SpawnPool_IsScaledByTheStepMultiplier()
    {
        RunData data = new RunData();
        List<StageStep> steps = new List<StageStep>
        {
            new StageStep("Big", StageType.Combat, FailureBehavior.EndRun, 2f)
        };
        StageSequencer sequencer = new StageSequencer(steps, TestHelpers.LossStep(), data);

        sequencer.Begin(Difficulty.Easy);

        Assert.AreEqual(100, data.Get<RunProgressData>().enemySpawnPool);
    }

    [Test]
    public void StartSnapshot_IgnoresWhatHappensDuringTheStage()
    {
        RunData data;
        StageSequencer sequencer = TestHelpers.NewSequencer(out data);
        sequencer.Begin(Difficulty.Medium);
        data.Get<PlayerStatsData>().xp = 120;
        TestHelpers.Advance(sequencer, 3);                 // at Combat1; snapshot taken
        data.Get<PlayerStatsData>().xp = 500;              // earned mid-stage

        RunData freshData = new RunData();
        StageSequencer resumed = new StageSequencer(TestHelpers.StandardFlow(), TestHelpers.LossStep(), freshData);
        resumed.Resume(sequencer.StartSnapshot);

        Assert.AreEqual(3, resumed.Index);
        Assert.AreEqual(StageType.Combat, resumed.Current.type);
        Assert.AreEqual(120, freshData.Get<PlayerStatsData>().xp);
    }
}
