using System;

public enum Difficulty { Easy, Medium, Hard }

// Player numbers that must survive scene changes. (TL6 may take this over:
// it's a plain container, so ownership can move without touching the flow code.)
[Serializable]
public class PlayerStatsData : IRunData
{
    public const int DefaultMaxHealth = 100;

    public int xp;
    public int health = DefaultMaxHealth;
    public int maxHealth = DefaultMaxHealth;
    public int defense;

    public void ResetForNewRun()
    {
        xp = 0;
        health = DefaultMaxHealth;
        maxHealth = DefaultMaxHealth;
        defense = 0;
    }
}

// Where the run is and how hard it is. Owned by TL1 (the sequencer writes it).
[Serializable]
public class RunProgressData : IRunData
{
    public int stageIndex;                         // index into GameFlow.steps
    public Difficulty difficulty = Difficulty.Medium;
    public int enemySpawnPool = BasePoolFor(Difficulty.Medium);   // "points" enemies can be bought with
    public int datesPassed;                        // Dating reads this to make later dates easier
    public int datesFailed;

    public static int BasePoolFor(Difficulty difficulty)
    {
        switch (difficulty)
        {
            case Difficulty.Easy: return 630;
            case Difficulty.Hard: return 2520;
            default: return 1260;
        }
    }

    public void ResetForNewRun()
    {
        stageIndex = 0;
        difficulty = Difficulty.Medium;
        enemySpawnPool = BasePoolFor(Difficulty.Medium);
        datesPassed = 0;
        datesFailed = 0;
    }
}

// Later, e.g. for weapons (store IDs, not references):
//
// [Serializable]
// public class LoadoutData : IRunData
// {
//     public System.Collections.Generic.List<WeaponSlot> weapons = new System.Collections.Generic.List<WeaponSlot>();
//     public void ResetForNewRun() { weapons.Clear(); }
// }
// [Serializable] public class WeaponSlot { public string weaponId; public int ammo; }
