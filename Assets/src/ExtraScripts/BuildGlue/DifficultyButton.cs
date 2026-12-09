using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BuildGlue
{
    // Put this on the main menu's difficulty Button. It wires its own click, so the Button's OnClick
    // list can stay empty. Each click cycles Easy -> Medium -> Hard and saves the choice.
    // The label is found automatically in the button's children if you don't assign one.
    public class DifficultyButton : MonoBehaviour
    {
        [SerializeField] private TMP_Text label;
        [SerializeField] private string prefix = "Difficulty: ";

        private void Awake()
        {
            LaunchIntent.Difficulty = DifficultyPersistence.Load();
            if (label == null) label = GetComponentInChildren<TMP_Text>();

            Button button = GetComponent<Button>();
            if (button != null) button.onClick.AddListener(Cycle);
            else Debug.LogWarning("DifficultyButton: put this script on a UI Button.", this);
        }

        private void OnEnable()
        {
            Refresh();
        }

        public void Cycle()
        {
            Set((Difficulty)(((int)LaunchIntent.Difficulty + 1) % 3));
        }

        public void Set(Difficulty difficulty)
        {
            LaunchIntent.Difficulty = difficulty;
            DifficultyPersistence.Save(difficulty);
            Refresh();
        }

        private void Refresh()
        {
            if (label != null) label.text = prefix + LaunchIntent.Difficulty;
        }
    }
}
