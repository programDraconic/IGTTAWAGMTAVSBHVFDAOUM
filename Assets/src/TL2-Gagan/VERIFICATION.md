# Summon verification — November 29, 2026

Unity 6000.5.10f1, Windows desktop. Full profile/integration run: **48 passed,
0 failed**, including the Gagan tests and existing teammate tests. The runtime
test enters Play Mode and stops/restarts the actual scene helper 100 times.

Observed in the open Unity project:

- All four IDs unlock and can be selected in the dedicated demo.
- Orbiting attacks live EnemyHealth targets; targets despawn through their own
  death implementation. Hunting approaches a target and replaces the old helper.
- Revenge waits without a trigger. With the player moved into range, its demo
  trigger attacks and kills a target.
- Stop removes the helper and leaves it absent; Start creates one again.
- Stopping and restarting Play Mode retains all four demo unlocks.
- The saved scene is left outside Play Mode; temporary player-position changes
  made during the test are not saved into the scene.

Two defects caught during verification:

1. The 200-cycle disk test caught a Windows/Mono File.Replace failure when reusing
   its backup argument. Saving now copies the previous primary to backup first,
   then replaces the primary without that argument, with bounded IO retries.
2. The manual Stop check caught the helper restarting through the production
   fallback after demo mode was toggled off. Demo configuration and run activity
   are now separate. The 100-cycle Play Mode test protects that fix.

The team integration test exercises the real RunSessionRunner, pause/resume,
PlayerHealthController damage/death, and DatingController's Warm-stage unlock
event, using an in-memory repository to isolate player progress.
The follow-up adds schema migration, full relationship snapshot/reward round-trip,
bonus deduplication, transactional profile reset and failed dating reward rollback.

Scope of evidence: the PlayerPrefs repository round-trip passes in the Editor;
it is not evidence of persistence in a deployed browser build. Complete production
scene-flow validation remains a release check. TL5
currently awards Orbiting and Hunting only; Totem/Revenge have a public unlock
API but need reward decisions by the team. Existing definitions award no nonzero
permanent bonus. No completed team integration or grading outcome is implied by
passing the isolated tests.
TL5 permanent bonus rewards are persisted as plain records for TL6's stat intake;
the summon layer does not itself apply HP or Might changes to teammate data.

AI assistance produced substantial code, tests and documentation in this change.
Keep this record with the actual conversation; the student must review and be
able to explain the implementation rather than claim unaided authorship.

## December 2, 2026: production Orbiting combat verification

On team main e0e381c, the complete local EditMode suite passed: 127 passed,
0 failed, 0 skipped (Unity 6000.5.10f1). This includes the new
SummonCombatIntegrationTests.OrbitingHitsRealEnemyPrefabOnlyInRangeAndWhilePlaying.
It starts RuntimeEnvironment and the production tutorial, uses TL3's actual
Enemy.prefab, and disables player shooting to isolate the summon. Assertions
prove zero hits outside range, zero hits while paused, and one lethal hit plus
real enemy despawning after resuming in range. It uses an in-memory profile;
no runtime attack-code change was required. AI assisted in writing this test.

Manual checks also confirmed main menu to tutorial, dating's Warm-stage Orbiting
unlock, persistence, and the companion appearing in the tutorial. Dating's
Back to the fight still opens a blank S3-S7-GameplayLoop scene; the full team
flow remains an integration limitation. This verification does not claim that
the whole game is finished or that WebGL has been validated.

## December 2 follow-up: Hunting and both dating unlocks

The complete local EditMode suite now passes 129 tests (zero failures/skips).
The combat fixture runs both Orbiting and Hunting against the production normal
enemy prefab with player shooting disabled. Hunting approaches the enemy over
one measured second of simulation; both respect weapon range and pause, and
kill/despawn the enemy. Explicit frame/time loops avoid premature assertions
when an EditMode coroutine enters Play Mode.

A separate integration check uses the real DatingFeature and Blood Vial gifts:
Warm unlocks Orbiting; Betrothed unlocks Hunting; saved snapshots retain both;
companion selection replaces the previous visual. Temporary profiles isolate
this check from the player's save. AI assisted with these tests.

Remaining team integration gaps observed, not claimed fixed:
- Dating's Back to the fight loads a blank GameplayLoop scene.
- ShrimpSniper.prefab does not contain the EnemyHealth component searched by
  summons; the verified normal enemy prefab does. Sniper damage needs a shared
  health connection before summon combat can cover that enemy type.
