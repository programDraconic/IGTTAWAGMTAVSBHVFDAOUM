using System;

// The context: owns the current state and the feature registry, and forwards
// work to the current state. This is where dynamic binding pays off.
public class RunSession
{
    private RunState currentState;
    private RunState resumeState;                 // where Resume() returns to
    private readonly FeatureRegistry registry;
    private RunConfig config = new RunConfig();

    // Phase events other teams subscribe to (Diagram 0: "phase events").
    public event Action<RunState> PhaseChanged;

    public RunState CurrentState { get { return currentState; } }
    public FeatureRegistry Registry { get { return registry; } }
    public RunData Data { get; } = new RunData();     // each team's persistent containers
    public RunConfig Config { get { return config; } }

    public Guid RunId { get; private set; }
    public bool IsRunActive { get; private set; }
    public float ElapsedTime { get; private set; }    // whole run
    public float StageTime { get; private set; }      // resets every stage
    public float DifficultyScalar { get; private set; }   // read by 4.0 Enemies; ramps within a stage
    public PauseReason? ActivePauseReason { get; private set; }

    public RunSession()
    {
        registry = new FeatureRegistry(this);
        DifficultyScalar = config.BaseDifficulty;
        TransitionTo(new ReadyState());
    }

    public RunHandle Initialize(RunConfig newConfig)
    {
        config = newConfig ?? new RunConfig();
        Reset();
        return new RunHandle(Guid.NewGuid());
    }

    // Starts the WHOLE run (Play / Continue). Resets every data container, so
    // a Continue must call this BEFORE loading the saved snapshot.
    public bool StartRun(Guid runId)
    {
        if (IsRunActive) return false;

        RunId = runId;
        IsRunActive = true;
        ElapsedTime = 0f;
        StageTime = 0f;
        DifficultyScalar = config.BaseDifficulty;
        ClearPause();
        Data.ResetForNewRun();
        TransitionTo(new ReadyState());
        return true;
    }

    // Called by SceneFlow each time a new stage scene is ready.
    // withCountdown: Ready 3-2-1 first; otherwise go straight to Playing.
    public void BeginStage(bool withCountdown)
    {
        ClearPause();
        StageTime = 0f;
        DifficultyScalar = config.BaseDifficulty;
        TransitionTo(withCountdown ? (RunState)new ReadyState() : new PlayingState());
    }

    // Called once per frame by the runner. Which Tick runs depends on the
    // actual object in currentState, not its declared type: dynamic binding.
    public void Tick(FrameContext frame)
    {
        currentState.Tick(this, frame);
    }

    public bool RequestPause(PauseReason reason)
    {
        RunState previousResume = resumeState;
        PauseReason? previousReason = ActivePauseReason;

        // Set first so PhaseChanged listeners already see a consistent session.
        resumeState = currentState;
        ActivePauseReason = reason;

        if (!currentState.HandlePause(this, reason))
        {
            resumeState = previousResume;
            ActivePauseReason = previousReason;
            return false;
        }
        return true;
    }

    public bool Resume()
    {
        if (resumeState == null) return false;

        RunState target = resumeState;
        ClearPause();
        TransitionTo(target);
        return true;
    }

    // Records the end of the run. Does not change the state (the verdict and
    // loss scenes still need a running game for animations and UI).
    public RunResult EndRun(EndReason reason)
    {
        RunResult result = new RunResult(reason, ElapsedTime, DifficultyScalar);
        IsRunActive = false;
        ClearPause();
        return result;
    }

    public void Reset()
    {
        IsRunActive = false;
        ElapsedTime = 0f;
        StageTime = 0f;
        DifficultyScalar = config.BaseDifficulty;
        ClearPause();
        TransitionTo(new ReadyState());
    }

    public void TransitionTo(RunState newState)
    {
        if (newState == null) throw new ArgumentNullException("newState");

        currentState = newState;
        newState.EnterState(this);
        if (PhaseChanged != null) PhaseChanged(newState);
    }

    // Used by PlayingState each frame.
    internal void AdvanceRun(float deltaTime)
    {
        ElapsedTime += deltaTime;
        StageTime += deltaTime;
        DifficultyScalar = config.BaseDifficulty + StageTime * config.DifficultyPerSecond;
    }

    private void ClearPause()
    {
        resumeState = null;
        ActivePauseReason = null;
    }
}
