using System;
using System.Collections.Generic;

// Shared runtime player data. Any script can read PlayerStats.Shared.Level / XP
// and write through GainXP, SetXP, or SetLevel.
//
// CHANGE FROM THE ORIGINAL: the instance now lives in the run's data bag
// (RunSession.Data), so it is reset on a new run, restored on a retry and
// written to / loaded from the save file. Its public API is the same.
// What changed inside: the persisted values are public fields (JsonUtility
// can't save private-set properties or HashSets), with read-only properties
// on top so existing code like PlayerStats.Shared.Level still compiles.
[Serializable]
public class PlayerStats : IRunData
{
    // Used only when no RuntimeEnvironment is loaded (a scene run on its own).
    private static PlayerStats fallback;

    public static PlayerStats Shared
    {
        get
        {
            RunSessionRunner runner = RunSessionRunner.Instance;
            if (runner != null) return runner.Session.Data.Get<PlayerStats>();

            if (fallback == null) fallback = new PlayerStats();
            return fallback;
        }
    }

    // ---- Saved values (public fields so they can be saved) ----
    public int level = 1;
    public int xp = 0;                  // XP toward the next level
    public int pendingLevelUps = 0;
    public int rerollsRemaining = 3;
    public int banishesRemaining = 3;
    public List<string> banished = new List<string>();

    public int Shards = 0;
    public int Health = 50;
    public int MaxHealth = 100;
    public int OtherRewards = 0;

    public int Damage = 10;
    public float MoveSpeed = 5f;
    public float AttackSpeed = 1f;
    public int Armor = 0;

    [NonSerialized] private float protectionRemaining;
    [NonSerialized] private float protectionUntil;
    [NonSerialized] private bool deathReported;
    public bool IsDead => Health <= 0;
    public bool IsInvulnerable => protectionRemaining > 0f && UnityEngine.Time.time < protectionUntil;
    public event Action PlayerDied;

    // ---- Same read API as before ----
    public int Level => level;
    public int XP => xp;
    public int XPToNextLevel => 100 + (level - 1) * 50;
    public int PendingLevelUps => pendingLevelUps;

    // Shared, run-wide card resources; other scripts may read them.
    public int RerollsRemaining => rerollsRemaining;
    public int BanishesRemaining => banishesRemaining;
    public ICollection<string> BanishedCards => new List<string>(banished).AsReadOnly();

    // Other systems can subscribe to these notifications to refresh UI, etc.
    // (Events are not saved; subscribers stay attached when a save is loaded.)
    public event Action<int> LevelChanged;
    public event Action<int, int> XPChanged; // current XP, next threshold

    public bool UseReroll(bool hasActiveChoice = false)
    {
        if ((!hasActiveChoice && pendingLevelUps <= 0) || rerollsRemaining <= 0) return false;
        rerollsRemaining--;
        return true;
    }

    public bool TryBanishCard(string title, bool hasActiveChoice = false)
    {
        if ((!hasActiveChoice && pendingLevelUps <= 0) || banishesRemaining <= 0 ||
            string.IsNullOrEmpty(title) || banished.Contains(title) ||
            UpgradeDeck.AvailableCount(new HashSet<string>(banished)) <= 1) return false;
        banishesRemaining--;
        banished.Add(title);
        return true;
    }

    // Invoke when starting a fresh run (not between levels).
    public void ResetCardResources()
    {
        rerollsRemaining = 3;
        banishesRemaining = 3;
        banished.Clear();
    }

    // Called by the run flow when a new run starts (IRunData).
    public void ResetForNewRun()
    {
        level = 1;
        xp = 0;
        pendingLevelUps = 0;
        ResetCardResources();

        Shards = 0;
        Health = 50;          // the original default. Change if the run should start at full health.
        MaxHealth = 100;
        OtherRewards = 0;
        Damage = 10;
        MoveSpeed = 5f;
        AttackSpeed = 1f;
        Armor = 0;
        protectionRemaining = 0f;
        protectionUntil = 0f;
        deathReported = false;

        LevelChanged?.Invoke(level);
        XPChanged?.Invoke(xp, XPToNextLevel);
    }

