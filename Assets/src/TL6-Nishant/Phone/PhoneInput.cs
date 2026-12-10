using System.Globalization;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TL6.PlayerCore
{
    public class PhoneInput : MonoBehaviour
    {
        public static Vector2 Move { get; private set; }
        public static Vector2 Aim { get; private set; } = Vector2.right;
        public static bool Firing { get; private set; }
        private static bool jumpPressed, jumpReleased;
        private int lastVisible = -1;

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] private static extern void ShowPhoneControls(int visible);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Create()
        {
            var host = new GameObject("Phone Input");
            DontDestroyOnLoad(host);
            host.AddComponent<PhoneInput>();
            Application.targetFrameRate = 60;
        }
#endif

        private void OnEnable() { SceneManager.sceneLoaded += OnSceneLoaded; }
        private void OnDestroy() { SceneManager.sceneLoaded -= OnSceneLoaded; ResetInput(); }
        private void OnSceneLoaded(Scene scene, LoadSceneMode mode) { ResetInput(); }
        private void OnApplicationFocus(bool focused) { if (!focused) ResetInput(); }

        private void Update()
        {
            var runner = RunSessionRunner.Instance;
            var flow = SceneFlow.Instance;
            var step = flow != null ? flow.CurrentStep : null;
            bool playing = runner != null && runner.Session.CurrentState.RunsSimulation &&
                step != null && step.type != StageType.Dating && step.type != StageType.Win && step.type != StageType.Loss;
            if (!playing) ResetInput();
#if UNITY_WEBGL && !UNITY_EDITOR
            int visible = !playing ? 0 : (step.type == StageType.RunGun ? 2 : 1);
            if (visible != lastVisible) { lastVisible = visible; ShowPhoneControls(visible); }
#endif
        }

        // The web page sends joystick positions as two numbers, like "0.5,-0.2".
        public void SetMove(string value) { Move = ReadVector(value); }
        public void SetAim(string value)
        {
            Vector2 direction = ReadVector(value);
            Firing = direction.sqrMagnitude > 0.04f;
            if (Firing) Aim = direction.normalized;
        }
        public void JumpDown() { jumpPressed = true; }
        public void JumpUp() { jumpReleased = true; }
        public static bool TakeJumpPress()
        {
            bool pressed = jumpPressed;
            jumpPressed = false;
            return pressed;
        }
        public static bool TakeJumpRelease()
        {
            bool released = jumpReleased;
            jumpReleased = false;
            return released;
        }

        private static Vector2 ReadVector(string value)
        {
            string[] parts = value.Split(',');
            if (parts.Length != 2 ||
                !float.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out float x) ||
                !float.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float y)) return Vector2.zero;
            return Vector2.ClampMagnitude(new Vector2(x, y), 1f);
        }

        public static void ResetInput()
        {
            Move = Vector2.zero;
            Firing = false;
            jumpPressed = jumpReleased = false;
        }
    }
}
