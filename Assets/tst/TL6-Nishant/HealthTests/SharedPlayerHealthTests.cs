using System.Collections;
using NUnit.Framework;
using TL6.PlayerCore;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

public class SharedPlayerHealthTests
{
    [UnityTearDown]
    public IEnumerator LeavePlayMode()
    {
        if (Application.isPlaying) yield return new ExitPlayMode();
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
    }

    [UnityTest]
    public IEnumerator SharedProtection_ExpiresWithoutAHealthController()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        yield return new EnterPlayMode();
        yield return null;
        Time.timeScale = 1f;
        var stats = new PlayerStats { Health = 100 };

        stats.TakeDamage(10);
        stats.TakeDamage(10);
        Assert.That(stats.Health, Is.EqualTo(90));
        float started = Time.time;
        float deadline = Time.realtimeSinceStartup + 6f;
        while (Time.time - started < 0.6f && Time.realtimeSinceStartup < deadline)
            yield return null;
        Assert.That(Time.time - started, Is.GreaterThanOrEqualTo(0.6f));
        stats.TakeDamage(10);
        Assert.That(stats.Health, Is.EqualTo(80));
    }

    [Test]
    public void SharedDamage_NotifiesTheExistingHealthListenerOnce()
    {
        var stats = new PlayerStats { Health = 10, MaxHealth = 100 };
        var health = new PlayerHealth(stats, 0f);
        int deaths = 0;
        health.PlayerDied += () => deaths++;

        stats.TakeDamage(100);
        stats.TakeDamage(100);
        Assert.That(health.CurrentHP, Is.Zero);
        Assert.That(health.IsDead, Is.True);
        Assert.That(deaths, Is.EqualTo(1));
    }

    [Test]
    public void HealthDamage_AndSharedDamage_UseTheSameProtection()
    {
        var stats = new PlayerStats { Health = 100, Armor = 3 };
        var health = new PlayerHealth(stats, 0.5f);

        Assert.That(health.ApplyDamage(10), Is.EqualTo(7));
        stats.TakeDamage(10);
        Assert.That(stats.Health, Is.EqualTo(93));
        health.Tick(0.5f);
        stats.TakeDamage(10);
        Assert.That(health.CurrentHP, Is.EqualTo(86));
    }

    [Test]
    public void NewRun_ClearsDeathAndProtection_ForAnExistingHealthObject()
    {
        var stats = new PlayerStats { Health = 10 };
        var health = new PlayerHealth(stats, 0.5f);
        int deaths = 0;
        health.PlayerDied += () => deaths++;
        health.ApplyDamage(100);

        stats.ResetForNewRun();
        Assert.That(health.CurrentHP, Is.EqualTo(50));
        Assert.That(health.IsDead, Is.False);
        Assert.That(health.IsInvulnerable, Is.False);
        health.ApplyDamage(100);
        Assert.That(deaths, Is.EqualTo(2));
    }

    [Test]
    public void SharedHealing_UsesTheHealthLimit_AndCannotReviveDeath()
    {
        var stats = new PlayerStats { Health = 90, MaxHealth = 100 };
        var health = new PlayerHealth(stats, 0f);

        stats.Heal(int.MaxValue);
        Assert.That(health.CurrentHP, Is.EqualTo(100));
        health.ApplyDamage(100);
        stats.Heal(20);
        Assert.That(health.CurrentHP, Is.Zero);
    }

    [Test]
    public void SharedArmour_CanFullyBlockAHit_WithoutStartingProtection()
    {
        var stats = new PlayerStats { Health = 100, Armor = 10 };
        var health = new PlayerHealth(stats);

        stats.TakeDamage(5);
        Assert.That(health.CurrentHP, Is.EqualTo(100));
        Assert.That(health.IsInvulnerable, Is.False);
        stats.TakeDamage(15);
        Assert.That(health.CurrentHP, Is.EqualTo(95));
    }
}
