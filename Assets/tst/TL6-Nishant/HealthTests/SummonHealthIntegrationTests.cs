using System.Collections;
using Gagan.Summons;
using NUnit.Framework;
using TL6.PlayerCore;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class SummonHealthIntegrationTests
{
    private sealed class TemporaryProfile : ISummonSaveRepository
    {
        public ProfileMemento Load() => new ProfileMemento(new[] { "orbiting" });
        public void Save(ProfileMemento snapshot) { }
    }

    [UnityTearDown]
    public IEnumerator LeavePlayMode()
    {
        if (Application.isPlaying) yield return new ExitPlayMode();
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
    }

    [UnityTest]
    public IEnumerator CombatSummonStaysAfterDamageAndStopsAfterPlayerDeath()
    {
        yield return new EnterPlayMode();
        DatingFeature.ClearCarryOver();
        var profile = new TemporaryProfile();
        UnityEngine.Events.UnityAction<Scene, LoadSceneMode> connect = (scene, mode) =>
        {
            var summons = Object.FindAnyObjectByType<SummonGameController>();
            var player = GameObject.FindGameObjectWithTag("Player");
            if (summons != null && player != null) summons.ConfigureScene(player.transform, profile);
        };
        SceneManager.sceneLoaded += connect;
        try
        {
            EditorSceneManager.LoadSceneInPlayMode("Assets/scenes/S3-S7-GameplayLoop.unity",
                new LoadSceneParameters(LoadSceneMode.Single));
            // Loading a stage during a test needs the same runtime as pressing Play in the editor.
            LaunchIntent.Begin(LaunchMode.NewGame);
            LaunchIntent.DevScene = "S3-S7-GameplayLoop";
            EditorSceneManager.LoadSceneInPlayMode("Assets/scenes/RuntimeEnvironment.unity",
                new LoadSceneParameters(LoadSceneMode.Additive));
            float deadline = Time.realtimeSinceStartup + 15f;
            while (Time.realtimeSinceStartup < deadline)
            {
                var runner = RunSessionRunner.Instance;
                var flow = SceneFlow.Instance;
                if (flow != null && !flow.IsTransitioning && flow.CurrentStep != null &&
                    flow.CurrentStep.type == StageType.Combat && runner != null &&
                    runner.Session.IsRunActive && runner.Session.CurrentState.RunsSimulation) break;
                yield return null;
            }
            Assert.That(SceneFlow.Instance, Is.Not.Null);
            Assert.That(SceneFlow.Instance.IsTransitioning, Is.False);
            Assert.That(SceneFlow.Instance.CurrentStep.type, Is.EqualTo(StageType.Combat));
            Assert.That(RunSessionRunner.Instance.Session.CurrentState.RunsSimulation, Is.True);

            // Stop enemy hits so only the damage below affects this check.
            foreach (var enemy in Object.FindObjectsByType<EnemyHealth>())
                enemy.gameObject.SetActive(false);
            var controller = Object.FindAnyObjectByType<SummonGameController>();
            Assert.That(controller, Is.Not.Null);
            var playerObject = GameObject.FindGameObjectWithTag("Player");
            var health = playerObject.GetComponent<PlayerHealthController>();
            Assert.That(health, Is.Not.Null);
            PlayerStats.Shared.Armor = 0;
            health.Initialise();
            yield return null;
            Assert.That(controller.HasRuntimeSummon, Is.True);
            var facade = controller.Facade;
            Assert.That(facade.ActiveSummon, Is.Not.Null);

            Assert.That(health.ApplyDamage(10), Is.EqualTo(10));
            yield return null;
            Assert.That(PlayerStats.Shared.Health, Is.EqualTo(90));
            Assert.That(controller.HasRuntimeSummon, Is.True);
            Assert.That(facade.ActiveSummon, Is.Not.Null);

            // Reset protection, then check death stops the summon and only reports once.
            health.Initialise();
            int deaths = 0;
            health.PlayerDied += () => deaths++;
            health.ApplyDamage(1000);
            health.ApplyDamage(1000);
            yield return null;
            yield return null;
            Assert.That(PlayerStats.Shared.Health, Is.Zero);
            Assert.That(deaths, Is.EqualTo(1));
            Assert.That(facade.ActiveSummon, Is.Null);
            Assert.That(GameObject.Find("Gagan orbiting"), Is.Null);
        }
        finally
        {
            SceneManager.sceneLoaded -= connect;
            DatingFeature.ClearCarryOver();
        }
    }
}
