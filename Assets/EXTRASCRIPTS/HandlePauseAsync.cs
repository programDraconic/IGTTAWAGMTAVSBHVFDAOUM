using UnityEngine;
using UnityEngine.InputSystem;

// Drop this on one GameObject in each STAGE scene (not RuntimeEnvironment, not
// the main menu). Make that object a prefab so every scene gets the same one.
//
//  - Esc (or a gamepad's Start button) toggles the pause menu.
//  - UI buttons call TogglePause / OpenPause / ClosePause from their On Click list.
//
// The pause panel itself lives in RuntimeEnvironment (PauseMenu); this script
// only asks the run session to pause or resume.
public class HandlePauseAsync : MonoBehaviour
{
    [SerializeField] private Key pauseKey = Key.Escape;
    [SerializeField] private bool useGamepadStart = true;

    void Update()
    {
        bool pressed = Keyboard.current != null && Keyboard.current[pauseKey].wasPressedThisFrame;

        if (!pressed && useGamepadStart && Gamepad.current != null)
            pressed = Gamepad.current.startButton.wasPressedThisFrame;

        if (pressed) TogglePause();
    }

    // Esc key, or a button that should both open and close the menu.
    public void TogglePause()
    {
        RunSessionRunner runner = RunSessionRunner.Instance;
        if (runner == null)
        {
            Debug.LogWarning("HandlePauseAsync: no RunSessionRunner (is RuntimeEnvironment loaded?).");
            return;
        }
        runner.OnPausePressed();
    }

    // A HUD "pause" button.
    public void OpenPause()
    {
        RunSessionRunner runner = RunSessionRunner.Instance;
        if (runner == null) return;
        if (SceneFlow.Instance != null && SceneFlow.Instance.IsTransitioning) return;

        runner.Session.RequestPause(PauseReason.Player);
    }

    // A "back to game" button placed in a scene. Only closes a PLAYER pause,
    // so it can't dismiss the shop or a level-up screen.
    public void ClosePause()
    {
        RunSessionRunner runner = RunSessionRunner.Instance;
        if (runner == null) return;

        if (runner.Session.ActivePauseReason == PauseReason.Player)
            runner.Session.Resume();
    }
}