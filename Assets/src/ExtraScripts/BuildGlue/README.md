# BuildGlue

Glue code for the build (TL1). Lives in the main assembly (no asmdef), so it can see every team's code
without anyone's files being edited. Nothing here changes TL3's, TL4's or TL2's scripts.

| File | What it does |
|---|---|
| `PoolEnemySpawner` | Spawns enemies at authored spawn points, "buying" them from the stage's pool (Easy 50 / Medium 200 / Hard 350, times the step multiplier). At cost 10 that is 5 / 20 / 35 enemies. When the pool is spent and all are dead, it enables an exit object and fires `onCleared`. |
| `GlueEnemyTuning` | Randomises each spawned enemy: size (x0.75 to x1.5), health (size-driven, +/-50% of `baseHits`), speed (x0.5 to x2, small = fast). Uses reflection for the private health/speed fields. |
| `GlueSpawnSafety` | Copy of TL3's `EnemySpawnSafety` (wall-overlap check), tested at the largest enemy size. |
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
