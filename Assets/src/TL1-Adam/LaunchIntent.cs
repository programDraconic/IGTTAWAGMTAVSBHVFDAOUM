public enum LaunchMode { NewGame, Continue }

// One-way note from the main menu (or the dev bootstrap) to RuntimeEnvironment:
// "how should this run start?" SceneFlow reads it once, then clears it.
public static class LaunchIntent
{
    public static LaunchMode Mode = LaunchMode.NewGame;
    public static Difficulty Difficulty = Difficulty.Medium;   // the menu's choice; survives Clear()
    public static string DevScene;                             // set by DevBootstrap

    public static void Begin(LaunchMode mode)
    {
        Mode = mode;
        DevScene = null;
    }

    public static void Clear()
    {
        Mode = LaunchMode.NewGame;
        DevScene = null;
    }
}
