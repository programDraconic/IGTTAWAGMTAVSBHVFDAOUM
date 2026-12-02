
// Created by ChatGPT for the Shrimp Game project.
// Automated Play Mode tests for enemy map locations.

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

    // TC16: Normal enemies must be on playable ground.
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

    // TC17: Sniper enemies must be on playable ground.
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

    // Main test function.
    private IEnumerator CheckEnemyLocations(
        string sceneName,
        bool sniper,
        bool checkGround,
        bool checkWalls)
    {
        // Verify that the scene can be loaded.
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

        // Find playable ground sprites.
        if (checkGround)
        {
            groundAreas = FindGroundAreas(scene);
        }

        // Find wall colliders.
        if (checkWalls)
        {
            walls = FindWallColliders(scene);
        }

        // The authored tutorial enemy starts inactive until the player reaches
        // the encounter (Y <= 20). Waiting at the entrance can never spawn it.
        // Enter the real trigger region instead of bypassing activation.
        if (!sniper)
        {
            var player = GameObject.FindGameObjectWithTag("Player");
            Assert.IsNotNull(player, "The tutorial needs its authored player.");
            player.transform.position = new Vector3(20.1f, 19.5f, player.transform.position.z);
            var body = player.GetComponent<Rigidbody2D>();
            if (body != null) body.position = player.transform.position;
            Physics2D.SyncTransforms();
            yield return null;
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

        // Store GameObject references instead of
        // using the obsolete GetInstanceID().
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

                // Record each enemy only once.
                checkedEnemies.Add(enemy);
            }

            yield return null;

        } while (
            Time.realtimeSinceStartup < endTime
        );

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

    // Find active enemies in the selected scene.
    private List<GameObject> FindEnemies(
        Scene scene,
        bool sniper)
    {
        List<GameObject> result =
            new List<GameObject>();

        if (sniper)
        {
            // Updated API without FindObjectsSortMode.
            SniperAttack[] enemies =
                Object.FindObjectsByType<SniperAttack>();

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
            // Updated API without FindObjectsSortMode.
            EnemyController[] enemies =
                Object.FindObjectsByType<EnemyController>();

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

    // Find all playable floor sprites.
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
                // It is not playable ground.
                if (renderer.gameObject.name ==
                        "Stage-Background" ||
                    renderer.sprite.name ==
                        "OceanFloor_0")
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

    // Check whether the enemy position is on ground.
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

    // Find all physical wall colliders.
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

    // Support wall hierarchy names in both maps.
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

    // Check whether an enemy physically overlaps a wall.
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

            // Allow small physics contact penetration.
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
