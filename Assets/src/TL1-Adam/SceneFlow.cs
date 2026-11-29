using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// Lives in RuntimeEnvironment. Loads and unloads the stage scenes, carries the
// session across them, and runs the save / continue / end-of-run logic.
public class SceneFlow : MonoBehaviour
{
    public const string RuntimeSceneName = "RuntimeEnvironment";
    public const string DefaultMenuScene = "S0-MainMenu";

    public static SceneFlow Instance { get; private set; }

    [SerializeField] private GameFlow flow;
    [SerializeField] private CanvasGroup fade;          // full-screen black Image's CanvasGroup (start alpha = 1)
    [SerializeField] private float fadeSeconds = 0.4f;

    public StageSequencer Sequencer { get; private set; }
    public StageStep CurrentStep { get { return Sequencer != null ? Sequencer.Current : null; } }
    public bool IsTransitioning { get; private set; }
    public RunResult? LastResult { get; private set; }

    public event Action<StageStep> StageStarted;

    private RunSaveStore store;
    private Scene contentScene;
    private bool endRecorded;

    void Awake()
    {
        Instance = this;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    IEnumerator Start()
    {
        RunSessionRunner runner = RunSessionRunner.Instance;
        if (runner == null || flow == null || flow.steps.Count == 0)
        {
            Debug.LogError("SceneFlow: needs a RunSessionRunner and a GameFlow asset with at least one step.");
            yield break;
        }

        RunSession session = runner.Session;
        store = new RunSaveStore(RunSaveStore.DefaultPath);
        Sequencer = new StageSequencer(flow.steps, flow.lossStep, session.Data);
        SetFade(1f);

        // Read the launch request, then clear it so it can't leak into a later run.
        LaunchMode mode = LaunchIntent.Mode;
        Difficulty difficulty = LaunchIntent.Difficulty;
        string devScene = LaunchIntent.DevScene;
        LaunchIntent.Clear();

        // The run starts the moment the player presses Play (the tutorial is part of it).
        // StartRun resets all data, so any saved snapshot is loaded AFTER this.
        session.StartRun(runner.Handle.RunId);

        StageStep step = null;
        bool alreadyLoaded = false;

        if (!string.IsNullOrEmpty(devScene))
        {
            int index = IndexOfScene(devScene);
            if (index < 0)
            {
                // A scene that isn't part of the flow (e.g. a test scene): sandbox mode.
                Debug.Log("SceneFlow: '" + devScene + "' is not in the Game Flow; running it as a sandbox.");
                contentScene = SceneManager.GetSceneByName(devScene);
                session.BeginStage(true);
                SetFade(0f);
                yield break;
            }

            step = Sequencer.BeginAt(difficulty, index);
            contentScene = SceneManager.GetSceneByName(devScene);
            alreadyLoaded = true;
        }
        else
        {
            if (mode == LaunchMode.Continue) TryResume(out step);
            if (step == null) step = Sequencer.Begin(difficulty);
        }

        yield return LoadStepRoutine(step, alreadyLoaded);
    }

    // ---------- Called by stage scenes ----------

    // A stage reports how it went. Returns false if it was ignored (mid-transition, no flow).
    public bool CompleteStage(StageOutcome outcome)
    {
        if (IsTransitioning || Sequencer == null || Sequencer.Current == null) return false;

        StageStep next = Sequencer.Complete(outcome);
        RecordEndIfDecided();

        if (next == null)
            StartCoroutine(ReturnToMenuRoutine());
        else
            StartCoroutine(LoadStepRoutine(next, false));
        return true;
    }

    // Writes the state from the START of this stage, then returns to the menu.
    public void SaveAndExit()
    {
        if (IsTransitioning || Sequencer == null || Sequencer.Current == null || Sequencer.IsEnded) return;
        if (string.IsNullOrEmpty(Sequencer.StartSnapshot)) return;

        store.Save(Sequencer.StartSnapshot);
        StartCoroutine(ReturnToMenuRoutine());
    }

    // ---------- Internals ----------

    private bool TryResume(out StageStep step)
    {
        step = null;
        string json;
        if (!store.TryLoad(out json)) return false;

        try
        {
            step = Sequencer.Resume(json);
            return true;
        }
        catch (Exception e)
        {
            Debug.LogWarning("SceneFlow: the save could not be loaded, starting a new game. " + e.Message);
            store.Delete();
            step = null;
            return false;
        }
    }

    private void RecordEndIfDecided()
    {
        if (endRecorded || !Sequencer.IsEnded) return;
        endRecorded = true;

        RunSession session = RunSessionRunner.Instance.Session;
        LastResult = session.EndRun(Sequencer.Result == FlowResult.Won ? EndReason.Victory : EndReason.PlayerDied);
        store.Delete();   // the run is over: nothing to continue
    }

    private IEnumerator LoadStepRoutine(StageStep step, bool alreadyLoaded)
    {
        IsTransitioning = true;
        RunSession session = RunSessionRunner.Instance.Session;
        session.TransitionTo(new PausedState());   // freeze whatever is still alive

        if (!alreadyLoaded)
        {
            yield return Fade(1f);

            if (contentScene.IsValid() && contentScene.isLoaded)
                yield return SceneManager.UnloadSceneAsync(contentScene);

            if (!Application.CanStreamedLevelBeLoaded(step.sceneName))
            {
                Debug.LogError("SceneFlow: scene '" + step.sceneName + "' can't be loaded. Is it in Build Settings, spelled exactly?");
                if (step.type == StageType.Win || step.type == StageType.Loss)
                {
                    yield return ReturnToMenuRoutine();
                    yield break;
                }
                yield return Fade(0f);
                IsTransitioning = false;
                yield break;
            }

            yield return SceneManager.LoadSceneAsync(step.sceneName, LoadSceneMode.Additive);
            contentScene = SceneManager.GetSceneByName(step.sceneName);
            SceneManager.SetActiveScene(contentScene);
        }

        yield return Fade(0f);
        session.BeginStage(step.usesCountdown);   // Ready 3-2-1, or straight to Playing
        IsTransitioning = false;

        if (StageStarted != null) StageStarted(step);
    }

    private IEnumerator ReturnToMenuRoutine()
    {
        IsTransitioning = true;
        yield return Fade(1f);
        Time.timeScale = 1f;
        SceneManager.LoadScene(flow.mainMenuScene, LoadSceneMode.Single);   // destroys RuntimeEnvironment: clean reset
    }

    private IEnumerator Fade(float target)
    {
        if (fade == null) yield break;

        float start = fade.alpha;
        if (fadeSeconds > 0f)
        {
            float elapsed = 0f;
            while (elapsed < fadeSeconds)
            {
                elapsed += Time.unscaledDeltaTime;   // unscaled: works while timeScale is 0
                fade.alpha = Mathf.Lerp(start, target, elapsed / fadeSeconds);
                yield return null;
            }
        }
        SetFade(target);
    }

    private void SetFade(float alpha)
    {
        if (fade == null) return;
        fade.alpha = alpha;
        fade.blocksRaycasts = alpha > 0.5f;   // a black screen shouldn't be clickable-through
    }

    private int IndexOfScene(string sceneName)
    {
        for (int i = 0; i < flow.steps.Count; i++)
            if (flow.steps[i].sceneName == sceneName) return i;
        return -1;
    }
}
