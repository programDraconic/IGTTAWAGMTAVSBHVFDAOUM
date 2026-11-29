using System;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using Gagan.Summons;

public class SummonSystemTests
{
    private sealed class MemorySave : ISummonSaveRepository
    {
        public ProfileMemento Saved = new ProfileMemento(Array.Empty<string>());
        public bool Fail;
        public ProfileMemento Load() => Saved;
        public void Save(ProfileMemento snapshot)
        { if (Fail) throw new IOException("Injected failure"); Saved = snapshot; }
    }
    private sealed class Target : ISummonTarget
    {
        public string Id => "enemy";
        public bool Valid = true;
        public bool IsValid => Valid;
        public Vector2 Position => new Vector2(3, 0);
    }
    private sealed class Attacks : ISummonAttackService
    {
        public int Calls;
        public bool TryAttack(AttackRequest request, float time) { Calls++; return true; }
    }
    [Test]
    public void DuplicateUnlock100TimesStoresExactlyOneId()
    {
        var facade = new SummonFacade(new MemorySave());
        Assert.AreEqual(UnlockResult.UnlockSucceeded, facade.UnlockSummon("orbiting"));
        for (int i = 0; i < 99; i++)
            Assert.AreEqual(UnlockResult.AlreadyUnlocked, facade.UnlockSummon("orbiting"));
        CollectionAssert.AreEquivalent(new[] { "orbiting" }, facade.CaptureProfile().UnlockedIds);
        Assert.AreEqual(UnlockResult.InvalidSummonId, facade.UnlockSummon("missing"));
    }
    [Test]
    public void FailedSaves50TimesRestoreLastValidMemento()
    {
        var store = new MemorySave(); var facade = new SummonFacade(store);
        facade.UnlockSummon("orbiting"); store.Fail = true;
        for (int i = 0; i < 50; i++)
        {
            Assert.AreEqual(UnlockResult.SaveFailed, facade.UnlockSummon("hunting"));
            CollectionAssert.AreEquivalent(new[] { "orbiting" }, facade.CaptureProfile().UnlockedIds);
            CollectionAssert.AreEquivalent(new[] { "orbiting" }, store.Load().UnlockedIds);
        }
    }
    [Test]
    public void SnapshotCannotBeMutatedThroughReturnedArray()
    {
        var profile = new PlayerProfile(); profile.Unlock("orbiting", 3);
        var snapshot = profile.Capture(); snapshot.UnlockedIds[0] = "invalid";
        profile.Unlock("hunting", 7); profile.Restore(snapshot);
        Assert.IsTrue(profile.IsUnlocked("orbiting")); Assert.IsFalse(profile.IsUnlocked("hunting"));
        Assert.AreEqual(3, profile.PermanentBonus);
    }
    [Test]
    public void DiskPersistence200CyclesRestoresExactIds()
    {
        string directory = Path.Combine(Path.GetTempPath(), "gagan-tests-" + Guid.NewGuid());
        string path = Path.Combine(directory, "profile.json");
        try
        {
            var repository = new SaveRepository(path);
            foreach (string id in new[] { "orbiting", "hunting", "totem", "revenge" })
                for (int i = 0; i < 50; i++)
                {
                    repository.Save(new ProfileMemento(new[] { id }, 4));
                    CollectionAssert.AreEqual(new[] { id }, new SaveRepository(path).Load().UnlockedIds);
                    Assert.AreEqual(4, repository.Load().PermanentBonus);
                }
        }
        finally { if (Directory.Exists(directory)) Directory.Delete(directory, true); }
    }
    [Test]
    public void InvalidTargets100TimesNeverReachAttackService()
    {
        var attacks = new Attacks(); var facade = new SummonFacade(new MemorySave(), attacks);
        facade.UnlockSummon("hunting"); facade.InitializeRun("hunting", Vector2.zero);
        var target = new Target { Valid = false };
        for (int i = 0; i < 100; i++) Assert.IsFalse(facade.UpdateSummons(Vector2.zero, target, false, 0.1f));
        Assert.AreEqual(0, attacks.Calls);
        Assert.AreEqual("Hunting: no valid target", facade.ActiveSummon.LastBehavior);
    }
    [Test]
    public void Cleanup100RunsStopsUpdatesAndPreservesUnlock()
    {
        var attacks = new Attacks(); var facade = new SummonFacade(new MemorySave(), attacks);
        facade.UnlockSummon("orbiting");
        for (int i = 0; i < 100; i++)
        {
            Assert.IsTrue(facade.InitializeRun("orbiting", Vector2.zero));
            Summon previous = facade.ActiveSummon;
            facade.EndRun(); Assert.IsFalse(previous.Active); Assert.IsNull(facade.ActiveSummon);
            Assert.IsFalse(facade.UpdateSummons(Vector2.zero, new Target(), true, 1f));
            Assert.IsTrue(facade.IsUnlocked("orbiting"));
        }
        Assert.AreEqual(0, attacks.Calls);
    }
    [Test]
    public void OrbitMaintainsRadiusAndTracksMovingPlayer()
    {
        Summon summon = new OrbitingSummon(2, 90);
        summon.UpdateBehavior(new SummonContext(Vector2.zero, deltaTime: 1f));
        Assert.That(Vector2.Distance(summon.Position, new Vector2(0, 2)), Is.LessThan(0.001f));
        var player = new Vector2(10, 6);
        summon.UpdateBehavior(new SummonContext(player, deltaTime: 3f));
        Assert.That(Vector2.Distance(summon.Position, player + Vector2.right * 2), Is.LessThan(0.001f));
    }
    [Test]
    public void TotemStaysAtDeploymentAndHuntingMovesTowardTarget()
    {
        Summon totem = new TotemSummon();
        totem.UpdateBehavior(new SummonContext(Vector2.one));
        totem.UpdateBehavior(new SummonContext(Vector2.one * 20, deltaTime: 1));
        Assert.AreEqual(Vector2.one, totem.Position);
        Summon hunter = new HuntingSummon();
        hunter.UpdateBehavior(new SummonContext(Vector2.zero, "enemy", deltaTime: 0.5f,
            targetPosition: new Vector2(10, 0)));
        Assert.AreEqual(new Vector2(2, 0), hunter.Position);
    }
    [Test]
    public void RevengeOnlyAttacksWhenTriggeredAndPauseDoesNotAttack()
    {
        var attacks = new Attacks(); var facade = new SummonFacade(new MemorySave(), attacks);
        facade.UnlockSummon("revenge"); facade.InitializeRun("revenge", Vector2.zero);
        Assert.IsFalse(facade.UpdateSummons(Vector2.zero, new Target(), false, 1f));
        Assert.IsFalse(facade.UpdateSummons(Vector2.zero, new Target(), true, 0f));
        Assert.IsTrue(facade.UpdateSummons(Vector2.zero, new Target(), true, 1f));
        Assert.AreEqual(1, attacks.Calls);
    }
    [Test]
    public void EachSubclassDispatches25TimesThroughBaseReference()
    {
        for (int i = 0; i < 25; i++)
        {
            Summon[] summons = { new OrbitingSummon(), new HuntingSummon(), new TotemSummon(), new RevengeSummon() };
            string[] expected = { "Orbiting around the player", "Hunting target: enemy",
                "Totem holding its deployment position", "Revenge response triggered" };
            for (int j = 0; j < summons.Length; j++)
            {
                summons[j].UpdateBehavior(new SummonContext(Vector2.zero, "enemy", true, 0.1f));
                Assert.AreEqual(expected[j], summons[j].LastBehavior);
            }
        }
    }
    [Test]
    public void CorruptSaveIsRetainedAndCannotBeOverwrittenByUnlock()
    {
        string path = Path.Combine(Path.GetTempPath(), "gagan-corrupt-" + Guid.NewGuid() + ".json");
        try
        {
            const string original = "{\"version\":99,\"unlockedIds\":[\"orbiting\"]}";
            File.WriteAllText(path, original);
            var facade = new SummonFacade(new SaveRepository(path));
            Assert.IsNotNull(facade.LoadError);
            Assert.AreEqual(UnlockResult.SaveFailed, facade.UnlockSummon("hunting"));
            Assert.AreEqual(original, File.ReadAllText(path));
        }
        finally { if (File.Exists(path)) File.Delete(path); }
    }
    [Test]
    public void WeaponAdapterEnforcesRangeCooldownAndResetsBetweenRuns()
    {
        var gameObject = new GameObject("test target");
        try
        {
            var health = gameObject.AddComponent<EnemyHealth>();
            // Do not kill in EditMode: this test checks dispatch using two hits.
            // Awake is not called automatically on an ordinary EditMode object.
            typeof(EnemyHealth).GetMethod("Awake", System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.NonPublic).Invoke(health, null);
            var target = new SummonEnemyTarget(health);
            var adapter = new SummonWeaponAdapter(() => new PistolWeapon(new WeaponData {
                magazineSize = 2, range = 4, cooldown = 1f
            }, 1f));
            Assert.IsFalse(adapter.TryAttack(new AttackRequest("orbiting", Vector2.one * 100, target), 0));
            Assert.IsTrue(adapter.TryAttack(new AttackRequest("orbiting", Vector2.zero, target), 0));
            Assert.IsFalse(adapter.TryAttack(new AttackRequest("orbiting", Vector2.zero, target), 0.5f));
            adapter.ResetForRun();
            Assert.IsTrue(adapter.TryAttack(new AttackRequest("orbiting", Vector2.zero, target), 0));
            gameObject.SetActive(false);
            Assert.IsFalse(adapter.TryAttack(new AttackRequest("orbiting", Vector2.zero, target), 2));
        }
        finally { UnityEngine.Object.DestroyImmediate(gameObject); }
    }
    [Test]
    public void PlayerPrefsRepositoryReloadsExactSnapshotWithoutTouchingOtherKeys()
    {
        string key = "gagan-unit-test-" + Guid.NewGuid();
        try
        {
            var repository = new PlayerPrefsSaveRepository(key);
            Assert.AreEqual(0, repository.Load().UnlockedIds.Length);
            repository.Save(new ProfileMemento(new[] { "totem", "revenge" }, 3));
            var loaded = new PlayerPrefsSaveRepository(key).Load();
            CollectionAssert.AreEquivalent(new[] { "totem", "revenge" }, loaded.UnlockedIds);
            Assert.AreEqual(3, loaded.PermanentBonus);
        }
        finally { PlayerPrefs.DeleteKey(key); PlayerPrefs.Save(); }
    }
    [Test]
    public void FullProfileRoundTripsRelationshipsAndPermanentRewardRecords()
    {
        string directory = Path.Combine(Path.GetTempPath(), "gagan-full-" + Guid.NewGuid());
        try
        {
            var dates = new System.Collections.Generic.Dictionary<string, RelationshipSnapshot> {
                { "shrimp", new RelationshipSnapshot(10, RelationshipStage.Warm, 2) }
            };
            var bonuses = new[] { new PermanentBonusRecord("shrimp", RelationshipStage.Tolerating,
                "Permanent bonus: +5 max HP") };
            var snapshot = new ProfileMemento(new[] { "orbiting" }, 3, dates, bonuses);
            dates.Clear(); snapshot.Relationships.Clear(); snapshot.Rewards[0] = null;
            var repository = new SaveRepository(Path.Combine(directory, "profile.json"));
            repository.Save(snapshot);
            var loaded = repository.Load();
            Assert.AreEqual(10, loaded.Relationships["shrimp"].Affection);
            Assert.AreEqual(RelationshipStage.Warm, loaded.Relationships["shrimp"].Stage);
            Assert.AreEqual(2, loaded.Relationships["shrimp"].GiftsGiven);
            Assert.AreEqual("Permanent bonus: +5 max HP", loaded.Rewards[0].Reward);
            Assert.AreEqual(3, loaded.PermanentBonus);
        }
        finally { if (Directory.Exists(directory)) Directory.Delete(directory, true); }
    }
    [Test]
    public void VersionOneMigratesWithoutLosingExistingUnlocks()
    {
        string directory = Path.Combine(Path.GetTempPath(), "gagan-migration-" + Guid.NewGuid());
        string path = Path.Combine(directory, "profile.json");
        try
        {
            Directory.CreateDirectory(directory);
            File.WriteAllText(path, "{\"version\":1,\"unlockedIds\":[\"hunting\"],\"permanentBonus\":2}");
            var repository = new SaveRepository(path);
            var migrated = repository.Load();
            Assert.AreEqual(0, migrated.Relationships.Count);
            Assert.AreEqual(0, migrated.Rewards.Length);
            Assert.AreEqual(2, migrated.PermanentBonus);
            CollectionAssert.AreEqual(new[] { "hunting" }, migrated.UnlockedIds);
            repository.Save(migrated);
            StringAssert.Contains("\"version\": 2", File.ReadAllText(path));
        }
        finally { if (Directory.Exists(directory)) Directory.Delete(directory, true); }
    }
    [Test]
    public void BonusRegistrationIsIdempotentAndFailedDatingSaveRollsBackProfile()
    {
        var repository = new MemorySave(); var facade = new SummonFacade(repository);
        var dating = new DatingController(); dating.EnterDatingPhase();
        var award = new RelationshipUnlock(dating.CurrentSuitor.Id, RelationshipStage.Tolerating,
            "Permanent bonus: +5 max HP");
        for (int i = 0; i < 5; i++) Assert.IsTrue(facade.SaveDatingProgress(dating, award));
        Assert.AreEqual(1, facade.GetPermanentBonuses().Length);
        var originalStage = facade.CaptureProfile().Relationships[dating.CurrentSuitor.Id].Stage;
        repository.Fail = true;
        dating.CurrentSuitor.State.Restore(new RelationshipSnapshot(10, RelationshipStage.Warm, 0));
        Assert.IsFalse(facade.SaveDatingProgress(dating, null, "orbiting"));
        Assert.IsFalse(facade.IsUnlocked("orbiting"));
        Assert.AreEqual(originalStage, facade.CaptureProfile().Relationships[dating.CurrentSuitor.Id].Stage);
        Assert.AreEqual(1, facade.GetPermanentBonuses().Length);
    }
    [Test]
    public void ResetIsTransactionalAndClearsAllProfileDataOnlyAfterSaveSucceeds()
    {
        var repository = new MemorySave(); var facade = new SummonFacade(repository);
        facade.UnlockSummon("orbiting"); facade.InitializeRun("orbiting", Vector2.zero);
        repository.Fail = true; Assert.IsFalse(facade.ResetProfile());
        Assert.IsTrue(facade.IsUnlocked("orbiting")); Assert.IsNotNull(facade.ActiveSummon);
        repository.Fail = false; Assert.IsTrue(facade.ResetProfile());
        Assert.IsFalse(facade.IsUnlocked("orbiting")); Assert.IsNull(facade.ActiveSummon);
        Assert.AreEqual(0, repository.Load().UnlockedIds.Length);
        Assert.AreEqual(0, facade.CaptureProfile().Relationships.Count);
        Assert.AreEqual(0, facade.GetPermanentBonuses().Length);
    }
}
