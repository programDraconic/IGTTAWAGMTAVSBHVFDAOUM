# GaganOrbitingSummon — Summon Prefab Guide

**Author:** Gagandeep Singh, Team 3, TL2+

**Updated:** December 2, 2026

**Unity version used:** 6000.5.10f1

**Prefab location:** `Assets/prefabs/TL2-Gagan/GaganOrbitingSummon.prefab`

## Description

A prefab is a saved GameObject that we can reuse in Unity. This prefab is used
for a small companion that helps the player.

The summon system has four types:

- **Orbiting:** moves in a circle around the player.
- **Hunting:** moves toward an enemy. If there is no enemy, it moves back toward the player.
- **Totem:** stays where it was placed.
- **Revenge:** reacts when the player loses health and can attack for two seconds.

Only one companion is active at a time. Choosing another one removes the old one.

**Important:** dragging this prefab into a scene by itself only gives you the
old circle-movement demo. The full summon system adds attacks, unlocks and saving.
In the normal game, the system creates the companion for you.

## Components

A component is a part of a GameObject that gives it settings or behavior.
This prefab has three components:

1. **Transform**
   Sets the companion's position, rotation and size. The script changes its
   position to make it move.
2. **Sprite Renderer**
   Shows the companion's picture. The old prefab uses a circle. The full system
   chooses the picture for the selected summon, such as the aqua shrimp or orange
   crab. It makes the pictures a similar size so they fit the game.
3. **GaganOrbitController**
   Makes the original demo move in a circle around the player. You must give it
   a Player reference. This script alone does not attack enemies or save unlocks.

The prefab does not use an Animator, Rigidbody2D or Collider2D. The pictures do
not have animation frames. Scripts move them and send hits to enemies.

In the full system, **SummonGameController** manages the companion.
**SummonFacade** gives it simple ways to unlock, start, update and stop a summon.
When the full demo uses this prefab, it turns off the old GaganOrbitController
so the two scripts do not try to move the same object.

## Settings in the Inspector

These settings are for the old circle-movement demo:

| Setting | Starting value | What it means |
| --- | --- | --- |
| Player | None | Drag the player's Transform here on the object in your scene. |
| Radius | 2 | How far the companion stays from the player. |
| Degrees Per Second | 90 | How fast it goes around the player. At 90, one circle takes about four seconds. |

Change these settings before pressing Play. A negative speed changes the direction.
If Player is empty, the companion will not move. The full system uses its own
movement settings, so changing the old demo's fields does not change normal gameplay.

## Setup: try the full demo

1. Stop Play mode.
2. At the top of Unity, choose **Gagan > Open Complete Summon Demo**.
3. Press **Play**.
4. Click **Unlock orbiting**, then **Use orbiting**.
5. Watch the aqua shrimp move around the green player. It can hit red targets nearby.
6. Unlock and choose **hunting** to see the orange crab move toward a target.
7. Try the other types. Revenge has a test button to trigger its response.
8. Use **Stop / Start demo run** to remove and bring back the companion.

This demo has no keyboard movement. To move its player, select Demo Player in the
Hierarchy and change Position in the Inspector while the demo is running.
The demo saves its unlocks separately from the normal game.

## Setup: use the normal game

1. Open **Assets > scenes > S0-MainMenu**.
2. Press **Play**, then click **Play Game**.
3. The game adds **Gagan Summon System** automatically. You do not need to drag
   this prefab into the tutorial.
4. Unlock companions by giving gifts and clicking **Advance Relationship** in
   the dating scene. **Warm** unlocks Orbiting. **Betrothed** unlocks Hunting.
5. In gameplay, use the **Companion** buttons to choose an unlocked summon.

For The Vampire Shrimp, one Blood Vial adds 5 affection points. Starting from zero,
six Blood Vials give 30 points. Click Advance Relationship up to four times to
reach Betrothed. The stages need 4, 10, 18 and 28 points. Gifts add points; the
Advance button moves to the next stage.

## Play the combat area

