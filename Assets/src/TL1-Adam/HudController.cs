using UnityEngine;

// Lives in RuntimeEnvironment on the HUD canvas. Shows or hides the HUD and
// refreshes its elements from the run's data. It only READS data; whatever
// changes health or XP writes it into the containers (e.g. PlayerStatsData).
public class HudController : MonoBehaviour
{
    [SerializeField] private GameObject hudRoot;          // child object holding all the HUD UI
    [SerializeField] private HudElement[] elements;

    [Header("Hide the HUD...")]
    [SerializeField] private StageType[] hiddenOnStageTypes = { StageType.Loss };
    [SerializeField] private bool hideDuringPlayerPause = true;   // behind the pause menu
    [SerializeField] private bool hideDuringShop = false;

    void Update()
    {
        RunSessionRunner runner = RunSessionRunner.Instance;
        RunSession session = runner != null ? runner.Session : null;

        bool show = session != null && ShouldShow(session);
        if (hudRoot != null && hudRoot.activeSelf != show)
            hudRoot.SetActive(show);
        if (!show) return;

        for (int i = 0; i < elements.Length; i++)
        {
            if (elements[i] != null) elements[i].Refresh(session);
        }
    }

    private bool ShouldShow(RunSession session)
    {
        SceneFlow flow = SceneFlow.Instance;
        StageStep step = flow != null ? flow.CurrentStep : null;
        if (step != null)
        {
            for (int i = 0; i < hiddenOnStageTypes.Length; i++)
                if (hiddenOnStageTypes[i] == step.type) return false;
        }

        if (session.CurrentState is PausedState && session.ActivePauseReason.HasValue)
        {
            PauseReason reason = session.ActivePauseReason.Value;
            if (hideDuringPlayerPause && reason == PauseReason.Player) return false;
            if (hideDuringShop && reason == PauseReason.Shop) return false;
        }

        return true;
    }
}
