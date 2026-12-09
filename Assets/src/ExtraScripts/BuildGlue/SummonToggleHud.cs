using System.Reflection;
using Gagan.Summons;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace BuildGlue
{
    // Remembers which companion the player picked, because Gagan's controller is rebuilt in every scene
    // and would otherwise fall back to its default each time.
    public static class SummonChoice
    {
        public static string Id;
    }

    // A HUD button that cycles Gagan's companion through the summons you have unlocked.
    //
    // Setup: add this component to HudRoot and drag your button into Style Source. A button named
    // "PauseButton" is copied (placed above the original); any other button is used as-is, with its own
    // position and look. It finds the scene's "Gagan Summon System" itself.
    //
    // The button shows once at least one summon is unlocked and is clickable once two or more are.
    // It is hidden on the same stage types / scenes as the weapon bar.
    // Gagan's own IMGUI companion panel is switched off through SummonGameController.HideSelectorPanel.
    public class SummonToggleHud : MonoBehaviour
    {
        [SerializeField] private Button styleSource;
        [SerializeField] private Vector2 offsetFromStyleSource = new Vector2(0f, 110f);
        [Tooltip("Cycle order. Must match the ids in Gagan's SummonFacade exactly.")]
        [SerializeField] private string[] cycleIds = { "orbiting", "hunting", "totem", "revenge" };
        [SerializeField] private string prefix = "Ally: ";

        [Header("Where the button is OFF")]
        [SerializeField] private StageType[] hiddenStageTypes = { StageType.Dating, StageType.Win, StageType.Loss };
        [SerializeField] private string[] hiddenScenes = { "S3-S7-Dating", "S9-Loss" };

        private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

        private SummonGameController controller;
        private FieldInfo selectedField;
        private GameObject buttonObject;
        private Button button;
        private TMP_Text label;
        private string lastShown;
        private float nextSearch;

        public static string PrettyName(string id)
        {
            switch (id)
            {
                case "hunting": return "Hunt";
                case "orbiting": return "Orbit";
                case "totem": return "Totem";
                case "revenge": return "Revenge";
                default: return string.IsNullOrEmpty(id) ? "-" : id;
            }
        }

        private void Awake()
        {
            selectedField = typeof(SummonGameController).GetField("selectedId", Flags);
            SummonGameController.HideSelectorPanel = true;

            if (styleSource == null)
            {
                Transform found = transform.Find("PauseButton");
                if (found != null) styleSource = found.GetComponent<Button>();
            }
            if (styleSource == null)
            {
                Debug.LogWarning("SummonToggleHud: no button to use. Drag a Button into Style Source.", this);
                enabled = false;
                return;
            }

            // A button you made yourself is used as-is. Only the Pause button is cloned.
            bool clone = styleSource.gameObject.name == "PauseButton";
            if (clone)
            {
                buttonObject = Instantiate(styleSource.gameObject, styleSource.transform.parent);
                buttonObject.name = "SummonToggleButton";
            }
            else
            {
                buttonObject = styleSource.gameObject;
            }

            button = buttonObject.GetComponent<Button>();
            button.onClick = new Button.ButtonClickedEvent();   // drop any copied/existing click listeners
            button.onClick.AddListener(Toggle);

            if (clone) ((RectTransform)buttonObject.transform).anchoredPosition += offsetFromStyleSource;

            label = buttonObject.GetComponentInChildren<TMP_Text>();
            if (label != null)
            {
                label.enableAutoSizing = true;
                label.fontSizeMin = 12f;
                label.fontSizeMax = label.fontSize;
            }
            buttonObject.SetActive(false);
        }

        private void OnDisable()
        {
            if (buttonObject != null) buttonObject.SetActive(false);
        }

        private void OnDestroy()
        {
            if (buttonObject != null && styleSource != null && buttonObject != styleSource.gameObject) Destroy(buttonObject);
        }

        private void Update()
        {
            if (controller == null)
            {
                buttonObject.SetActive(false);
                if (Time.unscaledTime >= nextSearch)
                {
                    nextSearch = Time.unscaledTime + 0.5f;
                    controller = FindFirstObjectByType<SummonGameController>();
                    if (controller != null) RestoreChoice();
                }
                if (controller == null) return;
            }

            SummonFacade facade = controller.Facade;
            int unlocked = CountUnlocked(facade);
            bool show = unlocked > 0 && !HiddenHere();
            if (buttonObject.activeSelf != show) buttonObject.SetActive(show);
            if (!show) return;

            button.interactable = unlocked > 1 && PoolEnemySpawner.SimulationRunning();

            string text = prefix + PrettyName(CurrentId());
            if (text != lastShown && label != null)
            {
                lastShown = text;
                label.text = text;
            }
        }

        private int CountUnlocked(SummonFacade facade)
        {
            if (facade == null) return 0;
            int count = 0;
            for (int i = 0; i < cycleIds.Length; i++) if (facade.IsUnlocked(cycleIds[i])) count++;
            return count;
        }

        // A fresh controller starts on its default summon: put the player's pick back.
        private void RestoreChoice()
        {
            if (string.IsNullOrEmpty(SummonChoice.Id) || controller.Facade == null) return;
            if (controller.Facade.IsUnlocked(SummonChoice.Id)) controller.SelectSummon(SummonChoice.Id);
        }

        private string CurrentId()
        {
            return selectedField != null ? selectedField.GetValue(controller) as string : null;
        }

        private void Toggle()
        {
            if (controller == null || controller.Facade == null || cycleIds.Length == 0) return;
            string current = CurrentId();
            int start = System.Array.IndexOf(cycleIds, current);
            for (int step = 1; step <= cycleIds.Length; step++)
            {
                string next = cycleIds[(start + step + cycleIds.Length) % cycleIds.Length];
                if (next == current || !controller.Facade.IsUnlocked(next)) continue;
                if (controller.SelectSummon(next)) SummonChoice.Id = next;
                return;
            }
        }

        private bool HiddenHere()
        {
            SceneFlow flow = SceneFlow.Instance;
            StageStep step = flow != null ? flow.CurrentStep : null;
            if (step != null && hiddenStageTypes != null)
                for (int i = 0; i < hiddenStageTypes.Length; i++)
                    if (hiddenStageTypes[i] == step.type) return true;

            if (hiddenScenes != null)
            {
                for (int s = 0; s < SceneManager.sceneCount; s++)
                {
                    string loaded = SceneManager.GetSceneAt(s).name;
                    for (int i = 0; i < hiddenScenes.Length; i++)
                        if (loaded == hiddenScenes[i]) return true;
                }
            }
            return false;
        }
    }
}
