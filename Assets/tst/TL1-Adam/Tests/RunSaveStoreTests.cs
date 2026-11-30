using System;
using System.IO;
using NUnit.Framework;

public class RunSaveStoreTests
{
    private string path;

    [SetUp]
    public void SetUp()
    {
        path = Path.Combine(Path.GetTempPath(), "runsave_" + Guid.NewGuid().ToString("N") + ".json");
    }

    [TearDown]
    public void TearDown()
    {
        if (File.Exists(path)) File.Delete(path);
        if (File.Exists(path + ".tmp")) File.Delete(path + ".tmp");
    }

    [Test]
    public void SaveThenLoad_ReturnsTheSameSnapshot()
    {
        RunSaveStore store = new RunSaveStore(path);
        store.Save("snapshot-text");

        string loaded;
        Assert.IsTrue(store.TryLoad(out loaded));
        Assert.AreEqual("snapshot-text", loaded);
    }

    [Test]
    public void TryLoad_WithNoFile_ReturnsFalse()
    {
        string loaded;
        Assert.IsFalse(new RunSaveStore(path).TryLoad(out loaded));
        Assert.IsNull(loaded);
    }

    [Test]
    public void TryLoad_WithACorruptFile_ReturnsFalse()
    {
        File.WriteAllText(path, "this is not json {{");

        string loaded;
        Assert.IsFalse(new RunSaveStore(path).TryLoad(out loaded));
    }

    [Test]
    public void Delete_RemovesTheSave()
    {
        RunSaveStore store = new RunSaveStore(path);
        store.Save("x");

        store.Delete();

        Assert.IsFalse(store.Exists);
    }

    [Test]
    public void SavedStageStart_ResumesTheSameStage()
    {
        RunData data;
        StageSequencer sequencer = TestHelpers.NewSequencer(out data);
        sequencer.Begin(Difficulty.Hard);
        TestHelpers.Advance(sequencer, 4);
        new RunSaveStore(path).Save(sequencer.StartSnapshot);

        string json;
        Assert.IsTrue(new RunSaveStore(path).TryLoad(out json));
        RunData freshData = new RunData();
        StageSequencer resumed = new StageSequencer(TestHelpers.StandardFlow(), TestHelpers.LossStep(), freshData);
        resumed.Resume(json);

        Assert.AreEqual(4, resumed.Index);
        Assert.AreEqual(Difficulty.Hard, freshData.Get<RunProgressData>().difficulty);
    }
}
