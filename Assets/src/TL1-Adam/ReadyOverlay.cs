using TMPro;
using UnityEngine;

// Shows "3 ... 2 ... 1" while the session is in ReadyState so nobody thinks
// the game froze. Put it in RuntimeEnvironment's overlay canvas.
public class ReadyOverlay : MonoBehaviour
{
    [SerializeField] private GameObject panel;   // hidden when not counting down
    [SerializeField] private TMP_Text label;

    void Update()
    {
        RunSessionRunner runner = RunSessionRunner.Instance;
        ReadyState ready = runner != null && runner.Session != null
            ? runner.Session.CurrentState as ReadyState
            : null;

        bool show = ready != null && runner.Session.IsRunActive;
        if (panel != null && panel.activeSelf != show) panel.SetActive(show);

        if (show && label != null)
            label.SetText("{0}", Mathf.CeilToInt(ready.Remaining));
    }
}
