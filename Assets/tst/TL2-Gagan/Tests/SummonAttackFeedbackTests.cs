using System.Collections;
using Gagan.Summons;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

public class SummonAttackFeedbackTests
{
    [UnityTest]
    public IEnumerator BoltTravelsThenFlashesAndExpiresWithoutAHitTarget()
    {
        yield return new EnterPlayMode();
        var host = new GameObject("Feedback verification");
        var feedback = host.AddComponent<SummonAttackFeedback>();
        var from = new Vector3(0, 0, 0);
        var to = new Vector3(3, 0, 0);
        feedback.ShowShot(from, to);
        var lines = host.GetComponentsInChildren<LineRenderer>();
        var bolt = System.Array.Find(lines, line => line.name == "Bolt");
        var ring = System.Array.Find(lines, line => line.name == "Hit flash");
        Assert.AreEqual(1, feedback.ActiveShotCount);
        Assert.IsTrue(bolt.enabled);
        Assert.IsFalse(ring.enabled);
        Vector3 initial = bolt.GetPosition(1);
        feedback.Tick(SummonAttackFeedback.FlightSeconds / 2f);
        Assert.Greater(bolt.GetPosition(1).x, initial.x);
        Assert.Less(bolt.GetPosition(1).x, to.x);
        Vector3 paused = bolt.GetPosition(1);
        feedback.Tick(0f);
        Assert.AreEqual(paused, bolt.GetPosition(1));
        feedback.Tick(SummonAttackFeedback.FlightSeconds / 2f + 0.01f);
        Assert.IsFalse(bolt.enabled);
        Assert.IsTrue(ring.enabled);
        Assert.Greater(ring.GetPosition(0).x, to.x);
        feedback.Tick(SummonAttackFeedback.ImpactSeconds);
        Assert.AreEqual(0, feedback.ActiveShotCount);
        Assert.AreEqual(0, host.GetComponentsInChildren<LineRenderer>().Length);
        feedback.ShowShot(from, to);
        feedback.Clear();
        Assert.AreEqual(0, feedback.ActiveShotCount);
        Object.Destroy(host);
        yield return null;
        yield return new ExitPlayMode();
    }
}
