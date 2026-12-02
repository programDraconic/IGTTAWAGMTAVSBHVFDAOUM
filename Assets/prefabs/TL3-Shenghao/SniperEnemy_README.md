# Sniper Enemy Prefab

Author: Shenghao Zhu  
Project: Shrimp Game  
Feature: Stationary sniper shrimp enemy

## Purpose

The sniper shrimp is a ranged enemy that teaches the player to watch its aiming laser, react to an attack warning, and use walls as cover. Its body stays stationary while its arm and weapon scan through a configured angle range.

This README explains Prefab setup, behavior, verification, troubleshooting, and placement for developers and level designers.

## Project location

The project screenshot shows the Prefab folder at `Assets/prefabs/TL3-Shenghao/` and enemy scripts under `Assets/src/TL3-Shenghao/`.

Store this README beside the sniper Prefab. The screenshot truncates the sniper asset name, so select the actual sniper Prefab in that folder when following these instructions. The existing `README.md` may document other enemies; keep it unless intentionally updating that documentation.

## Parts and rotation

The sniper has three visual parts:

| Part | Responsibility |
| --- | --- |
| Body | Stationary enemy body and physical collision setup. |
| Arm and weapon | Rotates around the attachment point on the left side of the claw. |
| Red laser | Follows the weapon's aim and shows the visible path up to an obstacle or its maximum range. |

The arm's rotation pivot must be at its attachment to the body, rather than at the center of the weapon image. The weapon sprite can be offset beneath a pivot Transform so rotating the pivot keeps the attachment point fixed. Preserve the working Prefab's hierarchy and references.

The body owns the physical setup in this design. Do not add independent physics to the arm or laser unless the implementation specifically requires it.

## Attack behavior

The intended sequence is:

1. Scan between the configured minimum and maximum angles.
2. Detect the player along the aim direction when the path is clear.
3. Stop scanning and give a flashing laser warning.
4. Fire after the warning delay.
5. Apply damage if the player is still on the unobstructed firing path.
6. Pause, then resume scanning.

This design uses a laser attack rather than a moving projectile. The player can avoid the shot by leaving the firing path or moving behind cover before it fires.

## Place and configure the Prefab

1. Drag the sniper Prefab into the level.
2. Place its body inside the playable area without overlapping wall geometry.
3. Position and orient it so its scan covers a useful lane, with space for the player to dodge.
4. Check the attached behavior components for missing script references.
5. Confirm that references to the arm or pivot, laser, and player or player-detection mechanism are configured as required by those components.
6. Check the body's collider and Rigidbody2D configuration. The body should remain stationary during scanning and firing.
7. Confirm the wall and player layers or other filters used by the existing detection code.
8. Enter Play Mode and run the checks below before saving Prefab changes.

Use the attached scripts and Inspector as the source of truth for exact field names and values. The configuration purposes below describe what to locate; they are not literal Inspector labels or fixed default values.

| Setting purpose | Effect |
| --- | --- |
| Minimum and maximum scan angles | Define the arm's scan arc. |
| Scan speed | Controls how quickly the weapon searches the arc. |
| Detection or laser range | Limits the distance the sniper can detect or threaten the player. |
| Warning duration and flashing | Gives the player time to react before firing. |
| Firing damage | Controls the damage dealt by a valid shot. |
| Pause or cooldown duration | Controls the delay before another attack cycle. |
| Wall and player detection filters | Determine which colliders block the shot and which identify the target. |

Only adjust settings exposed by the current implementation. Avoid changing collision layers globally without checking other gameplay systems.

## Wall blocking

The visible laser must stop at the first blocking wall. The damage check must also respect that wall so a player behind it cannot be hit.

Check both the laser endpoint and player health: shortening the visual line alone does not prove that damage is blocked.

Walls need suitable colliders and must be recognized by the sniper's obstacle detection. Preserve the wall setup used by the working scene. The exact detection API and any wall component requirements must be read from the current scripts; this README does not assume a separate script on every wall.

## Health and death

