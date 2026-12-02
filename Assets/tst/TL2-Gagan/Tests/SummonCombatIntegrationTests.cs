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
    private sealed class UnlockedOrbitingProfile : ISummonSaveRepository
    {
        public ProfileMemento Load() => new ProfileMemento(new[] { "orbiting" });
        public void Save(ProfileMemento snapshot) { }
    }

    [UnityTest]
    public IEnumerator OrbitingHitsRealEnemyPrefabOnlyInRangeAndWhilePlaying()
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
        controller.ConfigureScene(player.transform, new UnlockedOrbitingProfile());
        yield return null;
        yield return null;
        Assert.IsTrue(controller.HasRuntimeSummon);
        Assert.AreEqual("orbiting", controller.Facade.ActiveSummon.SummonId);

        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/prefabs/TL3-Shenghao/Enemy.prefab");
        Assert.IsNotNull(prefab, "Use the teammate's actual enemy prefab, not a mock target.");
        var enemy = Object.Instantiate(prefab, player.transform.position + Vector3.right * 50f, Quaternion.identity);
        enemy.name = "Orbiting combat verification enemy";
        foreach (var behaviour in enemy.GetComponentsInChildren<MonoBehaviour>())
            if (behaviour.GetType().Name == "EnemyController") behaviour.enabled = false;
        var body = enemy.GetComponent<Rigidbody2D>();
        if (body != null) body.bodyType = RigidbodyType2D.Kinematic;
        var health = enemy.GetComponent<EnemyHealth>();
        Assert.IsNotNull(health, "Production enemy must expose the team's hit API.");
        int hits = 0;
        Application.LogCallback observeHit = (message, trace, kind) =>
        {
            if (message.StartsWith("Orbiting combat verification enemy: hit received;")) hits++;
        };
        Application.logMessageReceived += observeHit;
        try
        {
            yield return new WaitForSeconds(1f);
            Assert.AreEqual(0, hits, "Orbiting must not hit enemies outside its weapon range.");
            Assert.IsTrue(enemy != null);
            Assert.IsTrue(runner.Session.RequestPause(PauseReason.Player));
            enemy.transform.position = player.transform.position + Vector3.right;
            yield return new WaitForSecondsRealtime(0.6f);
            Assert.AreEqual(0, hits, "Paused summons must not damage enemies.");
            Assert.IsTrue(enemy != null);
            Assert.IsTrue(runner.Session.Resume());
            deadline = Time.realtimeSinceStartup + 4f;
            while (enemy != null && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.AreEqual(1, hits, "The summon alone must deliver the prefab's lethal hit.");
            Assert.IsTrue(enemy == null, "The real enemy death/despawn path must run.");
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
}
