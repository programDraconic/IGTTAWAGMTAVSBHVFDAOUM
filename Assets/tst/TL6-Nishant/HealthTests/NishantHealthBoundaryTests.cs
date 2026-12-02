using System;
using NUnit.Framework;
using TL6.PlayerCore;

public class NishantHealthBoundaryTests
{
    [Test]
    public void Constructor_RejectsNullStats()
    {
        Assert.Throws<ArgumentNullException>(() => new PlayerHealth(null));
    }

    [Test]
    public void Constructor_RejectsNegativeProtectionDuration()
    {
        var stats = new PlayerStats();

        Assert.Throws<ArgumentOutOfRangeException>(() => new PlayerHealth(stats, -1f));
    }

    [Test]
    public void Constructor_RejectsNaNProtectionDuration()
    {
        var stats = new PlayerStats();

        Assert.Throws<ArgumentOutOfRangeException>(() => new PlayerHealth(stats, float.NaN));
    }

    [Test]
    public void Constructor_RejectsInfiniteProtectionDuration()
    {
        var stats = new PlayerStats();

        Assert.Throws<ArgumentOutOfRangeException>(() => new PlayerHealth(stats, float.PositiveInfinity));
        Assert.Throws<ArgumentOutOfRangeException>(() => new PlayerHealth(stats, float.NegativeInfinity));
    }

    [Test]
    public void Initialise_FillsTheUpdatedMaximumHealth()
    {
        var stats = new PlayerStats { Health = 20, MaxHealth = 100 };
        var health = new PlayerHealth(stats);
        stats.MaxHealth = 120;

        health.Initialise();

        Assert.That(health.CurrentHP, Is.EqualTo(120));
        Assert.That(health.MaxHP, Is.EqualTo(120));
        Assert.That(stats.Health, Is.EqualTo(120));
        Assert.That(health.IsDead, Is.False);
    }

    [Test]
    public void Initialise_RepairsNonPositiveMaximumHealth()
    {
        var stats = new PlayerStats { Health = 0, MaxHealth = 0 };
        var health = new PlayerHealth(stats);

        health.Initialise();

        Assert.That(stats.MaxHealth, Is.EqualTo(1));
        Assert.That(stats.Health, Is.EqualTo(1));
        Assert.That(health.IsDead, Is.False);
    }

    [Test]
    public void Initialise_ClearsAnActiveProtectionWindow()
    {
        var stats = new PlayerStats { Health = 100, MaxHealth = 100 };
        var health = new PlayerHealth(stats, 0.5f);
        health.ApplyDamage(10);
        Assert.That(health.IsInvulnerable, Is.True);

        health.Initialise();

        Assert.That(health.IsInvulnerable, Is.False);
        Assert.That(health.ApplyDamage(10), Is.EqualTo(10));
        Assert.That(health.CurrentHP, Is.EqualTo(90));
    }

    [Test]
    public void NegativeArmour_DoesNotIncreaseDamage()
    {
        var stats = new PlayerStats { Health = 100, Armor = -3 };
        var health = new PlayerHealth(stats);

        int lostHP = health.ApplyDamage(10);

        Assert.That(lostHP, Is.EqualTo(10));
        Assert.That(health.CurrentHP, Is.EqualTo(90));
    }

    [Test]
    public void ZeroProtection_AllowsConsecutiveNonlethalHits()
    {
        var stats = new PlayerStats { Health = 100 };
        var health = new PlayerHealth(stats, 0f);

        health.ApplyDamage(10);
        int secondHit = health.ApplyDamage(10);

        Assert.That(secondHit, Is.EqualTo(10));
        Assert.That(health.CurrentHP, Is.EqualTo(80));
        Assert.That(health.IsInvulnerable, Is.False);
    }

    [Test]
    public void NonlethalDamage_DoesNotPublishDeath()
    {
        var stats = new PlayerStats { Health = 100 };
        var health = new PlayerHealth(stats);
        int deaths = 0;
        health.PlayerDied += () => deaths++;

        health.ApplyDamage(10);

        Assert.That(health.CurrentHP, Is.EqualTo(90));
        Assert.That(health.IsDead, Is.False);
        Assert.That(deaths, Is.Zero);
    }

