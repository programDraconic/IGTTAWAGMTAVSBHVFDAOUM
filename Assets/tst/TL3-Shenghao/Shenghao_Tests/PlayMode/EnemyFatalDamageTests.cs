
// Created by ChatGPT for the Shrimp Game project.

using NUnit.Framework;

public class EnemyFatalDamageTests
{
    // TC20: Normal enemy damage cannot cause negative HP.
    [Test]
    public void TC20_NormalEnemyFatalDamage()
    {
        PlayerStats stats = new PlayerStats();

        stats.Health = 3;
        stats.Armor = 0;

        int lostHP = stats.ApplyHealthDamage(5, 0f);

        Assert.AreEqual(3, lostHP);
        Assert.AreEqual(0, stats.Health);
        Assert.IsTrue(stats.IsDead);
    }

    // TC21: Sniper damage cannot cause negative HP.
    [Test]
    public void TC21_SniperFatalDamage()
    {
        PlayerStats stats = new PlayerStats();

        stats.Health = 10;
        stats.Armor = 0;

        int lostHP = stats.ApplyHealthDamage(25, 0f);

        Assert.AreEqual(10, lostHP);
        Assert.AreEqual(0, stats.Health);
        Assert.IsTrue(stats.IsDead);
    }

    // TC22: Dead player cannot receive more damage.
    [Test]
    public void TC22_DeadPlayerCannotTakeDamage()
    {
        PlayerStats stats = new PlayerStats();

        stats.Health = 0;
        stats.Armor = 0;

        int lostHP = stats.ApplyHealthDamage(25, 0f);

        Assert.AreEqual(0, lostHP);
        Assert.AreEqual(0, stats.Health);
        Assert.IsTrue(stats.IsDead);
    }
}
