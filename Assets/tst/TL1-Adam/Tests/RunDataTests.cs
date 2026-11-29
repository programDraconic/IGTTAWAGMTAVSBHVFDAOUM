using NUnit.Framework;

public class RunDataTests
{
    [Test]
    public void Get_CreatesDefaults()
    {
        RunData data = new RunData();

        PlayerStatsData stats = data.Get<PlayerStatsData>();

        Assert.AreEqual(PlayerStatsData.DefaultMaxHealth, stats.health);
        Assert.AreEqual(0, stats.xp);
    }

    [Test]
    public void Get_ReturnsTheSameInstanceEachTime()
    {
        RunData data = new RunData();
        Assert.AreSame(data.Get<PlayerStatsData>(), data.Get<PlayerStatsData>());
    }

    [Test]
    public void ResetForNewRun_RestoresDefaults()
    {
        RunData data = new RunData();
        PlayerStatsData stats = data.Get<PlayerStatsData>();
        stats.xp = 99;
        stats.defense = 5;

        data.ResetForNewRun();

        Assert.AreEqual(0, stats.xp);
        Assert.AreEqual(0, stats.defense);
    }

    [Test]
    public void Json_RoundTripPreservesValues()
    {
        RunData original = new RunData();
        original.Get<PlayerStatsData>().xp = 42;
        original.Get<PlayerStatsData>().defense = 3;
        string json = original.ToJson();

        RunData loaded = new RunData();
        loaded.LoadJson(json);

        Assert.AreEqual(42, loaded.Get<PlayerStatsData>().xp);
        Assert.AreEqual(3, loaded.Get<PlayerStatsData>().defense);
    }

    [Test]
    public void LoadJson_OverwritesExistingContainersInPlace()
    {
        RunData source = new RunData();
        source.Get<PlayerStatsData>().xp = 9;

        RunData target = new RunData();
        PlayerStatsData held = target.Get<PlayerStatsData>();   // something is already holding this
        target.LoadJson(source.ToJson());

        Assert.AreSame(held, target.Get<PlayerStatsData>());
        Assert.AreEqual(9, held.xp);
    }

    [Test]
    public void LoadJson_ResetsContainersMissingFromTheSnapshot()
    {
        RunData source = new RunData();
        source.Get<PlayerStatsData>().xp = 10;   // snapshot holds stats only

        RunData target = new RunData();
        target.Get<RunProgressData>().datesPassed = 2;
        target.LoadJson(source.ToJson());

        Assert.AreEqual(0, target.Get<RunProgressData>().datesPassed);
    }
}
