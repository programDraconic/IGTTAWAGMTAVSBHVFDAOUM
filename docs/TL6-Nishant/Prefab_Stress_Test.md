# Player Core Shrimp Prefab

**Author:** Nishant Patel · **Team:** Married to a Vampire Shrimp · **TL:** 6

**Prefab:** `TL6_PlayerCore` · **Documentation version:** 1.0 · **Verified Unity version:** 6000.5.10f1

## Description

Player Core Shrimp is a reusable 2D object for my stress-test scene. Each shrimp moves around an arena, bounces when it collides, and calculates its Might using either a percentage modifier or a flat modifier. The scene can create many copies so I can observe how performance changes.

This prefab demonstrates reusable objects, 2D physics and dynamic binding. My player health feature is documented separately in [Player Health](Player_Health.md).

## Included files

| File | Purpose |
|---|---|
| `Assets/prefabs/TL6-Nishant/TL6_PlayerCore.prefab` | Saved reusable shrimp object. |
| `Assets/prefabs/TL6-Nishant/TL6_Shrimp.png` | Copy of the team's shrimp artwork. |
| `Assets/src/TL6-Nishant/PlayerCoreStressBody.cs` | Movement, collision response and the Might calculation. |
| `Assets/src/TL6-Nishant/PlayerCoreStressTest.cs` | Spawning, controls and FPS measurements. |
| `Assets/src/TL6-Nishant/StatModifier.cs` | Parent class with a virtual Apply method. |
| `Assets/src/TL6-Nishant/FlatModifier.cs` | Child class that adds five. |
| `Assets/src/TL6-Nishant/PercentModifier.cs` | Child class that multiplies by 1.2. |
| `Assets/tst/TL6-Nishant/TL6_PlayerCore_Stress.unity` | Ready-to-run demonstration scene. |
| `Assets/tst/TL6-Nishant/TL6_Tests/PlayerCorePrefabTests.cs` | Automated prefab checks. |

## Features

- Spawn separate copies from one saved prefab.
- Move with Rigidbody2D and bounce off arena walls and other objects.
- Switch between two modifiers through a StatModifier reference. With base Might 10, PercentModifier gives 12 and FlatModifier gives 15.
- Keep modifier choices independent between prefab instances.
- Display object count, current FPS and stress-test status.
- Measure a starting FPS, then add 100 objects at a time until FPS reaches half the starting value or the object limit is reached.
- Clear the spawned objects and run the demonstration again.

## Components

| Location and component | What it does |
|---|---|
| Root: Transform | Stores position, rotation and scale. |
| Root: Rigidbody2D | Moves through Unity's 2D physics. Body Type is Dynamic, Gravity Scale is 0 and rotation is frozen. |
| Root: CircleCollider2D | Gives the shrimp a solid collision boundary with radius 0.18. Is Trigger is off. |
| Root: PlayerCoreStressBody | Stores movement settings and calls the selected modifier. |
| Child, Shrimp visual: SpriteRenderer | Displays TL6_Shrimp. The child is scaled to fit the small physics body. |

## Requirements

- The team Unity project, opened with Unity 6.5, version 6000.5.10f1, which is the version used for verification.
- Keep the TL6 scripts, their assembly references, prefab and sprite together in the project.
- Use the supplied stress-test scene for the arena walls, camera and demonstration controls.
- For a device build, install the relevant Unity platform support and include this stress-test scene in that test build.

## Setup instructions

1. Stop Play mode before opening a different scene.
2. In Unity's top menu choose **TL6 > Open Player Core Stress Scene**. You can also open `Assets/tst/TL6-Nishant/TL6_PlayerCore_Stress.unity` from the Project panel.
3. Select **Stress Test** in the Hierarchy. Its Prefab field should reference the PlayerCoreStressBody on TL6_PlayerCore. The saved scene already has this reference.
4. Press Play. In the Editor, one moving shrimp appears automatically.
5. Click **Spawn 10** or **Spawn 100** to create more copies. The object count includes the original shrimp.
6. Click **Switch modifier**. The displayed Might changes between 12 and 15.
7. Click **Clear all** to remove the copies, then stop Play mode.

To inspect the asset, open **Assets > prefabs > TL6-Nishant > TL6_PlayerCore**. Select the root to show physics and the script; select its **Shrimp visual** child to show the SpriteRenderer.

## Controls

| Button | Result |
|---|---|
| Spawn 10 / Spawn 100 | Adds that many copies, up to the configured limit. |
| Switch modifier | Changes existing instances between percent and flat modifiers. |
| Start test | Clears the scene, creates one shrimp and starts the FPS measurements. |
| Stop test | Cancels the measurement. Cancelling is not a measured FPS break. |
| Clear all | Stops the test, removes the copies and clears its recorded values. |

Manual spawning and modifier switching are disabled while a measured test runs. Exported builds start the measured test automatically.

## Inspector settings

| Setting | Default | Meaning |
|---|---|---|
| Move Speed, on the prefab script | 2 | Movement speed of each shrimp. |
| Base Might, on the prefab script | 10 | Input to the selected modifier. |
| Arena Half Size, on Stress Test | X 8, Y 4 | Arena extends from -8 to 8 horizontally and -4 to 4 vertically. Keep the walls consistent with these bounds. |
| Maximum Objects | 2000 | Upper limit on spawned copies. |
| Sample Seconds | 2 | Time used to measure FPS at each stage. |
| Settle Seconds | 1 | Wait before each measurement. |

The panel's Might label describes the default Base Might of 10. If you change Base Might, check the instance's Might value instead of treating that label as a new calculated result.

## Stress-test measurements

Click **Start test**. The scene settles and measures its starting FPS with one shrimp. It then adds 100 copies, settles and measures again. The target is half that run's starting FPS. A starting value of 120 FPS would give a 60 FPS target; this is an example, not a measured result.

Record the starting FPS, half-FPS target, object count at the break, measured FPS and actual device. The Console logs these values when the test ends. Reaching 2000 objects without halving FPS means the limit was reached; it does not establish a breaking point. Editor FPS and automated headless checks are not phone-performance results. The test measures FPS, not the separate physics-violation threshold.

## Demo video

[Watch the Unity stress-test recording](../../Assets/prefabs/TL6-Nishant/Media/PlayerCoreStressTest.mp4). The browser version plays this clip directly.

This 18-second Unity Editor recording shows shrimp spawning and FPS sampling. The test is still running when the recording ends; the clip does not show a completed FPS breaking-point result. A smaller MP4 copy focuses on the Game view, and the original MOV is preserved separately.

## Automated verification

The two prefab tests check that the saved asset instantiates with its sprite and dynamic physics, and that changing one instance's modifier leaves another instance unchanged. The stress-scene test checks movement, spawning, clearing and measurement behaviour.

These three checks passed within the 10-case TL6_Tests assembly in the saved December 1 run. That run passed 119 selected team tests, including 41 personal TL6 tests. See [the saved test results](Test_Results_2026-12-01.xml). These are functional checks, not a measured device-performance result.

## Credits and assistance

The sprite is a copy of the team's `Assets/game-ip/GameShrimp.png`, saved in my personal prefab folder as TL6_Shrimp.png. Its original creator and licence still need to be confirmed before redistribution.

Codex assisted with the implementation, tests and this documentation. See [the AI interaction log](AI_Interaction_Log.md).

The document structure takes inspiration from the course's [Audio Manager prefab example](https://eodl-webv-1.eo.uidaho.edu/drbc/cs383/OralExam/prefab_AudioManager.html); the contents describe this shrimp prefab.
