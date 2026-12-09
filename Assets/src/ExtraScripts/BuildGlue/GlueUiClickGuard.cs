using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace BuildGlue
{
    // PistolInput fires on every left click, even when the click lands on a UI button (the weapon selector,
    // the HUD pause button, pause menu buttons...). This makes that click not shoot: on the frame the mouse
    // goes down over a Button/Selectable, PistolInput is switched off until the end of that frame.
    // (PistolInput then waits for the mouse button to be released before firing again.)
    // Created automatically at startup; lives across scenes. Does not edit PistolInput.
    [DefaultExecutionOrder(-100)]
    public class GlueUiClickGuard : MonoBehaviour
    {
        private static readonly List<RaycastResult> Results = new List<RaycastResult>();
        private static readonly FieldInfo ReloadingField =
            typeof(PistolInput).GetField("isReloading", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);

        private PistolInput suppressed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            if (FindFirstObjectByType<GlueUiClickGuard>() != null) return;
            GameObject host = new GameObject("GlueUiClickGuard");
            DontDestroyOnLoad(host);
            host.AddComponent<GlueUiClickGuard>();
        }

        private void Update()
        {
            Mouse mouse = Mouse.current;
            EventSystem events = EventSystem.current;
            if (mouse == null || events == null || !mouse.leftButton.wasPressedThisFrame) return;
            if (!TopmostIsSelectable(events, mouse.position.ReadValue())) return;

            PistolInput pistol = FindFirstObjectByType<PistolInput>();
            // While reloading PistolInput ignores clicks anyway, and switching it off would cancel the reload.
            if (pistol != null && pistol.enabled && !IsReloading(pistol))
            {
                pistol.enabled = false;
                suppressed = pistol;
            }
        }

        private void LateUpdate()
        {
            if (suppressed == null) return;
            suppressed.enabled = true;
            suppressed = null;
        }

        private static bool IsReloading(PistolInput pistol)
        {
            return ReloadingField != null && (bool)ReloadingField.GetValue(pistol);
        }

        // Only a Button-like control counts. Full-screen non-interactive UI (fades, overlays) must not block firing.
        private static bool TopmostIsSelectable(EventSystem events, Vector2 position)
        {
            PointerEventData data = new PointerEventData(events) { position = position };
            Results.Clear();
            events.RaycastAll(data, Results);
            if (Results.Count == 0 || Results[0].gameObject == null) return false;
            return Results[0].gameObject.GetComponentInParent<Selectable>() != null;
        }
    }
}