For a quick fight, stop Play mode and choose **Gagan > Open Combat Arena**.
You can also open **Assets > scenes > S3-S7-GameplayLoop**.
Press Play. The scene starts the shared run system automatically.

- Move with WASD or the arrow keys. Aim with the mouse and click to shoot.
- Fight three normal enemies and one sniper. Your selected summon attacks too.
- The number at the top shows how many enemies are left.
- After all four enemies die, click **Continue to dating**.
- Give gifts or talk, then click **Back to the fight** to enter the next round.

The run, health and saved summon unlocks stay connected between these scenes.
The tutorial still introduces enemies later: move downward to reach its encounter.

The team still needs to choose how players earn Totem and Revenge in normal gameplay.

## How attacking works

The summon looks for a nearby enemy with an **EnemyHealth** component. This is
the component that counts hits and makes the enemy die. Friendly characters that
talk to the player are not enemies.

- It checks for enemies every 0.25 seconds.
- It can attack from up to 4 Unity units away.
- It waits at least 0.75 seconds between shots.
- After 12 shots, it needs 1.5 seconds to reload.
- Each successful shot counts as one hit. The enemy decides how many hits it takes to die.
- Hunting moves at 4 Unity units per second toward its target.

Each successful shot now shows a bright yellow bolt moving from the summon to
the enemy's position, followed by a short hit flash. The effect freezes when the
game is paused and clears when the companion is removed. It shows the hit that
the weapon already applied; it does not cause a second hit or collide with walls.
You can also look for **hit received** and **killed; despawning** in the Console.

Pausing stops movement and attacks. Ending the run or the player dying removes
the companion. Unlocked companions stay saved for later runs.

## Requirements

- Use the team's Unity project. This guide was checked with Unity **6000.5.10f1**.
- Keep the team's weapon, enemy health, player health, run and dating scripts.
  Copying just this prefab into a different project will not include the full system.
- The game needs a player and enemies with **EnemyHealth**.
- Saving in an actual browser build still needs to be checked.

## Testing and common problems

To run the tests, open **Window > General > Test Runner > EditMode > Gagan.Tests**.
The latest local team EditMode run passed **133 tests**. These include Orbiting and
Hunting attacking a normal enemy, pausing, unlocking through dating, saving and
switching companions. The full local PlayMode suite also passed **28 tests**.

| Problem | What to check |
| --- | --- |
| No summon appears | Is it unlocked? Is the player alive? Is a run active? Summons do not appear during dating. |
| The old demo does not move | Did you assign Player? Is the script enabled? Is the speed above zero? Is the game paused? |
| It does not attack | Is the target an active enemy with EnemyHealth? Is it close enough? Is the game paused? |
| I cannot see the picture | Check the camera, Sprite Renderer, position and size. |

The normal enemy and sniper now both use EnemyHealth. The combat room has enemies,
and dating returns to the next fight. Local and GitHub test results are recorded
in the verification file below. Browser-build saving and final game balance still
need a separate release check.

## How the level can teach the player

First, give the player space to move with Orbiting and see it follow them.
Then place one normal enemy nearby so the player can see what the companion does.
For Hunting, put one enemy a little farther away so its movement is clear.
Keep friendly characters away from this first example to avoid confusion.

This is a suggested level setup. The current tutorial does not yet show all of
these steps clearly.

## Artwork credit

The four summon pictures were made with an AI image generator on November 29,
2026: an aqua shrimp, an orange crab, a shell shrine and a purple ghost shrimp.
They are still pictures, not animation sheets. They were not taken from the
instructor's slime example. AI also helped with code, tests and this guide.
See [SUMMON_ART.md](SUMMON_ART.md) for more details.

## More information

- [Full setup guide](../../src/TL2-Gagan/SUMMON_SETUP.md)
- [Test results and unfinished parts](../../src/TL2-Gagan/VERIFICATION.md)
- [Test coverage](../../tst/TL2-Gagan/README.md)
- [Open this guide in a browser](SummonPrefabGuide.html)
