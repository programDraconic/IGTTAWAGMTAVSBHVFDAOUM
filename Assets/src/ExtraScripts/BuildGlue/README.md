# BuildGlue

Glue code for the build (TL1). Lives in the main assembly (no asmdef), so it can see every team's code
without anyone's files being edited. Nothing here changes TL3's, TL4's or TL2's scripts.

| File | What it does |
|---|---|
| `PoolEnemySpawner` | Spawns enemies at authored spawn points, "buying" them from the stage's pool (Easy 50 / Medium 200 / Hard 350, times the step multiplier). At cost 10 that is 5 / 20 / 35 enemies. When the pool is spent and all are dead, it enables an exit object and fires `onCleared`. |
| `GlueEnemyTuning` | Randomises each spawned enemy: size (x0.75 to x1.5), health (size-driven, +/-50% of `baseHits`), speed (x0.5 to x2, small = fast). Uses reflection for the private health/speed fields. |
| `GlueSpawnSafety` | Copy of TL3's `EnemySpawnSafety` (wall-overlap check), tested at the largest enemy size. |
| `GlueEnemySteering` | Wall sliding for chasing enemies: when a static wall is directly ahead it redirects the enemy's velocity along the wall, and flips sides / sidesteps if the enemy barely moves. Added to each spawned enemy automatically (toggle `Wall Sliding` on the spawner). |
| `EnemyDirectionArrows` | Edge-of-screen arrows for off-screen enemies, an "Enemies left" counter, and an arrow to the exit once the area is cleared. Added to the spawner automatically (toggle `Show Indicators`). |
| `GlueEnemySpeedScaler` | Enemy speed x3 while off camera, x1.5 once on camera (settable on the spawner). Added automatically. |
| `WeaponSelectorHud` | Clickable weapon bar (sprite + "[1] Pistol" hint) for the RuntimeEnvironment HUD. Add it to `HudRoot`. Hidden on the Hidden Scenes / Hidden Stage Types lists (default Dating, Win, Loss). |
| `SummonToggleHud` | HUD button (a copy of Pause Game's look) that flips Gagan's companion between Hunt and Orbit. Add it to `HudRoot`. Shows once a summon is unlocked. |
| `GlueDatingController` + `DateScript` | Replaces Wyatt's gift screen on the dating scene with dialogue-tree dates. Creates itself when `S3-S7-Dating` loads (no wiring). Reports pass/fail to SceneFlow and unlocks the reward summon. Dates are text files in `Resources/DateScripts` (see `_README.txt` there). |
| `GlueRunBridge` | Starting a New Game (not Continue) clears Gagan's summon save so allies are earned on dates. No wiring. |
| `GlueRoundScaling` | Enemies get faster / tougher / more numerous after every finished round, per menu difficulty, with a soft limit. Lives on `PoolEnemySpawner` (Round Scaling section). |
| `GlueVictoryScreen` | S10-Victory: Return to Main Menu + Quit buttons and a working pause (Esc or the Pause button). Creates itself, no wiring. |
| `GlueAspectLock` | Standalone builds only: keeps the window / fullscreen mode at 16:9 (ultrawide gets side bars from the display). No wiring. |
| `GlueUiClickGuard` | Stops a click on a UI button (weapon bar, pause button...) from also firing a bullet. Created automatically. |
| `DifficultyPersistence` | Saves the menu difficulty in PlayerPrefs and re-applies it to `LaunchIntent` at startup. |
| `DifficultyButton` | Put on the main menu's difficulty Button. Click cycles Easy / Medium / Hard and saves. No OnClick wiring needed. |

## Wiring: S3-S7-GameplayLoop

1. Untick (disable) the old `MonsterSpawner` object/component. It never stops spawning.
2. Create an empty GameObject `PoolEnemySpawner` and add the `PoolEnemySpawner` component.
   - Player: drag the Player (or leave empty; it finds the tag `Player`).
   - Spawn Points: drag in the same 5 spawn point transforms the old spawner used.
   - Enemy Types: size 1, drag `Assets/prefabs/TL3-Shenghao/Enemy.prefab`, cost 10, weight 1.
   - Exit Object: see step 3.
3. Create a trigger object (a door or portal sprite) with a Collider2D set to Is Trigger and the
   `StageExitTrigger` component (outcome Success). Set the GameObject **inactive** and drag it into the
   spawner's Exit Object slot. The Player must have the tag `Player`.
4. On Gagan's `CombatArenaController`, clear the `Enemies` list. (It will log one harmless error about
   having no enemies. It is only there to hide the pickup debug UI.) Its "Continue to dating" button
   will not appear.

The enemy prefab ships with `hitsToKill: 1`; the spawner overrides it per enemy from `Base Hits` (default 3).

## Wiring: S0-MainMenu

1. Duplicate the Start button, rename it `DifficultyButton`.
2. Add the `DifficultyButton` component to that button. Leave OnClick empty.
3. Its label updates itself ("Difficulty: Medium").

The choice applies to **New Game**. Continue keeps the difficulty the saved run was started with.

## Not changed
S1-Tutorial keeps its own spawner and trigger.
