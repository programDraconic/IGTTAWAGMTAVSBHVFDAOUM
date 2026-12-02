using System.Collections;
using Gagan.Summons;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class CombatArenaIntegrationTests
{
    private sealed class TemporaryProfile : ISummonSaveRepository
    {
        public ProfileMemento Saved = new ProfileMemento(new[] { "orbiting", "hunting" });
        public ProfileMemento Load() => Saved;
        public void Save(ProfileMemento snapshot) { Saved = snapshot; }
    }
    private static IEnumerator WaitForStage(StageType type)
    {
        float deadline = Time.realtimeSinceStartup + 15f;
        while (Time.realtimeSinceStartup < deadline)
        {
            var flow = SceneFlow.Instance;
            var runner = RunSessionRunner.Instance;
            if (flow != null && !flow.IsTransitioning && flow.CurrentStep != null && flow.CurrentStep.type == type &&
                runner != null && runner.Session.IsRunActive && runner.Session.CurrentState.RunsSimulation) yield break;
            yield return null;
        }
        Assert.Fail("Did not reach playable stage: " + type);
    }
    [UnityTest]
    public IEnumerator CombatDatingCombatPreservesRunHealthAndCompanionUnlocks()
    {
        yield return new EnterPlayMode();
        DatingFeature.ClearCarryOver();
        var profile = new TemporaryProfile();
        UnityEngine.Events.UnityAction<Scene, LoadSceneMode> wire = (scene, mode) =>
        {
            var summons = Object.FindAnyObjectByType<SummonGameController>();
            var player = GameObject.FindGameObjectWithTag("Player");
            if (summons != null) summons.ConfigureScene(player != null ? player.transform : null, profile);
        };
        SceneManager.sceneLoaded += wire;
        try
        {
            EditorSceneManager.LoadSceneInPlayMode("Assets/scenes/S3-S7-GameplayLoop.unity",
                new LoadSceneParameters(LoadSceneMode.Single));
            yield return WaitForStage(StageType.Combat);
            var arena = Object.FindAnyObjectByType<CombatArenaController>();
            Assert.IsNotNull(arena);
            Assert.IsTrue(arena.Ready);
            Assert.IsNotNull(arena.Player.GetComponent<Rigidbody2D>());
            Assert.AreEqual(4, arena.RemainingEnemies);
            Assert.IsFalse(arena.CompleteRound(), "A live encounter must not be skipped.");
            Assert.IsNotNull(Object.FindAnyObjectByType<SniperAttack>().GetComponent<EnemyHealth>());
            var runner = RunSessionRunner.Instance;
            var session = runner.Session;
            var runId = session.RunId;
            foreach (var enemy in Object.FindObjectsByType<EnemyController>()) enemy.enabled = false;
            foreach (var sniper in Object.FindObjectsByType<SniperAttack>()) sniper.enabled = false;
            PlayerStats.Shared.Health = 42;
            foreach (var enemy in Object.FindObjectsByType<EnemyHealth>())
                while (!enemy.IsDead) enemy.TakeHit();
            yield return null;
            Assert.AreEqual(0, arena.RemainingEnemies);
            Assert.IsTrue(arena.CompleteRound());
            yield return WaitForStage(StageType.Dating);
            Assert.AreSame(session, RunSessionRunner.Instance.Session, "Dating must preserve RuntimeEnvironment.");
            Assert.AreEqual(runId, session.RunId);
            Assert.AreEqual(42, PlayerStats.Shared.Health);
            var dating = Object.FindAnyObjectByType<DatingSceneController>();
            Assert.IsNotNull(dating);
            dating.Leave();
            yield return WaitForStage(StageType.Combat);
            Assert.AreSame(session, RunSessionRunner.Instance.Session);
            Assert.AreEqual(runId, session.RunId);
            Assert.AreEqual(42, PlayerStats.Shared.Health);
            Assert.AreEqual(4, Object.FindAnyObjectByType<CombatArenaController>().RemainingEnemies);
            var controller = Object.FindAnyObjectByType<SummonGameController>();
            Assert.IsTrue(controller.Facade.IsUnlocked("orbiting"));
            Assert.IsTrue(controller.Facade.IsUnlocked("hunting"));
            Assert.IsTrue(controller.SelectSummon("hunting"));
            yield return null;
            yield return null;
            Assert.IsTrue(controller.HasRuntimeSummon);
        }
        finally
        {
            SceneManager.sceneLoaded -= wire;
            DatingFeature.ClearCarryOver();
        }
        yield return new ExitPlayMode();
    }
    [UnityTest]
    public IEnumerator SniperPrefabAcceptsSummonHitsAndRejectsFurtherHitsAfterDeath()
    {
        yield return new EnterPlayMode();
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/prefabs/TL3-Shenghao/ShrimpSniper.prefab");
        var enemy = Object.Instantiate(prefab, new Vector3(1000, 1000, 0), Quaternion.identity);
        var health = enemy.GetComponent<EnemyHealth>();
        Assert.IsNotNull(health);
        var target = new SummonEnemyTarget(health);
        var weapon = new SummonWeaponAdapter(() => new PistolWeapon(new WeaponData {
            range = 4, magazineSize = 12, cooldown = 0.75f
        }, 0.75f));
        for (int i = 0; i < 3; i++)
            Assert.IsTrue(weapon.TryAttack(new AttackRequest("orbiting", enemy.transform.position, target), i));
        Assert.IsTrue(health.IsDead);
        Assert.IsFalse(target.IsValid);
        Assert.IsFalse(weapon.TryAttack(new AttackRequest("orbiting", enemy.transform.position, target), 4f));
        yield return null;
        Assert.IsTrue(enemy == null);
        yield return new ExitPlayMode();
    }
}