Use the health and death components attached to the actual sniper Prefab. Check that a fatal hit prevents further attacks and damage from that enemy. If the Prefab uses a corpse sprite, death sound, or pickup, verify those references and effects separately; their assignment is not established by the folder screenshot.

## Verification

These checks define expected behavior. Record the actual result after running them.

| Check | Procedure | Expected result |
| --- | --- | --- |
| Stationary body | Observe several scan and attack cycles. | Body position remains fixed. |
| Rotation pivot | Watch the claw's attachment point while scanning. | The arm rotates without the attachment point drifting. |
| Scan limits | Observe both ends of the scan arc. | Rotation stays within the configured limits. |
| Laser alignment | Observe the laser throughout the scan. | Laser starts at the intended weapon origin and follows its direction. |
| Attack sequence | Enter the clear firing path and remain there. | Detection, warning, firing, and pause occur in order. |
| Dodge | Leave the firing path before the shot. | No damage from that shot if the player is clear at firing time. |
| Wall blocking | Put a wall between the sniper and player. | Laser ends at the wall and the player takes no damage through it. |
| Clear path comparison | Repeat the encounter without the wall. | The sniper can attack a player on the clear firing path. |
| Map placement | Inspect every sniper instance and its collider. | Each sniper is inside the playable area and outside wall geometry. |
| Death | Deal fatal damage before the next attack. | The dead sniper cannot fire or deal further damage. |

## Automated tests

The supplied Test Runner screenshot shows Play Mode suites including `SniperEnemyTests`, `EnemyMapLocationTests`, and `EnemyFatalDamageTests`.

Visible cases relevant to this Prefab include:

- `TC07_GunRotationWithinLimits`
- `TC17_SnipersInsideMap`
- `TC19_SnipersNotInsideWalls`
- `TC21_SniperFatalDamage`

Run the current tests in **Window > General > Test Runner > PlayMode** and inspect each result. The screenshot alone does not establish the assertions, full coverage, or results of every test. In particular, inspect the map tests to see whether they check scene instances, generated spawn positions, or both.

When modifying the Prefab or its scripts, rerun the applicable tests and the manual wall-blocking check. Do not treat a passing rotation test as proof that cover blocks damage.

## Troubleshooting

| Symptom | What to inspect |
| --- | --- |
| Weapon rotates around its center | Pivot position, sprite offset, and which Transform the rotation script controls. |
| Arm or laser drifts during Play Mode | Parent transforms, scale, duplicate rotation components, and animation tracks that also change the Transform. |
| Laser points away from the weapon | Laser origin, local orientation, parenting, and aim-direction calculation. |
| Laser crosses a wall | Wall collider, detection filters, maximum range, and endpoint calculation. |
| Player is damaged behind a wall | Damage detection and hit ordering as well as the visible laser endpoint. |
| Sniper never detects the player | Target reference or lookup, collider, detection filters, range, and scan direction. |
| Body moves unexpectedly | Rigidbody2D settings, attached movement components, and physics interactions. |
| Sniper appears outside the map or inside a wall | Scene placement, spawn calculation, allowed map areas, and obstacle exclusion. |
| Dead sniper keeps attacking | Death handling, timers or coroutines, and whether attack behavior is disabled. |

## Teach the player through placement

Introduce one sniper in a clear area with enough room to move and nearby cover. Let the player see the moving red line and warning before increasing the encounter difficulty.

Place a wall so the player can observe the laser ending at it. Give the player a safe opportunity to discover that standing behind cover prevents a hit. After that introduction, add encounters that require movement between cover positions.

Avoid introducing several overlapping sniper attacks or placing the first sniper where its warning cannot be seen. This placement is a recommended teaching arrangement; check the actual level before claiming it is already present.

## Questions this documentation answers

- **Level designer:** Where can I place the enemy, and what should the first encounter teach?
- **Gameplay developer:** How are body, arm, laser, detection, and damage connected?
- **Teammate adjusting difficulty:** Which settings control scan coverage, warning time, damage, and attack frequency?
- **Tester:** What results demonstrate that scanning, cover, placement, and death work?

When behavior changes, update the relevant setup instructions, expected results, and test evidence together.
