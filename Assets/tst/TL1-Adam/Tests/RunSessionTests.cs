using System;
using NUnit.Framework;

public class RunSessionTests
{
    [Test]
    public void StartRun_EntersReadyAndActivatesRun()
    {
        RunSession session = new RunSession();
        session.Initialize(new RunConfig { CountdownSeconds = 3f });

        Assert.IsTrue(session.StartRun(Guid.NewGuid()));
        Assert.IsInstanceOf<ReadyState>(session.CurrentState);
        Assert.IsTrue(session.IsRunActive);
    }

    [Test]
    public void StartRun_WhileAlreadyActive_ReturnsFalse()
    {
        RunSession session = TestHelpers.PlayingSession();
        Assert.IsFalse(session.StartRun(Guid.NewGuid()));
    }

    [Test]
    public void StartRun_ResetsDataContainers()
    {
        RunSession session = new RunSession();
        session.Data.Get<PlayerStatsData>().xp = 50;

        session.StartRun(Guid.NewGuid());

        Assert.AreEqual(0, session.Data.Get<PlayerStatsData>().xp);
    }

    [Test]
    public void Countdown_MovesToPlayingWhenItReachesZero()
    {
        RunSession session = new RunSession();
        session.Initialize(new RunConfig { CountdownSeconds = 3f });
        session.StartRun(Guid.NewGuid());

        session.Tick(new FrameContext(1f));
        session.Tick(new FrameContext(1f));
        Assert.IsInstanceOf<ReadyState>(session.CurrentState);

        session.Tick(new FrameContext(1f));
        Assert.IsInstanceOf<PlayingState>(session.CurrentState);
    }

    [Test]
    public void Pause_FromPlaying_EntersPausedState()
    {
        RunSession session = TestHelpers.PlayingSession();

        Assert.IsTrue(session.RequestPause(PauseReason.Player));
        Assert.IsInstanceOf<PausedState>(session.CurrentState);
        Assert.AreEqual(PauseReason.Player, session.ActivePauseReason.Value);
    }

    [Test]
    public void Pause_ForLevelUp_EntersLevelUpPausedState()
    {
        RunSession session = TestHelpers.PlayingSession();

        Assert.IsTrue(session.RequestPause(PauseReason.LevelUp));
        Assert.IsInstanceOf<LevelUpPausedState>(session.CurrentState);
    }

    [Test]
    public void Pause_ForShop_EntersPausedStateWithShopReason()
    {
        RunSession session = TestHelpers.PlayingSession();

        Assert.IsTrue(session.RequestPause(PauseReason.Shop));
        Assert.IsInstanceOf<PausedState>(session.CurrentState);
        Assert.AreEqual(PauseReason.Shop, session.ActivePauseReason.Value);
    }

    [Test]
    public void Pause_DuringCountdown_IsRejected()
    {
        RunSession session = new RunSession();
        session.Initialize(new RunConfig { CountdownSeconds = 3f });
        session.StartRun(Guid.NewGuid());

        Assert.IsFalse(session.RequestPause(PauseReason.Player));
        Assert.IsInstanceOf<ReadyState>(session.CurrentState);
        Assert.IsFalse(session.ActivePauseReason.HasValue);
    }

    [Test]
    public void Resume_ReturnsToPlayingAndClearsPauseReason()
    {
        RunSession session = TestHelpers.PlayingSession();
        session.RequestPause(PauseReason.Player);

        Assert.IsTrue(session.Resume());
        Assert.IsInstanceOf<PlayingState>(session.CurrentState);
        Assert.IsFalse(session.ActivePauseReason.HasValue);
    }

    [Test]
    public void Resume_WhenNotPaused_ReturnsFalse()
    {
        RunSession session = TestHelpers.PlayingSession();
        Assert.IsFalse(session.Resume());
    }

    [Test]
    public void Features_TickOnlyWhilePlaying()
    {
        RunSession session = TestHelpers.PlayingSession();
        CountingFeature feature = new CountingFeature();
        session.Registry.RegisterFeature(feature);

        session.Tick(new FrameContext(0.1f));
        Assert.AreEqual(1, feature.Ticks);

        session.RequestPause(PauseReason.Player);
        session.Tick(new FrameContext(0.1f));
        session.Tick(new FrameContext(0.1f));
        session.Tick(new FrameContext(0.1f));
        Assert.AreEqual(1, feature.Ticks);

        session.Resume();
        session.Tick(new FrameContext(0.1f));
        Assert.AreEqual(2, feature.Ticks);
    }

    [Test]
    public void Playing_AdvancesTimeAndRampsDifficulty()
    {
        RunConfig config = new RunConfig { CountdownSeconds = 0f, BaseDifficulty = 1f, DifficultyPerSecond = 0.5f };
        RunSession session = TestHelpers.PlayingSession(config);

        session.Tick(new FrameContext(2f));
        session.Tick(new FrameContext(2f));

        Assert.AreEqual(4f, session.ElapsedTime, 0.001f);
        Assert.AreEqual(4f, session.StageTime, 0.001f);
        Assert.AreEqual(3f, session.DifficultyScalar, 0.001f);
    }

    [Test]
    public void BeginStage_ResetsStageClockButKeepsRunTime()
    {
        RunSession session = TestHelpers.PlayingSession();
        session.Tick(new FrameContext(3f));

        session.BeginStage(false);

        Assert.AreEqual(0f, session.StageTime, 0.001f);
        Assert.AreEqual(3f, session.ElapsedTime, 0.001f);
        Assert.IsInstanceOf<PlayingState>(session.CurrentState);
    }

    [Test]
    public void BeginStage_WithCountdown_EntersReady()
    {
        RunSession session = TestHelpers.PlayingSession();

        session.BeginStage(true);

        Assert.IsInstanceOf<ReadyState>(session.CurrentState);
    }

    [Test]
    public void EndRun_DeactivatesRunAndReportsResult()
    {
        RunSession session = TestHelpers.PlayingSession();
        session.Tick(new FrameContext(2f));

        RunResult result = session.EndRun(EndReason.Victory);

        Assert.AreEqual(EndReason.Victory, result.Reason);
        Assert.AreEqual(2f, result.Duration, 0.001f);
        Assert.IsFalse(session.IsRunActive);
        Assert.IsInstanceOf<PlayingState>(session.CurrentState);   // end screens keep running
    }
}
