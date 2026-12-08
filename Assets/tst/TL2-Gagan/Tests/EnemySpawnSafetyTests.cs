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
        var occupant = new GameObject("Existing enemy at spawn point");
        occupant.transform.position = point.transform.position;
        occupant.AddComponent<Rigidbody2D>().gravityScale = 0;
        occupant.AddComponent<CircleCollider2D>().radius = 0.5f;
        occupant.AddComponent<EnemyController>();
        // Deliberately do not sync here: the production check must see a same-frame spawn.
        Assert.IsFalse(EnemySpawnSafety.IsClear(enemy, point.transform),
            "An initial group must not stack enemies at an occupied spawn point.");
        point.transform.position += Vector3.right * 4;
        Assert.IsTrue(EnemySpawnSafety.IsClear(enemy, point.transform));
        Object.Destroy(occupant);
        Object.Destroy(candidate);
        Object.Destroy(point);
        Object.Destroy(wall);
        yield return null;
        yield return new ExitPlayMode();
    }
}
