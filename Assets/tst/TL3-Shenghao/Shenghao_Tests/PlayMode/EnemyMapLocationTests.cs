
// Created by ChatGPT for the Shrimp Game project.
// Automated tests for enemy map positions and wall overlap.

using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class EnemyMapLocationTests
{
    private const string NormalEnemyScene = "S1-Tutorial";
    private const string SniperEnemyScene = "S2,S8-Chapel";

    private const float SpawnTimeout = 15f;
    private const float ObservationTime = 5f;
    private const float WallTolerance = 0.05f;

    private float originalTimeScale;

    [SetUp]
    public void SetUp()
    {
        originalTimeScale = Time.timeScale;
        Time.timeScale = 1f;
    }

    [TearDown]
    public void TearDown()
    {
        Time.timeScale = originalTimeScale;
    }

    // TC16: Normal enemies must be inside playable ground.
    [UnityTest]
    public IEnumerator TC16_NormalEnemiesInsideMap()
    {
        yield return CheckEnemyLocations(
            NormalEnemyScene,
            false,
            true,
            false
        );
    }

    // TC17: Sniper enemies must be inside playable ground.
    [UnityTest]
    public IEnumerator TC17_SnipersInsideMap()
    {
        yield return CheckEnemyLocations(
            SniperEnemyScene,
            true,
            true,
            false
        );
    }

    // TC18: Normal enemies must not overlap walls.
    [UnityTest]
    public IEnumerator TC18_NormalEnemiesNotInsideWalls()
    {
        yield return CheckEnemyLocations(
            NormalEnemyScene,
            false,
            false,
            true
        );
    }

    // TC19: Sniper enemies must not overlap walls.
    [UnityTest]
    public IEnumerator TC19_SnipersNotInsideWalls()
    {
        yield return CheckEnemyLocations(
            SniperEnemyScene,
            true,
            false,
            true
        );
    }

    private IEnumerator CheckEnemyLocations(
        string sceneName,
        bool sniper,
        bool checkGround,
        bool checkWalls)
    {
        // Check whether the scene can be loaded.
        Assert.IsTrue(
            Application.CanStreamedLevelBeLoaded(sceneName),
            "Scene is not available: " + sceneName
        );

        // Load the actual gameplay scene.
        yield return SceneManager.LoadSceneAsync(
            sceneName,
            LoadSceneMode.Single
        );

        yield return null;

        Scene scene =
            SceneManager.GetSceneByName(sceneName);

        Assert.IsTrue(
            scene.IsValid() && scene.isLoaded,
            "Failed to load scene: " + sceneName
        );

        SpriteRenderer[] groundAreas = null;
        List<Collider2D> walls = null;

        // Find playable ground.
        if (checkGround)
        {
            groundAreas = FindGroundAreas(scene);
        }

        // Find wall colliders.
        if (checkWalls)
        {
            walls = FindWallColliders(scene);
        }

        // Wait for enemies to spawn.
        float deadline =
            Time.realtimeSinceStartup + SpawnTimeout;

        List<GameObject> enemies =
            FindEnemies(scene, sniper);

        while (enemies.Count == 0 &&
               Time.realtimeSinceStartup < deadline)
        {
            yield return null;

            enemies = FindEnemies(scene, sniper);
        }

        Assert.Greater(
            enemies.Count,
            0,
            "No enemies found in scene: " + sceneName
        );

        HashSet<GameObject> checkedEnemies =
            new HashSet<GameObject>();

        float endTime =
            Time.realtimeSinceStartup + ObservationTime;

        // Observe enemy positions for five seconds.
        do
        {
            Assert.IsTrue(
                scene.isLoaded,
                "Scene changed during the location test."
            );

            Physics2D.SyncTransforms();

            enemies = FindEnemies(scene, sniper);

            foreach (GameObject enemy in enemies)
            {
                if (enemy == null)
                    continue;

                Collider2D[] bodyColliders =
                    enemy.GetComponentsInChildren<Collider2D>();

                bool foundBody = false;

                foreach (Collider2D body in bodyColliders)
                {
                    if (!body.enabled ||
                        body.isTrigger ||
                        !body.gameObject.activeInHierarchy)
                    {
                        continue;
                    }

                    foundBody = true;

                    Vector2 position =
                        body.bounds.center;

                    // Check whether the enemy is on ground.
                    if (checkGround)
                    {
                        Assert.IsTrue(
                            IsInsideGround(
                                position,
                                groundAreas
                            ),
                            enemy.name +
                            " is outside playable ground." +
                            " Position: " + position
                        );
                    }

                    // Check whether the enemy overlaps a wall.
                    if (checkWalls)
                    {
                        CheckWallOverlap(
                            enemy,
                            body,
                            walls
                        );
                    }
                }

                Assert.IsTrue(
                    foundBody,
                    enemy.name +
                    " has no enabled body collider."
                );

                checkedEnemies.Add(enemy);
            }

            yield return null;

        } while (Time.realtimeSinceStartup < endTime);

        Assert.Greater(
            checkedEnemies.Count,
            0,
            "No enemies were checked."
        );

        Debug.Log(
            "[Enemy Map Test] PASS" +
            " | Scene: " + sceneName +
            " | Enemy Type: " +
            (sniper ? "Sniper" : "Normal") +
            " | Enemies Checked: " +
            checkedEnemies.Count
        );
    }

    // Find active enemies in the current scene.
    private List<GameObject> FindEnemies(
        Scene scene,
        bool sniper)
    {
        List<GameObject> result =
            new List<GameObject>();

        if (sniper)
        {
            SniperAttack[] enemies =
                Object.FindObjectsByType<SniperAttack>(
                    FindObjectsSortMode.None
                );

            foreach (SniperAttack enemy in enemies)
            {
                if (enemy.gameObject.scene == scene &&
                    enemy.isActiveAndEnabled)
                {
                    result.Add(enemy.gameObject);
                }
            }
        }
        else
        {
            EnemyController[] enemies =
                Object.FindObjectsByType<EnemyController>(
                    FindObjectsSortMode.None
                );

            foreach (EnemyController enemy in enemies)
            {
                if (enemy.gameObject.scene == scene &&
                    enemy.isActiveAndEnabled &&
                    !enemy.IsDead)
                {
                    result.Add(enemy.gameObject);
                }
            }
        }

        return result;
    }

    // Find all floor sprites using the Ground layer.
    private SpriteRenderer[] FindGroundAreas(
        Scene scene)
    {
        int groundLayer =
            LayerMask.NameToLayer("Ground");

        Assert.GreaterOrEqual(
            groundLayer,
            0,
            "Ground layer does not exist."
        );

        List<SpriteRenderer> areas =
            new List<SpriteRenderer>();

        foreach (GameObject root in
                 scene.GetRootGameObjects())
        {
            SpriteRenderer[] renderers =
                root.GetComponentsInChildren<SpriteRenderer>();

            foreach (SpriteRenderer renderer in renderers)
            {
                if (renderer.gameObject.layer != groundLayer ||
                    !renderer.enabled ||
                    !renderer.gameObject.activeInHierarchy ||
                    renderer.sprite == null)
                {
                    continue;
                }

                // Exclude the ocean background.
                if (renderer.gameObject.name == "Stage-Background" ||
                    renderer.sprite.name == "OceanFloor_0")
                {
                    continue;
                }

                areas.Add(renderer);
            }
        }

        Assert.Greater(
            areas.Count,
            0,
            "No playable Ground sprites found in scene."
        );

        Debug.Log(
            "[Enemy Map Test] Ground areas found: " +
            areas.Count
        );

        return areas.ToArray();
    }

    // Check whether a position is inside a floor sprite.
    private bool IsInsideGround(
        Vector2 position,
        SpriteRenderer[] areas)
    {
        foreach (SpriteRenderer area in areas)
        {
            if (area == null)
                continue;

            Bounds bounds = area.bounds;

            bool insideX =
                position.x >= bounds.min.x &&
                position.x <= bounds.max.x;

            bool insideY =
                position.y >= bounds.min.y &&
                position.y <= bounds.max.y;

            if (insideX && insideY)
            {
                return true;
            }
        }

        return false;
    }

    // Find physical wall colliders.
    private List<Collider2D> FindWallColliders(
        Scene scene)
    {
        List<Collider2D> walls =
            new List<Collider2D>();

        int wallLayer =
            LayerMask.NameToLayer("Wall");

        foreach (GameObject root in
                 scene.GetRootGameObjects())
        {
            Collider2D[] colliders =
                root.GetComponentsInChildren<Collider2D>();

            foreach (Collider2D collider in colliders)
            {
                if (!collider.enabled ||
                    collider.isTrigger ||
                    !collider.gameObject.activeInHierarchy)
                {
                    continue;
                }

                bool hasWallLayer =
                    wallLayer >= 0 &&
                    collider.gameObject.layer == wallLayer;

                bool hasWallParent =
                    IsUnderWallParent(
                        collider.transform
                    );

                if (hasWallLayer || hasWallParent)
                {
                    walls.Add(collider);
                }
            }
        }

        Assert.Greater(
            walls.Count,
            0,
            "No wall colliders found in scene."
        );

        Debug.Log(
            "[Enemy Map Test] Wall colliders found: " +
            walls.Count
        );

        return walls;
    }

    // Support the existing wall hierarchy in both maps.
    private bool IsUnderWallParent(
        Transform current)
    {
        while (current != null)
        {
            if (current.name == "Map Walls" ||
                current.name == "Left Walls on the map")
            {
                return true;
            }

            current = current.parent;
        }

        return false;
    }

    // Check whether an enemy overlaps a wall.
    private void CheckWallOverlap(
        GameObject enemy,
        Collider2D body,
        List<Collider2D> walls)
    {
        foreach (Collider2D wall in walls)
        {
            if (wall == null ||
                !wall.enabled ||
                !wall.gameObject.activeInHierarchy)
            {
                continue;
            }

            if (wall == body)
                continue;

            ColliderDistance2D distance =
                body.Distance(wall);

            if (!distance.isValid)
                continue;

            bool insideWall =
                distance.isOverlapped &&
                distance.distance < -WallTolerance;

            Assert.IsFalse(
                insideWall,
                enemy.name +
                " is overlapping wall: " +
                wall.name +
                " | Enemy Position: " +
                body.bounds.center +
                " | Penetration: " +
                (-distance.distance)
            );
        }
    }
}
