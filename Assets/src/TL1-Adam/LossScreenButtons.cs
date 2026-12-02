using UnityEngine;
using UnityEngine.SceneManagement;

// Put on the Canvas of S9-Loss. Wire the buttons' On Click to Retry() and Quit().
public class LossScreenButtons : MonoBehaviour
{
    [Tooltip("Only used if the scene is run on its own, without RuntimeEnvironment.")]
    [SerializeField] private string titleScene = "S0-MainMenu";

    // Back to the title screen.
    public void Retry()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(titleScene);
    }

    public void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;   // Application.Quit() does nothing in the Editor
#else
        Application.Quit();
#endif
    }
}