    [Test]
    public void HealingAtFullHealth_ReturnsZero()
    {
        var stats = new PlayerStats { Health = 100, MaxHealth = 100 };
        var health = new PlayerHealth(stats);

        int gainedHP = health.Heal(20);

        Assert.That(gainedHP, Is.Zero);
        Assert.That(health.CurrentHP, Is.EqualTo(100));
    }

    [Test]
    public void HealingDuringProtection_DoesNotCancelProtection()
    {
        var stats = new PlayerStats { Health = 100, MaxHealth = 100 };
        var health = new PlayerHealth(stats, 0.5f);
        health.ApplyDamage(10);

        int gainedHP = health.Heal(5);

        Assert.That(gainedHP, Is.EqualTo(5));
        Assert.That(health.CurrentHP, Is.EqualTo(95));
        Assert.That(health.IsInvulnerable, Is.True);
        Assert.That(health.ApplyDamage(10), Is.Zero);
    }

    [Test]
    public void LargeTimeStep_ExpiresProtectionWithoutBecomingNegative()
    {
        var stats = new PlayerStats { Health = 100 };
        var health = new PlayerHealth(stats, 0.5f);
        health.ApplyDamage(10);

        health.Tick(10f);

        Assert.That(health.IsInvulnerable, Is.False);
        Assert.That(health.ApplyDamage(10), Is.EqualTo(10));
        Assert.That(health.CurrentHP, Is.EqualTo(80));
    }

    [Test]
    public void NonfiniteTimeSteps_DoNotExpireProtection()
    {
        var stats = new PlayerStats { Health = 100 };
        var health = new PlayerHealth(stats, 0.5f);
        health.ApplyDamage(10);

        health.Tick(float.NaN);
        health.Tick(float.PositiveInfinity);
        health.Tick(float.NegativeInfinity);

        Assert.That(health.IsInvulnerable, Is.True);
        Assert.That(health.ApplyDamage(10), Is.Zero);
        // A valid elapsed duration must still end the original protection window.
        health.Tick(0.5f);
        Assert.That(health.ApplyDamage(10), Is.EqualTo(10));
    }

    [Test]
    public void DeathListener_SeesZeroHealthAndDeadState()
    {
        var stats = new PlayerStats { Health = 10 };
        var health = new PlayerHealth(stats, 0f);
        int deaths = 0;
        health.PlayerDied += () =>
        {
            deaths++;
            Assert.That(health.CurrentHP, Is.Zero);
            Assert.That(health.IsDead, Is.True);
            // An observer asking for another hit must not publish death again.
            Assert.That(health.ApplyDamage(1), Is.Zero);
        };

        health.ApplyDamage(10);

        Assert.That(deaths, Is.EqualTo(1));
    }

    [Test]
    public void RemovedDeathListener_IsNotCalled()
    {
        var stats = new PlayerStats { Health = 10 };
        var health = new PlayerHealth(stats, 0f);
        int removedCalls = 0;
        int activeCalls = 0;
        Action removedListener = () => removedCalls++;
        health.PlayerDied += removedListener;
        health.PlayerDied -= removedListener;
        health.PlayerDied += () => activeCalls++;

        health.ApplyDamage(10);

        Assert.That(removedCalls, Is.Zero);
        Assert.That(activeCalls, Is.EqualTo(1));
    }

    [Test]
    public void SeparateHealthInstances_KeepTheirStatsIndependent()
    {
        var firstStats = new PlayerStats { Health = 100, MaxHealth = 100 };
        var secondStats = new PlayerStats { Health = 60, MaxHealth = 100 };
        var first = new PlayerHealth(firstStats);
        var second = new PlayerHealth(secondStats);

        first.ApplyDamage(20);
        first.Heal(5);

        Assert.That(first.CurrentHP, Is.EqualTo(85));
        Assert.That(first.IsInvulnerable, Is.True);
        Assert.That(second.CurrentHP, Is.EqualTo(60));
        Assert.That(second.IsInvulnerable, Is.False);
        Assert.That(secondStats.Health, Is.EqualTo(60));
    }
}
