# Complete Summon System — setup and handoff

## Demo

Choose **Gagan > Open Complete Summon Demo**, then Play. The menu creates and
saves `SummonCompleteDemo.unity` on first use. The original `TL2-Gagan-Demo` is
still the small orbit/binding demonstration.

1. Click Unlock orbiting, then Use orbiting. The cyan helper circles the green
   player and automatically hits red targets in weapon range.
2. Move the green player's Transform while playing. Orbiting follows; Hunting
   moves toward targets; Totem stays at its deployment point. Revenge follows
   and attacks for two seconds after the demo trigger (or actual player HP loss).
3. Unlock and select each type. Switching removes the old helper.
4. Stop / Start demo run removes/recreates the helper without deleting unlocks.
   Stop Play, play again: saved unlocks should remain available.
5. Targets use the team's EnemyHealth. Restart Play to restore targets.

The demo has no keyboard movement or enemy AI. Move the player Transform to test
positions. Unlock buttons are test tools, not production dating rewards.
The demo stores unlocks in `gagan-summons-demo-v1.json`, separate from production
progress, so demonstrating every type does not award real-game unlocks.

## Patterns

**Facade:** SummonFacade exposes UnlockSummon, InitializeRun, UpdateSummons, EndRun.
**Memento:** PlayerProfile is Originator; ProfileMemento is immutable snapshot;
SaveRepository is Caretaker. Returned ID arrays are copies. Failed saves roll
back the profile; duplicate/unknown unlocks change nothing.

PermanentBonus is captured/restored as summon profile data. Current definitions
award no nonzero bonus and do not alter TL6 player statistics.
The profile also stores deduplicated permanent reward records from TL5. Read
them with `SummonFacade.GetPermanentBonuses()`; TL6 owns conversion into player
stat modifiers. Storing a bonus record is not evidence that a stat was applied.

## Team integration

SummonSceneInstaller installs a scene-local SummonGameController unless one
exists. It skips the old binding demo/stress scene. Scene unload destroys it and
the helper; the next scene reloads the profile from disk.

- TL1: RunSessionRunner's IsRunActive/RunsSimulation gate updates when available.
  Session/run ID changes reset the helper. Scenes without that runner use an
  active living player as their available run boundary; no TL1 event is invented.
- TL6: assign Player, tag it Player, or use its PlayerHealthController. HP loss
  triggers Revenge; death ends summon activity. In production, if the tagged
  player lacks that component, the bridge attaches TL6's existing component;
  it does not invent health rules or reset the player's HP.
- TL5: subscribes to DatingFeature.Controller.UnlockEarned. Existing exact reward
  strings for Orbiting Familiar and Hunting Summon map to orbiting/hunting.
  Totem and Revenge can be awarded with UnlockSummon(id); TL5 currently has no
  reward for them. Standalone DatingMVP's private controller is not hooked.
  DatingFeature progress is captured periodically when changed and when leaving
  the phase; it is restored through DatingController.RestoreState on next entry.
  Unlocks, relationship snapshots and permanent rewards save as one transaction.
  A failed reward save restores the previous relationship state. The existing
  TL5 snapshot represents affection, stage and gift count, not full gift objects;
  TL5's RestoreState reconstructs affection/stage and clears its gift-history list.
- TL2: typed AttackRequest goes through SummonWeaponAdapter. PistolWeapon owns
  range, ammo, cooldown and reload. A new run gets a fresh weapon.
- Enemies: candidates are existing EnemyHealth components, refreshed every 0.25s
  and revalidated before attack. Its API is TakeHit(), so one accepted shot is
  one hit. WeaponData.damage is not converted into repeated hits. EnemyHealth
  retains ownership of death and loot.

Controller methods for teammates: UnlockSummon(id), SelectSummon(id), EndRun().
ConfigureScene(player, repository) lets a host supply its own persistent store.
`ResetProfile()` saves a fresh profile transactionally, stops its runtime helper,
and resets a currently connected dating controller. It is an explicit host API;
no user profile is reset automatically when entering the demo.
IDs: orbiting, hunting, totem, revenge. No teammate source files were rewritten.
Unlocked companions can also be selected in the bottom-right gameplay panel.

## Save data and failures

`Application.persistentDataPath/gagan-summons-v1.json` stores unlock IDs and
permanent summon bonus data, relationship snapshots and permanent reward records,
not runtime positions/targets/timers. Schema version 2 reads version-one summon
profiles without losing their unlocks. The existing v1 filename/key is retained
so older saves are found. A temporary
file atomically replaces the old save, retaining a .bak. Corrupt/unsupported
saves report an error and block overwriting the original. Desktop builds use
the file repository. Web builds use Unity PlayerPrefs (browser IndexedDB) with
the same snapshot validation and separate demo/production keys. Browser storage
can be cleared by the player; persistence still needs testing in the deployed
browser build. The PlayerPrefs repository is tested separately in the Editor.

## Verification

Run **Window > General > Test Runner > EditMode > Gagan.Tests**. Tests cover 200
disk cycles, 100 duplicate requests, 100 polymorphic calls, 100 invalid targets,
100 model cleanup cycles, 50 forced failures, snapshot isolation, orbit geometry,
movement, pause/revenge gating and weapon range/cooldown.
Additional checks round-trip full relationship/reward snapshots, migrate a v1
profile, deduplicate bonuses, and verify transactional profile reset and failed
dating-save rollback.

The runtime test also enters Play Mode and checks 100 real helper cleanup cycles.
The team integration test covers run start/end, pause, health/revenge, death and
the existing TL5 Warm-stage unlock event using real teammate classes.
Inspect the demo Hierarchy after stopping and switching. Before shipping, verify actual dating unlocks, player
death, scene transitions and desktop restart. Record observed results, not plans.

## AI-use record

AI assisted the behaviors, Facade/Memento, adapters, demo, tests and documentation
in response to the request to complete this feature. The assistant inspected the
Champion and team interfaces and corrected a Unity 6.5 GetInstanceID compile
error. Actual test and manual verification results must accompany this record.
See VERIFICATION.md for the observed results and the bugs caught by the checks.
