
// Created by ChatGPT for the Shrimp Game project.
// Automated Play Mode tests.

using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

public abstract class EnemyPlayModeTestBase
{
    protected PlayerStats stats;
    protected Transform player;

    protected readonly Vector2 testPosition =
        new Vector2(10000f, 10000f);

    private int originalHealth;
    private int originalMaxHealth;
    private int originalArmor;
    private float originalTimeScale;

    private readonly List<GameObject> objects =
        new List<GameObject>();

    private readonly List<Object> assets =
        new List<Object>();

    [SetUp]
    public void SetUp()
    {
        originalTimeScale = Time.timeScale;
        Time.timeScale = 1f;

        stats = PlayerStats.Shared;

        Assert.IsNotNull(stats);

        originalHealth = stats.Health;
        originalMaxHealth = stats.MaxHealth;
        originalArmor = stats.Armor;

        stats.MaxHealth = 100;
        stats.Armor = 0;
        stats.InitialiseHealth();

        GameObject playerObject =
            CreateObject("TestPlayer");

        playerObject.transform.position =
            testPosition + Vector2.right * 4f;

        player = playerObject.transform;
    }

    protected GameObject CreateObject(string objectName)
    {
        GameObject obj = new GameObject(objectName);
        objects.Add(obj);
        return obj;
    }

    protected T TrackAsset<T>(T asset)
        where T : Object
    {
        assets.Add(asset);
        return asset;
    }

    protected static void SetField(
        object obj,
        string fieldName,
        object value)
    {
        FieldInfo field = obj.GetType().GetField(
            fieldName,
            BindingFlags.Instance |
            BindingFlags.Public |
            BindingFlags.NonPublic
        );

        Assert.IsNotNull(
            field,
            "Field not found: " + fieldName
        );

        field.SetValue(obj, value);
    }

    protected EnemyController CreateNormalEnemy(
        float range = 3f,
        float cooldown = 1f)
    {
        GameObject enemyObject =
            CreateObject("TestNormalEnemy");

        enemyObject.SetActive(false);

        enemyObject.transform.position =
            testPosition;

        Rigidbody2D rb =
            enemyObject.AddComponent<Rigidbody2D>();

        rb.gravityScale = 0f;
        rb.freezeRotation = true;

        EnemyController enemy =
            enemyObject.AddComponent<EnemyController>();

        SetField(enemy, "moveSpeed", 2f);
        SetField(enemy, "attackRange", range);
        SetField(enemy, "attackCooldown", cooldown);
        SetField(enemy, "attackDamage", 5);

        enemy.SetTarget(player);

        enemyObject.SetActive(true);

        return enemy;
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        for (int i = objects.Count - 1; i >= 0; i--)
        {
            if (objects[i] != null)
            {
                objects[i].SetActive(false);
                Object.Destroy(objects[i]);
            }
        }

        objects.Clear();

        foreach (Object asset in assets)
        {
            if (asset != null)
                Object.Destroy(asset);
        }

        assets.Clear();

        yield return null;

        if (stats != null)
        {
            stats.MaxHealth = originalMaxHealth;
            stats.Armor = originalArmor;

            stats.InitialiseHealth();
            stats.Health = originalHealth;
        }

        Time.timeScale = originalTimeScale;
    }
}

public class NormalEnemyTests : EnemyPlayModeTestBase
{
    // TC01: Enemy moves toward the player.
    [UnityTest]
    public IEnumerator TC01_EnemyChasesPlayer()
    {
        player.position =
            testPosition + Vector2.right * 8f;

        EnemyController enemy =
            CreateNormalEnemy();

        float initialDistance = Vector2.Distance(
            enemy.transform.position,
            player.position
        );

        yield return new WaitForSeconds(0.5f);

        float finalDistance = Vector2.Distance(
            enemy.transform.position,
            player.position
        );

        Assert.Less(
            finalDistance,
            initialDistance,
            "Enemy should move toward player."
        );
    }

    // TC02: Detect player within attack range.
    [UnityTest]
    public IEnumerator TC02_PlayerInsideAttackRange()
    {
        player.position =
            testPosition + Vector2.right * 2f;

        EnemyController enemy =
            CreateNormalEnemy(3f);

        Assert.IsTrue(
            enemy.IsTargetInAttackRange(),
            "Player should be inside attack range."
        );

        yield return null;
    }

    // TC03: Normal enemy deals 5 damage.
    [UnityTest]
    public IEnumerator TC03_NormalEnemyDealsDamage()
    {
        player.position =
            testPosition + Vector2.right * 2f;

        EnemyController enemy =
            CreateNormalEnemy();

        bool attacked =
            enemy.TryAttackTarget();

        Assert.IsTrue(attacked);

        Assert.AreEqual(
            95,
            stats.Health,
            "Player should lose 5 HP."
        );

        yield return null;
    }

    // TC04: Enemy respects attack cooldown.
    [UnityTest]
    public IEnumerator TC04_AttackCooldownWorks()
    {
        player.position =
            testPosition + Vector2.right * 2f;

        EnemyController enemy =
            CreateNormalEnemy(3f, 1f);

        Assert.IsTrue(enemy.TryAttackTarget());
        Assert.IsFalse(enemy.TryAttackTarget());

        Assert.AreEqual(95, stats.Health);

        yield return new WaitForSeconds(0.6f);

        Assert.AreEqual(
            95,
            stats.Health,
            "Enemy attacked before cooldown finished."
        );

        float deadline =
            Time.realtimeSinceStartup + 2f;

        while (stats.Health == 95 &&
               Time.realtimeSinceStartup < deadline)
        {
            yield return null;
        }

        Assert.AreEqual(
            90,
            stats.Health,
            "Enemy should attack again after cooldown."
        );
    }

    // TC05: No attack outside range.
    [UnityTest]
    public IEnumerator TC05_NoDamageOutsideAttackRange()
    {
        player.position =
            testPosition + Vector2.right * 10f;

        EnemyController enemy =
            CreateNormalEnemy(3f);

        Assert.IsFalse(
            enemy.TryAttackTarget()
        );

        Assert.AreEqual(
            100,
            stats.Health,
            "Distant player should not take damage."
        );

        yield return null;
    }

    // TC06: Dead enemy cannot attack.
    [UnityTest]
    public IEnumerator TC06_DeadEnemyCannotAttack()
    {
        player.position =
            testPosition + Vector2.right * 2f;

        EnemyController enemy =
            CreateNormalEnemy();

        enemy.EnterDeadState();

        Assert.IsTrue(enemy.IsDead);

        Assert.IsFalse(
            enemy.TryAttackTarget(),
            "Dead enemy must not attack."
        );

        Assert.AreEqual(100, stats.Health);

        yield return null;
    }
}
