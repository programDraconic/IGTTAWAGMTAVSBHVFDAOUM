
// Created by ChatGPT for the Shrimp Game project.
// Automated Play Mode tests for Sniper Shrimp.

using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

public class SniperEnemyTests : EnemyPlayModeTestBase
{
    private SniperGunRotation rotation;
    private SniperLaserWall laserWall;
    private SniperAttack attack;

    private void CreateSniper(
        bool enableAttack = true,
        bool fixedAngle = true,
        float warningDuration = 0.4f)
    {
        // Create player collider.
        CircleCollider2D playerCollider =
            player.gameObject.AddComponent<CircleCollider2D>();

        playerCollider.radius = 0.3f;

        player.position =
            testPosition + Vector2.right * 4f;

        // Create sniper root.
        GameObject sniper =
            CreateObject("TestSniperShrimp");

        sniper.SetActive(false);
        sniper.transform.position = testPosition;

        // Create GunPivot.
        GameObject gunPivot =
            CreateObject("TestGunPivot");

        gunPivot.transform.SetParent(
            sniper.transform,
            false
        );

        rotation =
            gunPivot.AddComponent<SniperGunRotation>();

        SetField(
            rotation,
            "minAngle",
            fixedAngle ? 0f : -30f
        );

        SetField(
            rotation,
            "maxAngle",
            fixedAngle ? 0f : 30f
        );

        SetField(rotation, "rotationSpeed", 90f);
        SetField(rotation, "startMovingUp", true);
        SetField(rotation, "canRotate", true);

        // Create LaserOrigin.
        GameObject origin =
            CreateObject("TestLaserOrigin");

        origin.transform.SetParent(
            gunPivot.transform,
            false
        );

        // Create temporary laser sprite.
        GameObject laserObject =
            CreateObject("TestLaserSprite");

        laserObject.transform.SetParent(
            gunPivot.transform,
            false
        );

        SpriteRenderer renderer =
            laserObject.AddComponent<SpriteRenderer>();

        Texture2D texture =
            TrackAsset(new Texture2D(16, 16));

        Sprite sprite = TrackAsset(
            Sprite.Create(
                texture,
                new Rect(0, 0, 16, 16),
                new Vector2(0.5f, 0.5f),
                16f
            )
        );

        renderer.sprite = sprite;
        renderer.color = Color.red;

        // Configure wall detection.
        int wallLayer =
            LayerMask.NameToLayer("Wall");

        Assert.GreaterOrEqual(
            wallLayer,
            0,
            "Wall layer must exist."
        );

        laserWall =
            sniper.AddComponent<SniperLaserWall>();

        laserWall.laserOrigin =
            origin.transform;

        laserWall.laserSprite = renderer;
        laserWall.wallLayer = 1 << wallLayer;
        laserWall.maxDistance = 20f;
        laserWall.reverseDirection = false;

        // Configure sniper attack.
        attack =
            sniper.AddComponent<SniperAttack>();

        attack.gunRotation = rotation;
        attack.laserWall = laserWall;
        attack.player = player;

        attack.attackDamage = 25;
        attack.detectionRadius = 0.5f;
        attack.warningTime = warningDuration;
        attack.flashInterval = 0.1f;
        attack.cooldownTime = 1f;

        attack.enabled = enableAttack;

        sniper.SetActive(true);

        Physics2D.SyncTransforms();
    }

    private void CreateWall()
    {
        GameObject wall =
            CreateObject("TestWall");

        wall.layer =
            LayerMask.NameToLayer("Wall");

        wall.transform.position =
            testPosition + Vector2.right * 2f;

        BoxCollider2D collider =
            wall.AddComponent<BoxCollider2D>();

        collider.size =
            new Vector2(0.2f, 4f);

        collider.isTrigger = false;

        Physics2D.SyncTransforms();
    }

    private string GetAttackState()
    {
        FieldInfo field =
            typeof(SniperAttack).GetField(
                "state",
                BindingFlags.Instance |
                BindingFlags.NonPublic
            );

        Assert.IsNotNull(field);

        return field.GetValue(attack).ToString();
    }

    private IEnumerator WaitForState(
        string expectedState,
        float timeout = 3f)
    {
        float deadline =
            Time.realtimeSinceStartup + timeout;

        while (GetAttackState() != expectedState &&
               Time.realtimeSinceStartup < deadline)
        {
            yield return null;
        }

        Assert.AreEqual(
            expectedState,
            GetAttackState(),
            "Sniper did not enter expected state."
        );
    }

    // TC07: Gun stays within rotation limits.
    [UnityTest]
    public IEnumerator TC07_GunRotationWithinLimits()
    {
        CreateSniper(
            enableAttack: false,
            fixedAngle: false
        );

        yield return null;

        float initialAngle = Mathf.DeltaAngle(
            0f,
            rotation.transform.localEulerAngles.z
        );

        bool angleChanged = false;

        float endTime = Time.time + 0.8f;

        while (Time.time < endTime)
        {
            float angle = Mathf.DeltaAngle(
                0f,
                rotation.transform.localEulerAngles.z
            );

            Assert.That(
                angle,
                Is.InRange(-30.1f, 30.1f)
            );

            if (Mathf.Abs(angle - initialAngle) > 1f)
                angleChanged = true;

            yield return null;
        }

        Assert.IsTrue(
            angleChanged,
            "Gun should rotate."
        );
    }

