using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

public class EnemySpawnSafetyTests
{
    [UnityTest]
    public IEnumerator EnemySizedSpawnCheckRejectsWallsAndAllowsOpenGround()
    {
        yield return new EnterPlayMode();
        var candidate = new GameObject("Spawn footprint");
        candidate.transform.position = new Vector3(9000, 9000, 0);
        candidate.AddComponent<Rigidbody2D>();
        candidate.AddComponent<CircleCollider2D>().radius = 0.5f;
        var enemy = candidate.AddComponent<EnemyController>();
        var point = new GameObject("Spawn point");
        point.transform.position = candidate.transform.position;
        var wall = new GameObject("Wall");
        wall.layer = LayerMask.NameToLayer("Wall");
        wall.transform.position = point.transform.position;
        wall.AddComponent<BoxCollider2D>().size = Vector2.one * 2;
        Physics2D.SyncTransforms();
        Assert.IsFalse(EnemySpawnSafety.IsClear(enemy, point.transform));
        point.transform.position += Vector3.right * 4;
        Physics2D.SyncTransforms();
        Assert.IsTrue(EnemySpawnSafety.IsClear(enemy, point.transform));
        Object.Destroy(candidate);
        Object.Destroy(point);
        Object.Destroy(wall);
        yield return null;
        yield return new ExitPlayMode();
    }
}
