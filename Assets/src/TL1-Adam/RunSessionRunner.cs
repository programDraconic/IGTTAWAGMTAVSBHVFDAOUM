using UnityEngine;

// Lives in RuntimeEnvironment. Bridges Unity's Update loop to the plain-C#
// session and freezes Unity while the game isn't in a running state.
// It does NOT start the run: SceneFlow does that (on Play / Continue).
public class RunSessionRunner : MonoBehaviour
{
    public static RunSessionRunner Instance { get; private set; }

    [SerializeField] private float countdownSeconds = 3f;

    public RunSession Session { get; private set; }
    public RunHandle Handle { get; private set; }

    void Awake()
    {
        Instance = this;
        Session = new RunSession();
        Session.PhaseChanged += OnPhaseChanged;   // subscribe first so the initial Ready freezes time
        Handle = Session.Initialize(new RunConfig { CountdownSeconds = countdownSeconds });
    }

    void Update()
    {
        // Unscaled so the Ready countdown still advances while timeScale is 0.
        Session.Tick(new FrameContext(Time.unscaledDeltaTime, Time.unscaledTime));
    }

    void OnPhaseChanged(RunState state)
    {
        Time.timeScale = state.RunsSimulation ? 1f : 0f;
        AudioListener.pause = !state.RunsSimulation;
    }

    // Player pause key / button. Only toggles a PLAYER pause: it won't close
    // the shop or a level-up screen, and does nothing mid-transition.
    public void OnPausePressed()
    {
        if (SceneFlow.Instance != null && SceneFlow.Instance.IsTransitioning) return;

        if (Session.CurrentState is PausedState && Session.ActivePauseReason == PauseReason.Player)
            Session.Resume();
        else
            Session.RequestPause(PauseReason.Player);
    }

    void OnDestroy()
    {
        Time.timeScale = 1f;            // never leave the editor frozen
        AudioListener.pause = false;
        if (Session != null) Session.Registry.ShutdownAll();
        if (Instance == this) Instance = null;
    }
}