    // TC08: Gun stops rotating.
    [UnityTest]
    public IEnumerator TC08_GunStopsRotating()
    {
        CreateSniper(
            enableAttack: false,
            fixedAngle: false
        );

        yield return null;

        rotation.PauseRotation();

        Quaternion savedRotation =
            rotation.transform.localRotation;

        yield return new WaitForSeconds(0.3f);

        Assert.IsFalse(rotation.IsRotating);

        Assert.Less(
            Quaternion.Angle(
                savedRotation,
                rotation.transform.localRotation
            ),
            0.1f,
            "Gun should stop rotating."
        );
    }

    // TC09: Gun resumes rotating.
    [UnityTest]
    public IEnumerator TC09_GunResumesRotation()
    {
        CreateSniper(
            enableAttack: false,
            fixedAngle: false
        );

        yield return null;

        rotation.PauseRotation();

        Quaternion savedRotation =
            rotation.transform.localRotation;

        rotation.ResumeRotation();

        yield return new WaitForSeconds(0.2f);

        Assert.IsTrue(rotation.IsRotating);

        Assert.Greater(
            Quaternion.Angle(
                savedRotation,
                rotation.transform.localRotation
            ),
            0.1f,
            "Gun should resume rotation."
        );
    }

    // TC10: Detect player and begin warning.
    [UnityTest]
    public IEnumerator TC10_PlayerDetectionAndWarning()
    {
        CreateSniper(
            warningDuration: 0.8f
        );

        yield return WaitForState("Warning");

        Assert.IsFalse(rotation.IsRotating);

        Quaternion savedRotation =
            rotation.transform.localRotation;

        yield return new WaitForSeconds(0.2f);

        Assert.AreEqual(
            100,
            stats.Health,
            "No damage during warning."
        );

        Assert.AreEqual(
            "Warning",
            GetAttackState()
        );

        Assert.Less(
            Quaternion.Angle(
                savedRotation,
                rotation.transform.localRotation
            ),
            0.1f
        );
    }

    // TC11: Sniper deals 25 damage.
    [UnityTest]
    public IEnumerator TC11_SniperDealsDamage()
    {
        CreateSniper();

        yield return WaitForState("Warning");
        yield return WaitForState("Cooldown");

        Assert.AreEqual(
            75,
            stats.Health,
            "Sniper should deal 25 damage."
        );
    }

    // TC12: Player dodges the sniper attack.
    [UnityTest]
    public IEnumerator TC12_PlayerDodgesLaser()
    {
        CreateSniper();

        yield return WaitForState("Warning");

        player.position =
            testPosition + new Vector2(4f, 5f);

        Physics2D.SyncTransforms();

        yield return WaitForState("Cooldown");

        Assert.AreEqual(
            100,
            stats.Health,
            "Player should avoid damage by dodging."
        );
    }

    // TC13: Laser stops at wall.
    [UnityTest]
    public IEnumerator TC13_LaserStopsAtWall()
    {
        CreateSniper(enableAttack: false);

        yield return null;
        yield return null;

        Assert.AreEqual(
            20f,
            laserWall.CurrentDistance,
            0.05f,
            "Laser should have full length."
        );

        CreateWall();

        yield return null;
        yield return null;

        Assert.AreEqual(
            1.9f,
            laserWall.CurrentDistance,
            0.05f,
            "Laser should stop at wall."
        );

        float visibleWidth =
            laserWall.laserSprite.bounds.size.x;

        Assert.AreEqual(
            1.9f,
            visibleWidth,
            0.05f,
            "Visible laser should shorten."
        );
    }

    // TC14: Wall protects the player.
    [UnityTest]
    public IEnumerator TC14_WallProtectsPlayer()
    {
        CreateSniper();
        CreateWall();

        yield return new WaitForSeconds(1f);

        Assert.AreEqual(
            100,
            stats.Health,
            "Sniper cannot attack through walls."
        );

        Assert.AreEqual(
            "Scanning",
            GetAttackState()
        );
    }

    // TC15: Both enemies damage shared player HP.
    [UnityTest]
    public IEnumerator TC15_SharedPlayerHealth()
    {
        player.position =
            testPosition + Vector2.right * 4f;

        EnemyController normalEnemy =
            CreateNormalEnemy(5f);

        Assert.IsTrue(
            normalEnemy.TryAttackTarget()
        );

        Assert.AreEqual(95, stats.Health);

        // Prevent additional normal enemy attacks.
        normalEnemy.gameObject.SetActive(false);

        // Wait for invulnerability to expire.
        yield return new WaitForSeconds(0.6f);

        CreateSniper();

        yield return WaitForState("Warning");
        yield return WaitForState("Cooldown");

        Assert.AreEqual(
            70,
            stats.Health,
            "Both enemies should damage shared HP."
        );
    }
}
