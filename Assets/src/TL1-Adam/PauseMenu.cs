using UnityEngine;

// Pause panel for PLAYER pauses (not the shop or level-up screens, which have
// their own UI). Wire the two public methods to Button OnClick events.
public class PauseMenu : MonoBehaviour
{
    [SerializeField] private GameObject panel;

    private RunSession session;

    void Start()
    {
        RunSessionRunner runner = RunSessionRunner.Instance;
        if (runner == null) return;

        session = runner.Session;
        session.PhaseChanged += OnPhaseChanged;
        OnPhaseChanged(session.CurrentState);
    }

    void OnDestroy()
    {
        if (session != null) session.PhaseChanged -= OnPhaseChanged;
    }

    void OnPhaseChanged(RunState state)
    {
        bool show = state is PausedState && session.ActivePauseReason == PauseReason.Player;
        if (panel != null) panel.SetActive(show);
    }

    public void Resume()
    {
        if (session != null) session.Resume();
    }

    public void SaveAndExit()
    {
        if (SceneFlow.Instance != null) SceneFlow.Instance.SaveAndExit();
    }
}
