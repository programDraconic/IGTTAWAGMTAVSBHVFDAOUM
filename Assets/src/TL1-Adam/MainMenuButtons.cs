using UnityEngine;
using UnityEngine.SceneManagement;

// Put on the main menu and wire to its buttons.
public class MainMenuButtons : MonoBehaviour
{
    [SerializeField] private GameObject continueButton;   // hidden when there is no save

    void Start()
    {
        if (continueButton != null)
            continueButton.SetActive(RunSaveStore.HasDefaultSave);
    }

    public void Play()
    {
        LaunchIntent.Begin(LaunchMode.NewGame);
        SceneManager.LoadScene(SceneFlow.RuntimeSceneName);
    }

    public void Continue()
    {
        LaunchIntent.Begin(LaunchMode.Continue);
        SceneManager.LoadScene(SceneFlow.RuntimeSceneName);
    }

    // 0 = Easy, 1 = Medium, 2 = Hard (hook to a dropdown or three buttons).
    public void SetDifficulty(int level)
    {
        LaunchIntent.Difficulty = (Difficulty)Mathf.Clamp(level, 0, 2);
    }

    public void Quit()
    {
        Application.Quit();
    }
}
