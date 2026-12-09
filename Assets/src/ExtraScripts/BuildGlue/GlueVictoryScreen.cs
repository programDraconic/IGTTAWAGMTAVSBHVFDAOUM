using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace BuildGlue
{
    // Buttons and a working pause for the victory scene (S10-Victory). No scene wiring: it creates itself
    // when that scene loads.
    //
    // Why not the normal pause button: reaching the Win step already ends the run, so the HUD's pause
    // request is refused there. This screen has its own pause (Esc, or the Pause button, top right)
    // with Resume, Return to Main Menu and Quit, and the two end buttons are always visible.
    // The HUD (and its dead pause button) is hidden while the victory scene is up.
    public class GlueVictoryScreen : MonoBehaviour
    {
        public const string VictorySceneName = "S10-Victory";
        private const string MenuScene = "S0-MainMenu";

        // Edit the words here.
        private const string Title = "VICTORY!";
        private const string Subtitle = "You are now officially married into the family. (The Racist Shrimp Mom has not stopped glaring.)";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Hook()
        {
            SceneManager.sceneLoaded -= OnLoaded;
            SceneManager.sceneLoaded += OnLoaded;
        }

        private static void OnLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name != VictorySceneName) return;
            if (FindFirstObjectByType<GlueVictoryScreen>() != null) return;
            GameObject go = new GameObject("Glue Victory Screen");
            SceneManager.MoveGameObjectToScene(go, scene);
            go.AddComponent<GlueVictoryScreen>();
        }

        private GameObject pausePanel;
        private bool paused;

        private void Start()
        {
            HideHud();
            if (EventSystem.current == null)
            {
                GameObject es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
                SceneManager.MoveGameObjectToScene(es, gameObject.scene);
            }
            Build();
        }

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) SetPaused(!paused);
        }

        private void OnDestroy()
        {
            Time.timeScale = 1f;   // never leave the game frozen
        }

        // ---------- actions ----------

        private void SetPaused(bool value)
        {
            paused = value;
            Time.timeScale = value ? 0f : 1f;
            if (pausePanel != null) pausePanel.SetActive(value);
        }

        private void ToMainMenu()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(MenuScene);   // drops RuntimeEnvironment too, like the loss screen does
        }

        private void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // The HUD stays up on Win by default and its pause button does nothing here.
        private static void HideHud()
        {
            HudController hud = FindFirstObjectByType<HudController>();
            if (hud == null) return;
            FieldInfo field = typeof(HudController).GetField("hiddenOnStageTypes", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            if (field == null) return;
            StageType[] types = field.GetValue(hud) as StageType[] ?? new StageType[0];
            for (int i = 0; i < types.Length; i++) if (types[i] == StageType.Win) return;
            StageType[] extended = new StageType[types.Length + 1];
            types.CopyTo(extended, 0);
            extended[types.Length] = StageType.Win;
            field.SetValue(hud, extended);
        }

        // ---------- UI ----------

        private void Build()
        {
            GameObject canvasObject = new GameObject("VictoryCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            Transform root = canvasObject.transform;

            Image banner = Panel("Banner", root, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -330f), Vector2.zero, new Color(0f, 0f, 0f, 0.55f));
            TextMeshProUGUI title = Label("Title", banner.transform, new Vector2(0f, 0.4f), Vector2.one, new Vector2(40f, 0f), new Vector2(-40f, -30f), 110f, Color.white);
            title.text = Title;
            title.fontStyle = FontStyles.Bold;
            TextMeshProUGUI sub = Label("Subtitle", banner.transform, Vector2.zero, new Vector2(1f, 0.4f), new Vector2(160f, 20f), new Vector2(-160f, 0f), 34f, new Color(1f, 0.9f, 0.6f));
            sub.text = Subtitle;

            Button(root, "Main Menu Button", "Return to Main Menu", new Vector2(0.5f, 0f), new Vector2(-500f, 60f), new Vector2(-30f, 160f), ToMainMenu);
            Button(root, "Quit Button", "Quit", new Vector2(0.5f, 0f), new Vector2(30f, 60f), new Vector2(500f, 160f), QuitGame);
            Button(root, "Pause Button", "Pause", new Vector2(1f, 1f), new Vector2(-300f, -120f), new Vector2(-40f, -40f), () => SetPaused(true));

            // Pause overlay
            pausePanel = new GameObject("PausePanel", typeof(RectTransform));
            pausePanel.transform.SetParent(root, false);
            RectTransform pr = (RectTransform)pausePanel.transform;
            pr.anchorMin = Vector2.zero; pr.anchorMax = Vector2.one; pr.offsetMin = Vector2.zero; pr.offsetMax = Vector2.zero;
            Panel("Dim", pausePanel.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0.75f)).raycastTarget = true;
            TextMeshProUGUI paused = Label("PausedText", pausePanel.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-400f, 200f), new Vector2(400f, 320f), 90f, Color.white);
            paused.text = "Paused";
            paused.fontStyle = FontStyles.Bold;
            Button(pausePanel.transform, "Resume", "Resume", new Vector2(0.5f, 0.5f), new Vector2(-250f, 70f), new Vector2(250f, 160f), () => SetPaused(false));
            Button(pausePanel.transform, "Menu", "Return to Main Menu", new Vector2(0.5f, 0.5f), new Vector2(-250f, -50f), new Vector2(250f, 40f), ToMainMenu);
            Button(pausePanel.transform, "Quit", "Quit", new Vector2(0.5f, 0.5f), new Vector2(-250f, -170f), new Vector2(250f, -80f), QuitGame);
            pausePanel.SetActive(false);
        }

        private static RectTransform NewRect(string name, Transform parent, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform r = (RectTransform)go.transform;
            r.anchorMin = aMin; r.anchorMax = aMax; r.offsetMin = oMin; r.offsetMax = oMax;
            return r;
        }

        private static Image Panel(string name, Transform parent, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax, Color color)
        {
            Image image = NewRect(name, parent, aMin, aMax, oMin, oMax).gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static TextMeshProUGUI Label(string name, Transform parent, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax, float size, Color color)
        {
            TextMeshProUGUI text = NewRect(name, parent, aMin, aMax, oMin, oMax).gameObject.AddComponent<TextMeshProUGUI>();
            text.fontSize = size;
            text.alignment = TextAlignmentOptions.Center;
            text.color = color;
            text.raycastTarget = false;
            return text;
        }

        // anchor is the point the offsets are measured from.
        private static void Button(Transform parent, string name, string label, Vector2 anchor, Vector2 oMin, Vector2 oMax, UnityEngine.Events.UnityAction onClick)
        {
            RectTransform rect = NewRect(name, parent, anchor, anchor, oMin, oMax);
            Image image = rect.gameObject.AddComponent<Image>();
            image.color = new Color(0.85f, 0.9f, 0.95f, 0.97f);
            Button button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            ColorBlock colors = button.colors;
            colors.normalColor = new Color(0.18f, 0.28f, 0.35f, 1f);
            colors.highlightedColor = new Color(0.32f, 0.48f, 0.58f, 1f);
            colors.pressedColor = new Color(0.12f, 0.2f, 0.25f, 1f);
            colors.selectedColor = colors.normalColor;
            button.colors = colors;
            button.onClick.AddListener(onClick);
            TextMeshProUGUI text = Label("Text", rect, Vector2.zero, Vector2.one, new Vector2(16f, 4f), new Vector2(-16f, -4f), 36f, Color.white);
            text.text = label;
        }
    }
}