    public void GainXP(int amount)
    {
        if (amount <= 0) return;
        SetXP(xp + amount);
    }

    // Set progress within the current level. Values over the requirement
    // automatically grant levels and queue one card choice per level gained.
    public void SetXP(int amount)
    {
        xp = Math.Max(0, amount);
        while (xp >= XPToNextLevel)
        {
            xp -= XPToNextLevel;
            level++;
            pendingLevelUps++;
            LevelChanged?.Invoke(level);
        }
        XPChanged?.Invoke(xp, XPToNextLevel);
    }

    // For milestones, debugging, or scripted rewards. Increasing the level
    // queues the corresponding number of upgrade choices.
    public void SetLevel(int newLevel)
    {
        newLevel = Math.Max(1, newLevel);
        if (newLevel == level) return;
        if (newLevel > level) pendingLevelUps += newLevel - level;
        else pendingLevelUps = 0; // no outdated choices after a level reduction
        level = newLevel;
        xp = Math.Min(xp, XPToNextLevel - 1);
        LevelChanged?.Invoke(level);
        XPChanged?.Invoke(xp, XPToNextLevel);
    }

    public bool ConsumePendingUpgrade()
    {
        if (pendingLevelUps <= 0) return false;
        pendingLevelUps--;
        return true;
    }

    public void Heal(int amount)
    {
        RestoreHealth(amount);
    }

    public int RestoreHealth(int amount)
    {
        if (amount <= 0 || IsDead) return 0;
        int current = Math.Max(0, Health);
        int gained = Math.Min(amount, Math.Max(0, Math.Max(1, MaxHealth) - current));
        Health = current + gained;
        return gained;
    }

    public void InitialiseHealth()
    {
        MaxHealth = Math.Max(1, MaxHealth);
        Health = MaxHealth;
        protectionRemaining = 0f;
        protectionUntil = 0f;
        deathReported = false;
    }

    public void TickHealth(float deltaTime)
    {
        if (deltaTime <= 0f || float.IsNaN(deltaTime) || float.IsInfinity(deltaTime)) return;
        protectionRemaining = Math.Max(0f, protectionRemaining - deltaTime);
    }

    // Existing callers keep this API and use the same health rules as the TL6 controller.
    public void TakeDamage(int amount, bool ignoreArmor = false)
    {
        ApplyHealthDamage(amount, 0.5f, ignoreArmor);
    }

    public int ApplyHealthDamage(int amount, float protectionSeconds, bool ignoreArmor = false)
    {
        if (protectionSeconds < 0f || float.IsNaN(protectionSeconds) || float.IsInfinity(protectionSeconds))
            throw new ArgumentOutOfRangeException(nameof(protectionSeconds));
    
        // A restored player (retry, Continue) has health again, so clear the old death flag.
        if (Health > 0) deathReported = false;
    
        if (amount <= 0 || IsDead || IsInvulnerable) return 0;
    
        int damage = ignoreArmor ? amount : Math.Max(0, amount - Math.Max(0, Armor));
        int lost = Math.Min(Math.Max(0, Health), damage);
        if (lost == 0) return 0;
    
        Health -= lost;
        protectionRemaining = protectionSeconds;
        // The clock also expires protection when damage is called without a TL6 controller.
        protectionUntil = UnityEngine.Time.time + protectionSeconds;
        if (Health == 0) ReportDeath();
        return lost;
    }
    
    private void ReportDeath()
    {
        if (deathReported) return;
        deathReported = true;
        PlayerDied?.Invoke();
        SceneFlow flow = SceneFlow.Instance;
        if (flow != null) flow.CompleteStage(StageOutcome.Failure);
    }
}
