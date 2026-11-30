using System;
using System.Linq;
using NUnit.Framework;

public class PickupAndLevelingEdgeTests
{
    // 1. Likely to FAIL on the current code: finds a real bug.
    //Test 1 (the one most likely to fail). HealthPickup computes Math.Min(MaxHealth, Health + 20). If Health is already above MaxHealth, the result is MaxHealth, which is lower than before.
    //The player loses health from a heal, and the message becomes "Collected health: +-20". The existing tests never exercise this edge.
    [Test]
    public void HealthPickup_WhenOverMaxHealth_NeverReducesHealth()
    {
        PlayerStats player = new PlayerStats();
        player.MaxHealth = 100;
        player.Health = 120;              // e.g. temporary overheal from another effect
        Pickup pickup = new HealthPickup();

        string result = pickup.Collect(player);

        Assert.GreaterOrEqual(player.Health, 120, "A health pickup must never lower health.");
        StringAssert.DoesNotContain("-", result);
    }

    // 2. Multi-level XP gain: checks the SetXP loop and pending-card count.
    [Test]
    public void GainXP_CrossingTwoThresholds_QueuesTwoUpgradesAndKeepsRemainder()
    {
        PlayerStats player = new PlayerStats();   // Level 1 needs 100, Level 2 needs 150
        int levelEvents = 0;
        player.LevelChanged += _ => levelEvents++;

        player.GainXP(250);                       // 100 + 150 = 250 exactly

        Assert.AreEqual(3, player.Level);
        Assert.AreEqual(0, player.XP);
        Assert.AreEqual(2, player.PendingLevelUps);
        Assert.AreEqual(2, levelEvents);
    }

    // 3. Banned cards must never be offered, and rerolls should prefer new cards.
    [Test]
    public void DrawThree_RespectsBansAndRerollPrefersFreshCards()
    {
        var random = new Random(12345);
        var banned = new[] { "Power Strike" };

        for (int i = 0; i < 200; i++)
        {
            UpgradeCard[] offer = UpgradeDeck.DrawThree(random, banned);
            Assert.AreEqual(3, offer.Length);
            CollectionAssert.AllItemsAreUnique(offer.Select(c => c.Title));
            Assert.IsFalse(offer.Any(c => c.Title == "Power Strike"));
        }

        // 7 cards - 1 banned = 6 available, so a reroll has 3 fresh cards to choose from.
        UpgradeCard[] first = UpgradeDeck.DrawThree(random, banned);
        UpgradeCard[] second = UpgradeDeck.DrawThree(random, banned, first);
        CollectionAssert.IsEmpty(first.Select(c => c.Title).Intersect(second.Select(c => c.Title)));
    }
}