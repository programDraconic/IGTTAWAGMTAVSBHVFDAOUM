using System.Collections;
using Gagan.Summons;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class SummonCombatIntegrationTests
{
    private sealed class UnlockedSummonProfile : ISummonSaveRepository
    {
        private readonly string id;
        public UnlockedSummonProfile(string id) { this.id = id; }
        public ProfileMemento Load() => new ProfileMemento(new[] { id });
        public void Save(ProfileMemento snapshot) { }
    }

    [UnityTest]
    public IEnumerator OrbitingHitsRealEnemyPrefabOnlyInRangeAndWhilePlaying() => VerifyCombat("orbiting");

    [UnityTest]
    public IEnumerator HuntingChasesAndHitsRealEnemyOnlyWhilePlaying() => VerifyCombat("hunting");

    private IEnumerator VerifyCombat(string id)
    {
        yield return new EnterPlayMode();
        LaunchIntent.Begin(LaunchMode.NewGame);
        EditorSceneManager.LoadSceneInPlayMode("Assets/scenes/RuntimeEnvironment.unity",
            new LoadSceneParameters(LoadSceneMode.Single));
        float deadline = Time.realtimeSinceStartup + 12f;
        while ((RunSessionRunner.Instance == null || !RunSessionRunner.Instance.Session.IsRunActive ||
                !RunSessionRunner.Instance.Session.CurrentState.RunsSimulation) &&
               Time.realtimeSinceStartup < deadline)
            yield return null;
        var runner = RunSessionRunner.Instance;
        Assert.IsNotNull(runner, "The production tutorial must start the team run service.");
        Assert.IsTrue(runner.Session.IsRunActive);
        Assert.IsTrue(runner.Session.CurrentState.RunsSimulation);
        var player = GameObject.FindGameObjectWithTag("Player");
        Assert.IsNotNull(player);
        // Keep the fixture stationary and prevent player bullets from claiming the kill.
        foreach (var behaviour in Object.FindObjectsByType<MonoBehaviour>())
        {
            string type = behaviour.GetType().Name;
            if (type == "PistolInput" || type == "EnemyController" || type == "SniperAttack" ||
                type == "PlayerMovement" || type == "PlayerMovement2D")
                behaviour.enabled = false;
        }
        foreach (var existing in Object.FindObjectsByType<EnemyHealth>())
            existing.gameObject.SetActive(false);
        var controller = Object.FindAnyObjectByType<SummonGameController>();
        Assert.IsNotNull(controller);
        controller.ConfigureScene(player.transform, new UnlockedSummonProfile(id));
        yield return null;
        yield return null;
        Assert.IsTrue(controller.HasRuntimeSummon);
        Assert.AreEqual(id, controller.Facade.ActiveSummon.SummonId);

        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/prefabs/TL3-Shenghao/Enemy.prefab");
        Assert.IsNotNull(prefab, "Use the teammate's actual enemy prefab, not a mock target.");
        var enemy = Object.Instantiate(prefab, player.transform.position + Vector3.right * 50f, Quaternion.identity);
        enemy.name = "Summon combat verification enemy";
        foreach (var behaviour in enemy.GetComponentsInChildren<MonoBehaviour>())
            if (behaviour.GetType().Name == "EnemyController") behaviour.enabled = false;
        var body = enemy.GetComponent<Rigidbody2D>();
        if (body != null) body.bodyType = RigidbodyType2D.Kinematic;
        var health = enemy.GetComponent<EnemyHealth>();
        Assert.IsNotNull(health, "Production enemy must expose the team's hit API.");
        int hits = 0;
        Application.LogCallback observeHit = (message, trace, kind) =>
        {
            if (message.StartsWith("Summon combat verification enemy: hit received;")) hits++;
        };
        Application.logMessageReceived += observeHit;
        try
        {
            if (id == "hunting")
            {
                deadline = Time.realtimeSinceStartup + 4f;
                while (controller.Facade.ActiveSummon.LastBehavior == "Hunting: no valid target" &&
                       Time.realtimeSinceStartup < deadline) yield return null;
                Assert.That(controller.Facade.ActiveSummon.LastBehavior, Does.StartWith("Hunting target:"),
                    "The active enemy must be acquired by the periodic target scan.");
            }
            Vector2 before = controller.Facade.ActiveSummon.Position;
            // Explicit frame loop measures a full second of simulation even when
            // the EditMode runner enters Play Mode without changing runner type.
            float simulated = Time.time + 1f;
            deadline = Time.realtimeSinceStartup + 8f;
            while (Time.time < simulated && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.GreaterOrEqual(Time.time, simulated, "Simulation must advance before checking movement.");
            if (id == "hunting")
                Assert.Less(Vector2.Distance(controller.Facade.ActiveSummon.Position, enemy.transform.position),
                    Vector2.Distance(before, enemy.transform.position) - 2f, "Hunting must chase the target. Behavior=" + controller.Facade.ActiveSummon.LastBehavior +
                    " state=" + runner.Session.CurrentState.GetType().Name + " enemyActive=" + health.isActiveAndEnabled +
                    " scene=" + SceneManager.GetActiveScene().name);
            Assert.AreEqual(0, hits, "Summons must not hit enemies outside weapon range.");
            Assert.IsTrue(enemy != null);
            Assert.IsTrue(runner.Session.RequestPause(PauseReason.Player));
            enemy.transform.position = (Vector3)controller.Facade.ActiveSummon.Position + Vector3.right;
            deadline = Time.realtimeSinceStartup + 0.6f;
            while (Time.realtimeSinceStartup < deadline) yield return null;
            Assert.AreEqual(0, hits, "Paused summons must not damage enemies.");
            Assert.IsTrue(enemy != null);
            Assert.IsTrue(runner.Session.Resume());
            deadline = Time.realtimeSinceStartup + 4f;
            while (enemy != null && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.AreEqual(1, hits, "The summon alone must deliver the prefab's lethal hit.");
            Assert.IsTrue(enemy == null, "The real enemy death/despawn path must run.");
            var feedback = controller.GetComponent<SummonAttackFeedback>();
            Assert.AreEqual(1, feedback.ActiveShotCount, "One accepted hit must create one visible bolt.");
            var bolt = System.Array.Find(feedback.GetComponentsInChildren<LineRenderer>(), line => line.name == "Bolt");
            Assert.IsNotNull(bolt);
            Assert.IsTrue(bolt.enabled);
            Assert.IsNotNull(bolt.sharedMaterial.shader);
            Assert.IsTrue(runner.Session.RequestPause(PauseReason.Player));
            Vector3 pausedBolt = bolt.GetPosition(1);
            deadline = Time.realtimeSinceStartup + 0.2f;
            while (Time.realtimeSinceStartup < deadline) yield return null;
            Assert.AreEqual(pausedBolt, bolt.GetPosition(1), "Bullet animation must freeze with the run.");
            Assert.AreEqual(1, feedback.ActiveShotCount);
            Assert.IsTrue(runner.Session.Resume());
            controller.EndRun();
            Assert.AreEqual(0, feedback.ActiveShotCount, "Stopping a run must clear in-flight feedback.");
            Assert.AreEqual(0, feedback.GetComponentsInChildren<LineRenderer>().Length);
        }
        finally
        {
            Application.logMessageReceived -= observeHit;
            controller.EndRun();
            if (enemy != null) Object.Destroy(enemy);
            Time.timeScale = 1f;
        }
        yield return new ExitPlayMode();
    }
    private sealed class RelationshipProfile : ISummonSaveRepository
    {
        public ProfileMemento Saved = new ProfileMemento(new string[0]);
        public ProfileMemento Load() => Saved;
        public void Save(ProfileMemento snapshot) { Saved = snapshot; }
    }

    [UnityTest]
    public IEnumerator RealDatingRewardsUnlockBothSummonsAndSelectionReplacesView()
    {
        yield return new EnterPlayMode();
        LaunchIntent.Begin(LaunchMode.NewGame);
        EditorSceneManager.LoadSceneInPlayMode("Assets/scenes/RuntimeEnvironment.unity",
            new LoadSceneParameters(LoadSceneMode.Single));
        float deadline = Time.realtimeSinceStartup + 12f;
        while ((RunSessionRunner.Instance == null || !RunSessionRunner.Instance.Session.IsRunActive ||
                !RunSessionRunner.Instance.Session.CurrentState.RunsSimulation) &&
               Time.realtimeSinceStartup < deadline) yield return null;
        var player = GameObject.FindGameObjectWithTag("Player");
        var controller = Object.FindAnyObjectByType<SummonGameController>();
        Assert.IsNotNull(player);
        Assert.IsNotNull(controller);
        var profile = new RelationshipProfile();
        controller.ConfigureScene(player.transform, profile);
        DatingFeature.ClearCarryOver();
        var datingObject = new GameObject("Dating reward verification");
        var dating = datingObject.AddComponent<DatingFeature>();
        deadline = Time.realtimeSinceStartup + 0.4f;
        while (Time.realtimeSinceStartup < deadline) yield return null;
        Assert.IsFalse(controller.HasRuntimeSummon, "Companions must not run during dating.");
        Assert.IsFalse(controller.Facade.IsUnlocked("orbiting"));
        Assert.IsFalse(controller.Facade.IsUnlocked("hunting"));
        dating.Controller.OfferGift(Gift.BloodVial);
        Assert.IsTrue(dating.Controller.Advance());
        Assert.IsFalse(controller.Facade.IsUnlocked("orbiting"));
        dating.Controller.OfferGift(Gift.BloodVial);
        Assert.IsTrue(dating.Controller.Advance());
        Assert.AreEqual(RelationshipStage.Warm, dating.Controller.CurrentSuitor.State.Stage);
        Assert.IsTrue(controller.Facade.IsUnlocked("orbiting"));
        Assert.IsFalse(controller.Facade.IsUnlocked("hunting"));
        for (int i = 0; i < 4; i++) dating.Controller.OfferGift(Gift.BloodVial);
        Assert.IsTrue(dating.Controller.Advance());
        Assert.IsTrue(dating.Controller.Advance());
        Assert.AreEqual(RelationshipStage.Betrothed, dating.Controller.CurrentSuitor.State.Stage);
        CollectionAssert.AreEquivalent(new[] { "orbiting", "hunting" }, profile.Saved.UnlockedIds);
        Object.Destroy(datingObject);
        deadline = Time.realtimeSinceStartup + 0.4f;
        while (Time.realtimeSinceStartup < deadline) yield return null;
        DatingFeature.ClearCarryOver();
        // Recreate the facade from the saved snapshot, then exercise the same
        // selection method used by the in-game companion buttons.
        controller.ConfigureScene(player.transform, profile);
        Assert.IsTrue(controller.SelectSummon("hunting"));
        yield return null;
        yield return null;
        Assert.IsNotNull(GameObject.Find("Gagan hunting"));
        Assert.IsNull(GameObject.Find("Gagan orbiting"));
        Assert.IsTrue(controller.SelectSummon("orbiting"));
        yield return null;
        yield return null;
        Assert.IsNotNull(GameObject.Find("Gagan orbiting"));
        Assert.IsNull(GameObject.Find("Gagan hunting"));
        controller.EndRun();
        yield return new ExitPlayMode();
    }
}
