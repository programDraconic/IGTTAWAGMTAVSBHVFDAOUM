using UnityEngine;

namespace BuildGlue
{
    // Keeps the built game at 16:9 (the game is designed for it; ultrawide stretches the HUD and shows too much map).
    // Builds only. In the Editor the Game view's aspect setting is used instead. No wiring: it creates itself.
    //
    //   Windowed:   resizing is corrected back to 16:9 (the height wins), and the window is kept on-screen.
    //   Fullscreen: switches to the largest 16:9 display mode that fits the monitor, so an ultrawide monitor
    //               or its graphics driver draws black bars at the sides. (Bar behaviour depends on the
    //               display's scaling setting: "Preserve aspect ratio" gives bars, "Full-screen" stretches.)
    //
    // Suggested Player Settings: Fullscreen Mode = Windowed, Default Screen 1920x1080.
    public class GlueAspectLock : MonoBehaviour
    {
        private const float Target = 16f / 9f;
        private const float Tolerance = 0.01f;

#if UNITY_STANDALONE && !UNITY_EDITOR
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            if (FindFirstObjectByType<GlueAspectLock>() != null) return;
            GameObject go = new GameObject("Glue Aspect Lock");
            DontDestroyOnLoad(go);
            go.AddComponent<GlueAspectLock>();
        }

        private float nextCheck;

        private void Update()
        {
            if (Time.unscaledTime < nextCheck) return;
            nextCheck = Time.unscaledTime + 0.3f;

            float aspect = (float)Screen.width / Mathf.Max(1, Screen.height);
            if (Mathf.Abs(aspect - Target) <= Tolerance * Target) return;

            Resolution display = Screen.currentResolution;
            if (Screen.fullScreen) ApplyFullscreen(display);
            else ApplyWindowed(display);

            nextCheck = Time.unscaledTime + 1f;   // let the change settle before checking again
        }

        private static void ApplyFullscreen(Resolution display)
        {
            // Best listed 16:9 mode that is not bigger than the monitor.
            int bestW = 0, bestH = 0;
            Resolution[] modes = Screen.resolutions;
            for (int i = 0; i < modes.Length; i++)
            {
                float a = (float)modes[i].width / modes[i].height;
                if (Mathf.Abs(a - Target) > Tolerance * Target) continue;
                if (modes[i].height > display.height || modes[i].width > display.width) continue;
                if (modes[i].height > bestH) { bestW = modes[i].width; bestH = modes[i].height; }
            }
            if (bestH == 0) { bestH = Mathf.Min(display.height, Mathf.RoundToInt(display.width / Target)); bestW = Mathf.RoundToInt(bestH * Target); }

            Screen.SetResolution(bestW, bestH, FullScreenMode.ExclusiveFullScreen);
        }

        private static void ApplyWindowed(Resolution display)
        {
            int height = Screen.height;
            int width = Mathf.RoundToInt(height * Target);
            // Keep it inside the monitor (leave a little room for the title bar and taskbar).
            int maxHeight = Mathf.RoundToInt(display.height * 0.92f);
            int maxWidth = display.width;
            if (height > maxHeight) { height = maxHeight; width = Mathf.RoundToInt(height * Target); }
            if (width > maxWidth) { width = maxWidth; height = Mathf.RoundToInt(width / Target); }

            Screen.SetResolution(width, height, FullScreenMode.Windowed);
        }
#endif
    }
}
