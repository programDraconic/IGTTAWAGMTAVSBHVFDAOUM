using UnityEngine;
using UnityEngine.SceneManagement;

namespace Gagan.Summons
{
    // Scene-local bridge reloads the saved profile on transitions. No edits to
    // teammates' scenes or scripts are required to observe their public services.
    public static class SummonSceneInstaller
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize()
        {
            SceneManager.sceneLoaded -= OnLoaded;
            SceneManager.sceneLoaded += OnLoaded;
        }
        private static void OnLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name == "TL2-Gagan-Demo" || scene.name == "stresstesttl2") return;
            if (Object.FindAnyObjectByType<SummonGameController>() != null) return;
            new GameObject("Gagan Summon System").AddComponent<SummonGameController>();
        }
    }
}
