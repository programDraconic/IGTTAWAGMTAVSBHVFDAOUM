using System.Collections.Generic;
using Gagan.Summons;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace BuildGlue
{
    // Runs the Dating stage with dialogue trees instead of gifts.
    //
    // No scene wiring: it creates itself whenever the dating scene loads and switches off Wyatt's
    // DatingSceneController (his scripts are not edited).
    //
    //   * Which suitor: the file in Resources/DateScripts for this round (round = dates passed + failed).
    //     The step with Failure = EndRun (the last date) uses the script marked "final: true".
    //   * The suitor's happiness goes up and down with your answers; at 0 you fail on the spot,
    //     at max you pass on the spot, and when the conversation runs out you need "pass" or more.
    //   * Pass or fail is reported to SceneFlow (so the flow's own failure rules apply:
    //     Continue = back to the fight without the reward, EndRun = the run ends).
    //   * A pass unlocks the script's reward summon (Gagan's save) and equips it.
    public class GlueDatingController : MonoBehaviour
    {
        public const string DatingSceneName = "S3-S7-Dating";
        private const string ResourcePath = "DateScripts";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Hook()
        {
            SceneManager.sceneLoaded -= OnLoaded;
            SceneManager.sceneLoaded += OnLoaded;
        }

        private static void OnLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name != DatingSceneName) return;
            if (FindFirstObjectByType<GlueDatingController>() != null) return;
            GameObject go = new GameObject("Glue Dating");
            SceneManager.MoveGameObjectToScene(go, scene);   // unloads with the dating scene
            go.AddComponent<GlueDatingController>();
        }

        private enum Phase { Choosing, Continue, Ended }

        private DateScript script;
        private int round;
        private int happiness;
        private float shown;
        private Phase phase;
        private bool finished;
        private bool passed;
        private readonly List<DateChoice> remaining = new List<DateChoice>();
        private List<DateChoice> options = new List<DateChoice>();
        private string rewardNote = "";

        private TextMeshProUGUI titleText, hintText, speechText, barText;
        private RectTransform barFill;
        private Image barFillImage;
        private Button[] buttons = new Button[4];
        private TextMeshProUGUI[] buttonLabels = new TextMeshProUGUI[4];

        private void Awake()
        {
            // Wyatt's gift screen: switched off before its Start runs.
            MonoBehaviour[] all = FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None);
            for (int i = 0; i < all.Length; i++)
                if (all[i] != null && all[i].GetType().Name == "DatingSceneController") all[i].enabled = false;
        }

        private void Start()
        {
            ChooseScript();
            BuildUi();
            if (script == null)
            {
                phase = Phase.Ended;
                passed = true;
                speechText.text = "(No date scripts found in Resources/" + ResourcePath + ". Letting you through.)";
                SetOptions("Continue");
                return;
            }

            happiness = script.start;
            shown = happiness;
            remaining.AddRange(script.roots);
            titleText.text = (script.isFinal ? "The Final Date" : "Date " + (round + 1)) + "  -  " + script.suitorName;
            hintText.text = string.IsNullOrEmpty(script.hint) ? "" : "Hint: " + script.hint;
            ShowRoot(script.intro);
        }

        // ---------- picking this round's script ----------

        private void ChooseScript()
        {
            round = 0;
            bool wantFinal = false;
            RunSessionRunner runner = RunSessionRunner.Instance;
            if (runner != null && runner.Session != null)
            {
                RunProgressData progress = runner.Session.Data.Get<RunProgressData>();
                round = progress.datesPassed + progress.datesFailed;
            }
            SceneFlow flow = SceneFlow.Instance;
            if (flow != null && flow.CurrentStep != null) wantFinal = flow.CurrentStep.onFailure == FailureBehavior.EndRun;

            TextAsset[] files = Resources.LoadAll<TextAsset>(ResourcePath);
            System.Array.Sort(files, (a, b) => string.CompareOrdinal(a.name, b.name));

            List<DateScript> normal = new List<DateScript>();
            List<DateScript> finals = new List<DateScript>();
            List<string> warnings = new List<string>();
            for (int i = 0; i < files.Length; i++)
            {
                if (files[i].name.StartsWith("_")) continue;   // _README and other notes
                DateScript parsed = DateScript.Parse(files[i].name, files[i].text, warnings);
                if (parsed.roots.Count == 0) continue;
                (parsed.isFinal ? finals : normal).Add(parsed);
            }
            for (int i = 0; i < warnings.Count; i++) Debug.LogWarning("DateScripts: " + warnings[i]);

            if (wantFinal && finals.Count > 0) script = finals[finals.Count - 1];
            else if (normal.Count > 0) script = normal[Mathf.Min(round, normal.Count - 1)];
            else if (finals.Count > 0) script = finals[finals.Count - 1];
        }

        // ---------- conversation ----------

        private void ShowRoot(string speech)
        {
            if (remaining.Count == 0) { End(happiness >= script.pass); return; }
            options = new List<DateChoice>(remaining);
            speechText.text = speech;
            phase = Phase.Choosing;
            ShowOptions();
        }

        private void Pick(int index)
        {
            if (finished) return;

            if (phase == Phase.Ended) { Finish(); return; }
            if (phase == Phase.Continue) { ShowRoot("<i>(" + script.suitorName + " waits to see what you'll say next.)</i>"); return; }

            if (index < 0 || index >= options.Count) return;
            DateChoice choice = options[index];

            // The tree you started is used up whether it went well or badly.
            if (remaining.Contains(choice)) remaining.Remove(choice);

            happiness = Mathf.Clamp(happiness + choice.delta, 0, script.max);
            string sign = choice.delta >= 0 ? "+" + choice.delta : choice.delta.ToString();
            string color = choice.delta >= 0 ? "#7CFC9A" : "#FF7C7C";
            speechText.text = "<i>You: " + choice.playerLine + "</i>\n\n<b>" + script.suitorName + ":</b> " + choice.reply +
                              "  <color=" + color + ">(" + sign + ")</color>";

            if (happiness <= 0) { End(false); return; }
            if (happiness >= script.max) { End(true); return; }

            if (choice.EndsBranch)
            {
                phase = Phase.Continue;
                options = new List<DateChoice>();
                SetOptions("Continue");
            }
            else
            {
                options = new List<DateChoice>(choice.children);
                ShowOptions();
            }
        }

        private void End(bool pass)
        {
            phase = Phase.Ended;
            passed = pass;
            string body = pass ? script.passText : script.failText;
            rewardNote = "";

            if (pass && !string.IsNullOrEmpty(script.reward))
            {
                SummonGameController summons = FindFirstObjectByType<SummonGameController>();
                if (summons != null)
                {
                    summons.UnlockSummon(script.reward);   // already unlocked is fine
                    if (summons.SelectSummon(script.reward)) SummonChoice.Id = script.reward;
                    rewardNote = "\n\n<color=#FFD24A>New ally: " + SummonToggleHud.PrettyName(script.reward) + "</color>";
                }
            }

            string tail = pass
                ? (script.isFinal ? "\n\n<color=#7CFC9A>She approves. (Barely.)</color>" : "\n\n<color=#7CFC9A>Date passed.</color>")
                : (script.isFinal ? "\n\n<color=#FF7C7C>She does not approve.</color>" : "\n\n<color=#FF7C7C>Date failed. Back to the fight, no ally this time.</color>");
            speechText.text = (speechText.text.Length > 0 && phase == Phase.Ended ? speechText.text + "\n\n" : "") + body + rewardNote + tail;
            SetOptions(pass ? "Continue" : (script.isFinal ? "..." : "Back to the fight"));
        }

        private void Finish()
        {
            if (finished) return;
            SceneFlow flow = SceneFlow.Instance;
            if (flow == null)
            {
                Debug.Log("GlueDatingController: no SceneFlow here (test mode). Date " + (passed ? "passed." : "failed."));
                return;
            }
            // A false return means a transition is already running; the button simply works again next click.
            finished = flow.CompleteStage(passed ? StageOutcome.Success : StageOutcome.Failure);
        }

        // ---------- per-frame ----------

        private void Update()
        {
            if (script == null || barFill == null) return;
            shown = Mathf.MoveTowards(shown, happiness, Time.unscaledDeltaTime * 6f);
            float fraction = Mathf.Clamp01(shown / script.max);
            barFill.anchorMax = new Vector2(fraction, 1f);
            barFillImage.color = Color.Lerp(new Color(0.9f, 0.2f, 0.2f), new Color(0.3f, 0.85f, 0.4f), fraction);
            barText.text = "Happiness  " + happiness + " / " + script.max + "   (need " + script.pass + ")";
        }

        // ---------- UI ----------

        private void ShowOptions()
        {
            string[] labels = new string[options.Count];
            for (int i = 0; i < options.Count; i++) labels[i] = options[i].playerLine;
            SetOptions(labels);
        }

        private void SetOptions(params string[] labels)
        {
            int count = Mathf.Min(labels.Length, buttons.Length);
            for (int i = 0; i < buttons.Length; i++)
            {
                bool on = i < count;
                buttons[i].gameObject.SetActive(on);
                if (!on) continue;
                buttonLabels[i].text = labels[i];
                RectTransform r = (RectTransform)buttons[i].transform;
                float y = 40f + (count - 1 - i) * 104f;
                r.offsetMin = new Vector2(160f, y);
                r.offsetMax = new Vector2(-160f, y + 90f);
            }
        }

        private void BuildUi()
        {
            GameObject canvasObject = new GameObject("DatingCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            Transform root = canvasObject.transform;

            Panel("Backdrop", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.03f, 0.08f, 0.11f, 0.88f));

            titleText = Label("Title", root, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(60f, -120f), new Vector2(-60f, -30f),
                46f, TextAlignmentOptions.Left, Color.white);
            titleText.fontStyle = FontStyles.Bold;

            RectTransform bar = Panel("Bar", root, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-450f, -190f), new Vector2(450f, -150f),
                new Color(0f, 0f, 0f, 0.7f)).rectTransform;
            Image fill = Panel("Fill", bar, Vector2.zero, Vector2.one, new Vector2(3f, 3f), new Vector2(-3f, -3f), Color.green);
            barFill = fill.rectTransform;
            barFillImage = fill;
            if (script != null)
            {
                float p = Mathf.Clamp01((float)script.pass / script.max);
                Panel("PassMark", bar, new Vector2(p, 0f), new Vector2(p, 1f), new Vector2(-2f, -8f), new Vector2(2f, 8f), Color.white);
            }
            barText = Label("BarText", bar, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, 24f, TextAlignmentOptions.Center, Color.white);

            hintText = Label("Hint", root, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(120f, -260f), new Vector2(-120f, -205f),
                28f, TextAlignmentOptions.Center, new Color(1f, 0.86f, 0.35f));
            hintText.fontStyle = FontStyles.Italic;

            Texture2D portrait = LoadPortrait();
            float speechLeft = 160f;
            if (portrait != null)
            {
                RectTransform frame = NewRect("PortraitFrame", root, Vector2.zero, Vector2.zero, new Vector2(60f, 520f), new Vector2(460f, 830f));
                RawImage image = NewRect("Portrait", frame, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject.AddComponent<RawImage>();
                image.texture = portrait;
                image.raycastTarget = false;
                AspectRatioFitter fitter = image.gameObject.AddComponent<AspectRatioFitter>();
                fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
                fitter.aspectRatio = (float)portrait.width / portrait.height;
                speechLeft = 500f;
            }

            Panel("SpeechBox", root, Vector2.zero, Vector2.one, new Vector2(speechLeft, 510f), new Vector2(-160f, -280f), new Color(0f, 0f, 0f, 0.5f));
            speechText = Label("Speech", root, Vector2.zero, Vector2.one, new Vector2(speechLeft + 40f, 530f), new Vector2(-200f, -300f),
                36f, TextAlignmentOptions.Center, Color.white);

            for (int i = 0; i < buttons.Length; i++)
            {
                GameObject go = new GameObject("Option" + (i + 1), typeof(RectTransform), typeof(Image), typeof(Button));
                go.transform.SetParent(root, false);
                RectTransform r = (RectTransform)go.transform;
                r.anchorMin = new Vector2(0f, 0f);
                r.anchorMax = new Vector2(1f, 0f);
                Image image = go.GetComponent<Image>();
                image.color = new Color(0.85f, 0.9f, 0.95f, 0.97f);
                Button button = go.GetComponent<Button>();
                button.targetGraphic = image;
                ColorBlock colors = button.colors;
                colors.normalColor = new Color(0.18f, 0.28f, 0.35f, 1f);
                colors.highlightedColor = new Color(0.32f, 0.48f, 0.58f, 1f);
                colors.pressedColor = new Color(0.12f, 0.2f, 0.25f, 1f);
                colors.selectedColor = colors.normalColor;
                button.colors = colors;
                int captured = i;
                button.onClick.AddListener(() => Pick(captured));
                buttons[i] = button;
                buttonLabels[i] = Label("Text", go.transform, Vector2.zero, Vector2.one, new Vector2(24f, 4f), new Vector2(-24f, -4f),
                    32f, TextAlignmentOptions.Center, Color.white);
                go.SetActive(false);
            }
        }

        private Texture2D LoadPortrait()
        {
            if (script == null || string.IsNullOrEmpty(script.portrait)) return null;
            Texture2D t = Resources.Load<Texture2D>("Portraits/" + script.portrait);
            if (t == null) t = Resources.Load<Texture2D>("DatePortraits/" + script.portrait);
            if (t == null) Debug.LogWarning("GlueDatingController: portrait '" + script.portrait + "' not found in Resources/Portraits or Resources/DatePortraits.");
            return t;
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

        private static TextMeshProUGUI Label(string name, Transform parent, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax,
            float size, TextAlignmentOptions align, Color color)
        {
            TextMeshProUGUI text = NewRect(name, parent, aMin, aMax, oMin, oMax).gameObject.AddComponent<TextMeshProUGUI>();
            text.fontSize = size;
            text.alignment = align;
            text.color = color;
            text.raycastTarget = false;
            return text;
        }
    }
}
