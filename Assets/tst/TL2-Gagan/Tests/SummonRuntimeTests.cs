using System.Collections;
using Gagan.Summons;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class SummonRuntimeTests
{
    [UnityTest]
    public IEnumerator EveryCompanionUsesItsOwnUntintedArtAtConsistentWorldSize()
    {
        yield return new EnterPlayMode();
        EditorSceneManager.LoadSceneInPlayMode("Assets/src/TL2-Gagan/SummonCompleteDemo.unity",
            new LoadSceneParameters(LoadSceneMode.Single));
        yield return null;
        var controller = Object.FindAnyObjectByType<SummonGameController>();
        var player = GameObject.FindGameObjectWithTag("Player");
        var ids = new[] { "orbiting", "hunting", "totem", "revenge" };
        controller.ConfigureScene(player.transform, new MemoryRepository {
            Saved = new ProfileMemento(ids)
        });
        var seen = new System.Collections.Generic.HashSet<Sprite>();
        foreach (string id in ids)
        {
            Assert.IsTrue(controller.SelectSummon(id));
            yield return null;
            yield return null;
            var view = GameObject.Find("Gagan " + id).GetComponent<SpriteRenderer>();
            var expected = Resources.Load<Sprite>("GaganSummons/" + id);
            Assert.IsNotNull(expected, id + " art must be included in builds.");
            Assert.AreSame(expected, view.sprite);
            Assert.IsTrue(seen.Add(view.sprite), "Each type needs distinct art.");
            Assert.AreEqual(Color.white, view.color, "Do not tint the colored sprites.");
            Assert.That(Mathf.Max(view.bounds.size.x, view.bounds.size.y), Is.EqualTo(0.85f).Within(0.02f));
        }
        controller.EndRun();
        yield return new ExitPlayMode();
    }
    private sealed class MemoryRepository : ISummonSaveRepository
    {
        public ProfileMemento Saved = new ProfileMemento(new[] { "revenge" });
        public bool Fail;
        public ProfileMemento Load() => Saved;
        public void Save(ProfileMemento snapshot)
        { if (Fail) throw new System.IO.IOException("Injected failure"); Saved = snapshot; }
    }
    [UnityTest]
    public IEnumerator Stop100RunsDestroysHelperAndDoesNotFallBackToProductionMode()
    {
        yield return new EnterPlayMode();
        EditorSceneManager.LoadSceneInPlayMode("Assets/src/TL2-Gagan/SummonCompleteDemo.unity",
            new LoadSceneParameters(LoadSceneMode.Single));
        yield return null;
        var controller = Object.FindAnyObjectByType<SummonGameController>();
        Assert.IsNotNull(controller);
        var result = controller.UnlockSummon("orbiting");
        Assert.That(result == UnlockResult.UnlockSucceeded || result == UnlockResult.AlreadyUnlocked);
        yield return null;
        for (int i = 0; i < 100; i++)
        {
            Assert.IsTrue(controller.HasRuntimeSummon);
            controller.SetDemoRunActive(false);
            yield return null;
            yield return null;
            Assert.IsFalse(controller.HasRuntimeSummon, "Run " + i);
            Assert.IsNull(controller.Facade.ActiveSummon);
            Assert.IsNull(GameObject.Find("Gagan orbiting"));
            Assert.IsTrue(controller.Facade.IsUnlocked("orbiting"));
            controller.SetDemoRunActive(true);
            yield return null;
        }
        controller.SetDemoRunActive(false);
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator TeamRunPauseHealthDeathAndDatingEventsReachSummonSystem()
    {
        yield return new EnterPlayMode();
        // Isolate this scenario from any scene that was open when tests started.
        foreach (var existing in Object.FindObjectsByType<SummonGameController>())
            Object.Destroy(existing.gameObject);
        foreach (var existing in Object.FindObjectsByType<RunSessionRunner>())
            Object.Destroy(existing.gameObject);
        foreach (var existing in Object.FindObjectsByType<DatingFeature>())
            Object.Destroy(existing.gameObject);
        yield return null;
        var player = new GameObject("integration player");
        int originalHp = PlayerStats.Shared.Health;
        int originalMax = PlayerStats.Shared.MaxHealth;
        int originalArmor = PlayerStats.Shared.Armor;
        PlayerStats.Shared.Armor = 0;
        var host = new GameObject("integration summons");
        var controller = host.AddComponent<SummonGameController>();
        var repository = new MemoryRepository();
        controller.ConfigureScene(player.transform, repository);
        var runnerObject = new GameObject("integration runner");
        var runner = runnerObject.AddComponent<RunSessionRunner>();
        if (!runner.Session.IsRunActive)
            Assert.IsTrue(runner.Session.StartRun(runner.Handle.RunId));
        runner.Session.TransitionTo(new PlayingState());
        yield return null;
        yield return null;
        var health = player.GetComponent<TL6.PlayerCore.PlayerHealthController>();
        Assert.IsNotNull(health, "Production bridge attaches the existing TL6 health component.");
        health.Initialise();
        yield return null;
        yield return null;
        Assert.IsNotNull(controller.Facade.ActiveSummon);
        Assert.AreEqual("Revenge waiting for its trigger", controller.Facade.ActiveSummon.LastBehavior);
        health.ApplyDamage(1);
        yield return null;
        Assert.AreEqual("Revenge response triggered", controller.Facade.ActiveSummon.LastBehavior);
        Vector2 beforePause = controller.Facade.ActiveSummon.Position;
        Assert.IsTrue(runner.Session.RequestPause(PauseReason.Player));
        player.transform.position = new Vector3(4, 0, 0);
        yield return null;
        Assert.AreEqual(beforePause, controller.Facade.ActiveSummon.Position);
        Assert.IsTrue(runner.Session.Resume());
        yield return null;
        Assert.AreEqual(new Vector2(3, 0), controller.Facade.ActiveSummon.Position);
        // Run-end cleanup is independent of save data.
        runner.Session.EndRun(EndReason.Quit);
        yield return null;
        Assert.IsNull(controller.Facade.ActiveSummon);
        Assert.IsFalse(controller.HasRuntimeSummon);
        Assert.IsTrue(controller.Facade.IsUnlocked("revenge"));

        var datingObject = new GameObject("integration dating");
        var dating = datingObject.AddComponent<DatingFeature>();
        yield return new WaitForSecondsRealtime(0.35f);
        dating.Controller.CurrentSuitor.State.Restore(
            new RelationshipSnapshot(10, RelationshipStage.Tolerating, 0));
        Assert.IsTrue(dating.Controller.Advance());
        Assert.IsTrue(controller.Facade.IsUnlocked("orbiting"));
        CollectionAssert.Contains(repository.Saved.UnlockedIds, "orbiting");
        repository.Fail = true;
        dating.Controller.CurrentSuitor.State.Restore(
            new RelationshipSnapshot(18, RelationshipStage.Warm, 0));
        Assert.IsTrue(dating.Controller.Advance());
        Assert.AreEqual(RelationshipStage.Warm, dating.Controller.CurrentSuitor.State.Stage);
        Assert.AreEqual(10, dating.Controller.CurrentSuitor.State.Affection);
        repository.Fail = false;
        Object.Destroy(datingObject);
        yield return null;
        // Actual player death also removes the helper, even with a run active.
        var handle = runner.Session.Initialize(new RunConfig());
        runner.Session.StartRun(handle.RunId);
        runner.Session.TransitionTo(new PlayingState());
        yield return new WaitForSecondsRealtime(0.6f);
        health.ApplyDamage(health.MaxHP);
        yield return null;
        Assert.IsTrue(health.IsDead);
        Assert.IsFalse(controller.HasRuntimeSummon);
        Object.Destroy(host); Object.Destroy(player); Object.Destroy(runnerObject);
        yield return null;
        PlayerStats.Shared.MaxHealth = originalMax;
        PlayerStats.Shared.Health = originalHp;
        PlayerStats.Shared.Armor = originalArmor;
        yield return new ExitPlayMode();
    }
}
