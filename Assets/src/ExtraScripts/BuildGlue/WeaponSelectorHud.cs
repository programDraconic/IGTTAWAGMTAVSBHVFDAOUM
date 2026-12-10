
using System.Collections;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace BuildGlue
{
    // Clickable / touchable weapon bar for the HUD in RuntimeEnvironment.
    //
    // Setup: add this component to the HudRoot object (the one HudController shows and hides).
    // It builds its own UI at runtime, finds the current scene's PistolInput, and shows one slot per weapon
    // with the weapon's sprite and a hint such as "[1] Pistol", plus a "[R] Reload" button (for touch screens).
    // The 1-4 hotkeys and R keep working.
    //
    // Reload: when a reload finishes, every other gun is topped up too (turn off with Reload All Guns).
    // The "out of ammo" prompt is replaced by this component's own text (PistolInput's prompt is hidden).
    //
    // It is hidden in scenes listed in Hidden Scenes and on the stage types in Hidden Stage Types
    // (default: Dating, Win, Loss). Edit either list in the Inspector.
    //
    // PistolInput keeps its data private, so this reads it by reflection and calls its methods;
    // PistolInput is not edited.
    public class WeaponSelectorHud : MonoBehaviour
    {
        [Header("Where the selector is OFF")]
        [Tooltip("Stage types where the selector is hidden. Win is a stage type because the win scene is also used as the hub.")]
        [SerializeField] private StageType[] hiddenStageTypes = { StageType.Dating, StageType.Win, StageType.Loss };
        [Tooltip("Scene names where the selector is hidden. Edit freely.")]
        [SerializeField] private string[] hiddenScenes = { "S3-S7-Dating", "S9-Loss" };

        [Header("Reload")]
        [SerializeField] private bool reloadAllGuns = true;
        [SerializeField] private bool showReloadButton = true;
        [SerializeField] private string outOfAmmoHint = "Press R or select a new weapon to reload";
        [SerializeField] private string outOfAmmoHintTouch = "Tap Reload or select a new weapon to reload";
        [SerializeField, Min(8)] private int hintFontSize = 20;
        [SerializeField] private Color hintTextColor = Color.yellow;

        [Header("Layout (canvas units)")]
        [SerializeField] private Vector2 slotSize = new Vector2(100f, 100f);
        [SerializeField, Min(0f)] private float spacing = 10f;
        [SerializeField] private Vector2 anchoredPosition = new Vector2(0f, 24f);   // from bottom centre

        [Header("Look")]
        [SerializeField] private Color normalColor = new Color(0f, 0f, 0f, 0.55f);
        [SerializeField] private Color selectedColor = new Color(1f, 0.8f, 0.25f, 0.9f);
        [SerializeField] private Color hintColor = Color.white;
        [Tooltip("Optional. Used only when a weapon has no sprite on its visual object.")]
        [SerializeField] private Sprite[] fallbackIcons;

        private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

        private class SlotView
        {
            public Image background;
        }

        private PistolInput pistol;
        private FieldInfo slotsField;
        private FieldInfo indexField;
        private FieldInfo reloadingField;
        private FieldInfo weaponsField;
        private FieldInfo reloadRoutineField;
        private FieldInfo promptColorField;
        private MethodInfo equipMethod;
        private MethodInfo reloadMethod;

        private IList slotList;
        private GameObject panel;
        private CanvasGroup group;
        private Image reloadBackground;
        private Button reloadButton;
        private readonly System.Collections.Generic.List<SlotView> slots = new System.Collections.Generic.List<SlotView>();
        private float nextSearch;
        private int lastIndex = -2;
        private bool lastInteractable;
        private bool wasReloading;
        private int reloadingSlot = -1;
        private GUIStyle hintStyle;

        private void Awake()
        {
            slotsField = typeof(PistolInput).GetField("weaponSlots", Flags);
            indexField = typeof(PistolInput).GetField("currentIndex", Flags);
            reloadingField = typeof(PistolInput).GetField("isReloading", Flags);
            weaponsField = typeof(PistolInput).GetField("runtimeWeapons", Flags);
            reloadRoutineField = typeof(PistolInput).GetField("reloadRoutine", Flags);
            promptColorField = typeof(PistolInput).GetField("reloadPromptColor", Flags);
            equipMethod = typeof(PistolInput).GetMethod("EquipWeapon", Flags);
            reloadMethod = typeof(PistolInput).GetMethod("ReloadRoutine", Flags);

            if (slotsField == null || indexField == null || equipMethod == null)
            {
                Debug.LogWarning("WeaponSelectorHud: PistolInput changed (weaponSlots/currentIndex/EquipWeapon not found). Selector disabled.", this);
                enabled = false;
            }
        }

        private void OnDisable()
        {
            // The HUD root is hidden (loss screen, pause menu...): take the bar with it.
            if (panel != null) panel.SetActive(false);
        }

        private void OnDestroy()
        {
            if (panel != null) Destroy(panel);
        }

        private void Update()
        {
            if (pistol == null)
            {
                if (panel != null) panel.SetActive(false);
                if (Time.unscaledTime >= nextSearch)
                {
                    nextSearch = Time.unscaledTime + 0.5f;
                    TryBind();
                }
                if (pistol == null) return;
            }

            TrackReload();

            bool show = !HiddenHere();
            if (panel != null && panel.activeSelf != show) panel.SetActive(show);
            if (!show || panel == null) return;

            Refresh();
        }

        // ---------- visibility ----------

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

        // ---------- binding to the scene's PistolInput ----------

        private void TryBind()
        {
            PistolInput found = FindFirstObjectByType<PistolInput>();
            if (found == null) return;

            IList list = slotsField.GetValue(found) as IList;
            if (list == null || list.Count == 0) return;

            pistol = found;
            slotList = list;
            wasReloading = false;
            reloadingSlot = -1;

            // Our own out-of-ammo text replaces PistolInput's "R to reload" label.
            if (promptColorField != null)
            {
                Color original = (Color)promptColorField.GetValue(pistol);
                if (original.a > 0f) hintTextColor = original;
                promptColorField.SetValue(pistol, Color.clear);
            }

            Build(list);
        }

        private void Build(IList list)
        {
            if (panel != null) Destroy(panel);
            slots.Clear();
            lastIndex = -2;
            reloadBackground = null;
            reloadButton = null;

            Canvas canvas = GetComponentInParent<Canvas>();
            Transform parent = canvas != null ? canvas.rootCanvas.transform : transform;

            panel = new GameObject("WeaponSelector", typeof(RectTransform), typeof(CanvasGroup));
            panel.transform.SetParent(parent, false);
            group = panel.GetComponent<CanvasGroup>();

            int count = list.Count;
            bool reloadSlot = showReloadButton && reloadMethod != null;
            int total = count + (reloadSlot ? 1 : 0);

            RectTransform rect = (RectTransform)panel.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.sizeDelta = new Vector2(total * slotSize.x + (total - 1) * spacing, slotSize.y);
            rect.anchoredPosition = anchoredPosition;

            for (int i = 0; i < count; i++)
                slots.Add(BuildSlot(rect, list[i], i));

            if (reloadSlot) BuildReloadSlot(rect, count);
        }

        private SlotView BuildSlot(RectTransform parent, object slotData, int index)
        {
            GameObject go = new GameObject("Slot" + (index + 1), typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);

            RectTransform rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 0f);
            rect.sizeDelta = slotSize;
            rect.anchoredPosition = new Vector2(index * (slotSize.x + spacing), 0f);

            Image background = go.GetComponent<Image>();
            background.color = normalColor;

            Button button = go.GetComponent<Button>();
            button.targetGraphic = background;
            button.transition = Selectable.Transition.None;
            int captured = index;
            button.onClick.AddListener(() => Select(captured));

            // Weapon sprite
            GameObject iconObject = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            iconObject.transform.SetParent(go.transform, false);
            RectTransform iconRect = (RectTransform)iconObject.transform;
            iconRect.anchorMin = new Vector2(0f, 0.3f);
            iconRect.anchorMax = new Vector2(1f, 1f);
            iconRect.offsetMin = new Vector2(8f, 0f);
            iconRect.offsetMax = new Vector2(-8f, -8f);
            Image icon = iconObject.GetComponent<Image>();
            icon.sprite = IconFor(slotData, index);
            icon.enabled = icon.sprite != null;
            icon.preserveAspect = true;
            icon.raycastTarget = false;

            // Hint under the sprite: "[1] Pistol"
            AddLabel(go.transform, "Hint", "[" + (index + 1) + "] " + NameFor(slotData, index),
                new Vector2(0f, 0f), new Vector2(1f, 0.3f));

            return new SlotView { background = background };
        }

        private void BuildReloadSlot(RectTransform parent, int index)
        {
            GameObject go = new GameObject("ReloadSlot", typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);

            RectTransform rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 0f);
            rect.sizeDelta = slotSize;
            rect.anchoredPosition = new Vector2(index * (slotSize.x + spacing), 0f);

            reloadBackground = go.GetComponent<Image>();
            reloadBackground.color = normalColor;

            reloadButton = go.GetComponent<Button>();
            reloadButton.targetGraphic = reloadBackground;
            reloadButton.transition = Selectable.Transition.None;
            reloadButton.onClick.AddListener(StartReload);

            AddLabel(go.transform, "Hint", "[R]\nReload", new Vector2(0f, 0f), new Vector2(1f, 1f));
        }

        private void AddLabel(Transform parent, string name, string text, Vector2 anchorMin, Vector2 anchorMax)
        {
            GameObject hintObject = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            hintObject.transform.SetParent(parent, false);
            RectTransform hintRect = (RectTransform)hintObject.transform;
            hintRect.anchorMin = anchorMin;
            hintRect.anchorMax = anchorMax;
            hintRect.offsetMin = new Vector2(4f, 2f);
            hintRect.offsetMax = new Vector2(-4f, 0f);
            TextMeshProUGUI label = hintObject.GetComponent<TextMeshProUGUI>();
            label.text = text;
            label.alignment = TextAlignmentOptions.Center;
            label.color = hintColor;
            label.enableAutoSizing = true;
            label.fontSizeMin = 8f;
            label.fontSizeMax = 18f;
            label.raycastTarget = false;
        }

        private Sprite IconFor(object slotData, int index)
        {
            FieldInfo visualField = slotData.GetType().GetField("visual", Flags);
            GameObject visual = visualField != null ? visualField.GetValue(slotData) as GameObject : null;
            if (visual != null)
            {
                SpriteRenderer renderer = visual.GetComponentInChildren<SpriteRenderer>(true);
                if (renderer != null && renderer.sprite != null) return renderer.sprite;
            }
            return fallbackIcons != null && index < fallbackIcons.Length ? fallbackIcons[index] : null;
        }

        private static string NameFor(object slotData, int index)
        {
            FieldInfo nameField = slotData.GetType().GetField("displayName", Flags);
            string name = nameField != null ? nameField.GetValue(slotData) as string : null;
            return string.IsNullOrEmpty(name) ? "Weapon " + (index + 1) : name;
        }

        // ---------- per-frame state ----------

        private void Refresh()
        {
            int current = CurrentIndex();
            if (current != lastIndex)
            {
                lastIndex = current;
                for (int i = 0; i < slots.Count; i++)
                    slots[i].background.color = i == current ? selectedColor : normalColor;
            }

            bool reloading = IsReloading();
            bool interactable = PoolEnemySpawner.SimulationRunning() && !reloading;
            if (interactable != lastInteractable || group.interactable != interactable)
            {
                lastInteractable = interactable;
                group.interactable = interactable;
                group.alpha = interactable ? 1f : 0.6f;
            }

            if (reloadButton != null)
            {
                bool canReload = !reloading && !CurrentIsFull();
                reloadButton.interactable = canReload;
                // Light the reload button up when the current gun is empty.
                reloadBackground.color = canReload && !CurrentHasAmmo() ? selectedColor : normalColor;
            }
        }

        private int CurrentIndex()
        {
            return (int)indexField.GetValue(pistol);
        }

        private bool IsReloading()
        {
            return reloadingField != null && (bool)reloadingField.GetValue(pistol);
        }

        private WeaponBase[] Weapons()
        {
            return weaponsField != null ? weaponsField.GetValue(pistol) as WeaponBase[] : null;
        }

        private int MagazineSize(int slotIndex)
        {
            if (slotList == null || slotIndex < 0 || slotIndex >= slotList.Count) return int.MaxValue;
            FieldInfo dataField = slotList[slotIndex].GetType().GetField("data", Flags);
            WeaponData data = dataField != null ? dataField.GetValue(slotList[slotIndex]) as WeaponData : null;
            return data != null ? data.magazineSize : int.MaxValue;
        }

        private bool CurrentHasAmmo()
        {
            WeaponBase[] weapons = Weapons();
            int current = CurrentIndex();
            return weapons == null || current < 0 || current >= weapons.Length || weapons[current].HasAmmo;
        }

        private bool CurrentIsFull()
        {
            WeaponBase[] weapons = Weapons();
            int current = CurrentIndex();
            if (weapons == null || current < 0 || current >= weapons.Length) return true;
            return weapons[current].CurrentAmmo >= MagazineSize(current);
        }

        // ---------- actions ----------

        private void Select(int index)
        {
            if (pistol == null || equipMethod == null) return;
            if (IsReloading() || !PoolEnemySpawner.SimulationRunning()) return;   // same rules as the hotkeys
            equipMethod.Invoke(pistol, new object[] { index });
        }

        // Same as pressing R: only if the current gun is not already full.
        private void StartReload()
        {
            if (pistol == null || reloadMethod == null) return;
            if (IsReloading() || !PoolEnemySpawner.SimulationRunning() || CurrentIsFull()) return;

            IEnumerator routine = reloadMethod.Invoke(pistol, null) as IEnumerator;
            if (routine == null) return;

            Coroutine started = pistol.StartCoroutine(routine);
            if (reloadRoutineField != null) reloadRoutineField.SetValue(pistol, started);   // so PistolInput can stop it later
        }

        // When a reload ends, top up every other gun as well.
        private void TrackReload()
        {
            bool reloading = IsReloading();
            if (reloading && !wasReloading)
            {
                reloadingSlot = CurrentIndex();
            }
            else if (!reloading && wasReloading)
            {
                WeaponBase[] weapons = Weapons();
                // Only a reload that actually completed (a cancelled one leaves the gun not full).
                if (reloadAllGuns && weapons != null && reloadingSlot >= 0 && reloadingSlot < weapons.Length &&
                    weapons[reloadingSlot].CurrentAmmo >= MagazineSize(reloadingSlot))
                {
                    for (int i = 0; i < weapons.Length; i++)
                        if (i != reloadingSlot && weapons[i].CurrentAmmo < MagazineSize(i)) weapons[i].Reload();
                }
                reloadingSlot = -1;
            }
            wasReloading = reloading;
        }

        // ---------- out-of-ammo prompt ----------

        private void OnGUI()
        {
            if (pistol == null || panel == null || !panel.activeSelf) return;
            if (IsReloading() || CurrentHasAmmo()) return;
            if (Mathf.FloorToInt(Time.unscaledTime / 0.5f) % 2 != 0) return;   // blink

            if (hintStyle == null)
            {
                hintStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter };
            }
            hintStyle.fontSize = hintFontSize;
            hintStyle.normal.textColor = hintTextColor;

            bool hasKeyboard = Keyboard.current != null;
            string text = hasKeyboard ? outOfAmmoHint : outOfAmmoHintTouch;
            float height = hintFontSize * 1.8f;
            GUI.Label(new Rect(0f, Screen.height * 0.9f - height * 0.5f, Screen.width, height), text, hintStyle);
        }
    }
}