- GitHub run 46958761937 passed its 127 EditMode tests, but failed the separate
  PlayMode EnemyMapLocationTests.TC16_NormalEnemiesInsideMap and
  TC18_NormalEnemiesNotInsideWalls: no enemies found in S1-Tutorial.

## December 2: visible summon attacks

Added SummonAttackFeedback. Each accepted weapon hit shows one yellow traveling
bolt (0.22 seconds), followed by a fading hit ring (0.18 seconds). These are
cosmetic effects: damage remains one immediate EnemyHealth.TakeHit per accepted
shot; effects do not deal damage again, block on walls, or change ammo/cooldowns.
The target point is captured before damage so lethal hits still show feedback.

The controller advances effects only while the run simulates. EndRun, switching,
death and scene cleanup remove active effects. A shared material is released
when the feedback component is destroyed. No imported art or projectile prefab
is required; runtime LineRenderers use the project's existing sprite shader.

Full local EditMode suite: 130 passed, 0 failed. Real enemy tests for Orbiting
and Hunting still prove exactly one lethal hit and now also check a visible
bolt, pause freeze and immediate cleanup. A separate test checks travel, impact
ring and expiry. AI assisted this code, tests and documentation.

## December 2: playable combat and test repairs

Complete local validation: 133 EditMode tests and 28 PlayMode tests passed.
The previous TC16/TC18 failures came from waiting at the tutorial entrance while
its authored enemy requires the player to enter the Y <= 20 encounter region.
The tests now enter that region. This exposed a real spawn overlap: MonsterSpawner
could choose a point inside a wall. EnemySpawnSafety now rejects wall-blocked
positions using the actual enemy collider footprint; all four map tests pass.

S3-S7-GameplayLoop now contains the existing tutorial player (movement, aim,
weapons and artwork), three authored normal enemies, a sniper, a floor, boundary
walls and camera. Clear the four enemies, then Continue to dating. Dating exits
and existing scene-change triggers use SceneFlow when available, preserving the
RuntimeEnvironment, run ID, health and progression. Direct combat scene play
loads RuntimeEnvironment automatically. Gagan > Open Combat Arena opens the scene.
Pickup debug controls are hidden in combat/dating while level-up cards remain.

The sniper prefab now has EnemyHealth (three hits). Dead health targets reject
further summon attacks, and a killed sniper cannot fire later that frame.
Regression tests cover sniper hits, blocked spawn points and combat -> dating ->
combat with the same run, health and companion unlocks. Test profiles are in memory.
AI assisted these integration changes, scene setup, tests and documentation.

The combat room is a basic playable encounter, not a claim of completed final
balancing, all story/dialogue work, or deployed-browser save verification.

The manual Game-window check also found clipped upgrade choices and a dating
return button hidden behind the XP bar at narrow sizes. Upgrade cards now fit
the available window, the selection handler returns immediately after replacing
its choices array, and underlying summon controls hide during the upgrade pause.
The dating return button is at the top left, away from the XP bar. Choosing a
card and resuming combat was checked in the actual Game window.

## December 7: pre-postmortem verification

Fresh Windows Editor checks passed 133 EditMode tests and 28 PlayMode tests.
This includes all 32 Gagan summon/integration tests. A manual production combat
check cleared the authored enemies without player shooting, selected upgrades,
switched companions, and returned through dating to another combat encounter.
Unity was left outside Play Mode; no authored scene changes were saved.

GitHub's previous setup failure was an unauthenticated game-ci latest-release
lookup receiving HTTP 403. The workflow now pins CLI v0.1.77 and provides the
standard GitHub token to the runner environment. The next Linux run passed all
133 EditMode tests but exposed an intermittent PlayMode wall overlap in TC18.
Spawn-point checks now reject an existing enemy footprint and synchronize newly
spawned transforms, preventing initial groups from stacking at the same point.
The regression also checks occupied and subsequently clear points without a
caller-side physics sync. All 32 summon/integration tests passed again locally.
The Linux workflow must still confirm this final wall-safety change.

Scope: Orbiting and Hunting are the production dating rewards. Totem and Revenge
remain available through the summon API/demo; their production reward design is
not assigned here. This check is not deployed WebGL verification or approval of
all teammates' content, balancing, or the complete menu-to-ending route.