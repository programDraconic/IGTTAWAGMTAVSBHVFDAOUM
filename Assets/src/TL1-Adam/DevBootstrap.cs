using UnityEngine;
using UnityEngine.SceneManagement;

// Editor / development-build convenience: press Play in ANY stage scene and
// RuntimeEnvironment is loaded around it, starting the flow at that stage.
// Scenes that aren't in the Game Flow run as a "sandbox" instead.
public static class DevBootstrap
{
#if UNITY_EDITOR || DEVELOPMENT_BUILD
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void EnsureRuntimeEnvironment()
    {
        Scene active = SceneManager.GetActiveScene();
        if (!active.IsValid()) return;

        string name = active.name;
        if (name == SceneFlow.RuntimeSceneName || name == SceneFlow.DefaultMenuScene) return;
        if (SceneManager.GetSceneByName(SceneFlow.RuntimeSceneName).isLoaded) return;

        if (!Application.CanStreamedLevelBeLoaded(SceneFlow.RuntimeSceneName))
        {
            Debug.LogWarning("DevBootstrap: add '" + SceneFlow.RuntimeSceneName + "' to Build Settings.");
            return;
        }

        LaunchIntent.Begin(LaunchMode.NewGame);
        LaunchIntent.DevScene = name;
        SceneManager.LoadScene(SceneFlow.RuntimeSceneName, LoadSceneMode.Additive);
    }
#endif
}
