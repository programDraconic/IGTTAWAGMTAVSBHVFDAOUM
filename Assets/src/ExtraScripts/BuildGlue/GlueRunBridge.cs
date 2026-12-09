using System.IO;
using Gagan.Summons;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BuildGlue
{
    // Starting a NEW game from the main menu wipes the summon save, so allies are earned on dates
    // instead of carried over from earlier test runs. Continue keeps them.
    //
    // Needs no wiring. It watches for the RuntimeEnvironment scene loading with LaunchMode.NewGame
    // (before SceneFlow clears that request), then resets Gagan's profile as soon as his controller exists.
    public class GlueRunBridge : MonoBehaviour
    {
        private static GlueRunBridge instance;
        private bool pending;
        private float giveUpAt;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Hook()
        {
            SceneManager.sceneLoaded -= OnLoaded;
            SceneManager.sceneLoaded += OnLoaded;
        }

        private static void OnLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name != SceneFlow.RuntimeSceneName) return;
            if (LaunchIntent.Mode != LaunchMode.NewGame || !string.IsNullOrEmpty(LaunchIntent.DevScene)) return;

            if (instance == null)
            {
                GameObject go = new GameObject("Glue Run Bridge");
                DontDestroyOnLoad(go);
                instance = go.AddComponent<GlueRunBridge>();
            }
            instance.Begin();
        }

        private void Begin()
        {
            SummonChoice.Id = null;
            pending = true;
            giveUpAt = Time.unscaledTime + 10f;
#if !(UNITY_WEBGL && !UNITY_EDITOR)
            // The file is cleared at once so a controller created later starts empty as well.
            try
            {
                string path = Path.Combine(Application.persistentDataPath, "gagan-summons-v1.json");
                if (File.Exists(path)) File.Delete(path);
            }
            catch (System.Exception e) { Debug.LogWarning("GlueRunBridge: could not clear the summon save. " + e.Message); }
#endif
        }

        private void Update()
        {
            if (!pending) return;
            SummonGameController controller = FindFirstObjectByType<SummonGameController>();
            if (controller != null)
            {
                controller.ResetProfile();
                pending = false;
            }
            else if (Time.unscaledTime > giveUpAt) pending = false;
        }
    }
}
