using UnityEngine;

namespace BuildGlue
{
    // Remembers the menu's difficulty choice between sessions (PlayerPrefs) and re-applies it to
    // LaunchIntent at startup, so New Game, Continue and dev launches all see the saved choice.
    public static class DifficultyPersistence
    {
        private const string Key = "BuildGlue.Difficulty";

        public static Difficulty Load()
        {
            int value = PlayerPrefs.GetInt(Key, (int)Difficulty.Medium);
            return (Difficulty)Mathf.Clamp(value, 0, 2);
        }

        public static void Save(Difficulty difficulty)
        {
            PlayerPrefs.SetInt(Key, (int)difficulty);
            PlayerPrefs.Save();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void ApplySaved()
        {
            LaunchIntent.Difficulty = Load();
        }
    }
}
