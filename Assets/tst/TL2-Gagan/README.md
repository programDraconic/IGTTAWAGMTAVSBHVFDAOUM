# TL2+ Gagan - Binding Tests

The `Tests` folder contains an Editor test assembly and `BindingTests.cs`.
The tests confirm that a base `Summon` reference calls the correct override for
all four summon subclasses. Open Unity Test Runner and run the EditMode tests.
# Gagan summon tests

Open Window > General > Test Runner > EditMode and run Gagan.Tests. The assembly
includes standard tests and coroutine tests that temporarily enter Play Mode.
Run the entire team's EditMode suite before pushing changes to main.

Coverage:

- Existing five binding and missing-target tests.
- 200 actual disk save/load cycles (50 per summon ID).
- 100 duplicate unlock requests, with exactly one stored ID.
- 100 polymorphic calls (25 per subclass).
- 100 invalid-target cases with zero attack dispatches.
- 100 model cleanup cycles, plus 100 actual Play Mode start/stop cycles.
- 50 injected save failures, retaining the previous saved/profile state.
- Immutable Memento arrays and restoration of permanent-bonus data.
- Orbit radius/player tracking, hunting movement, stationary totem, revenge
  gating, pause, weapon range/cooldown/reset, corrupt-save preservation.
- PlayerPrefs repository round-trip with a unique temporary test key.
- Real teammate run, pause/resume, player-health/death, and dating unlock events.
- Full relationship snapshot/reward persistence, version-one migration, deduplicated
  bonus records, profile reset, and failed dating-save rollback.

- Production tutorial combat: Orbiting attacks the actual TL3 Enemy prefab through
  the weapon adapter; out-of-range and paused targets remain unharmed; resuming
  in range delivers the lethal hit and runs enemy despawning. Player firing is
  disabled and the profile is in memory to isolate the summon and protect saves.

Regressions caught while developing this feature: reused File.Replace backup
paths could fail during repeated saves on Windows; the demo Stop button could
accidentally reactivate the summon through production fallback logic. See the
feature's VERIFICATION.md for observed results and remaining release checks.

Follow-up combat coverage includes Hunting pursuit, both normal-enemy kills,
real dating unlocks at Warm/Betrothed, snapshot reload, and companion switching.
The fixture measures actual simulation frames and uses temporary profiles.

Visible attacks: accepted shots create one traveling bolt and hit flash.
Tests cover travel, flash, expiry, pause freeze, run cleanup and no duplicate hits.

Arena integration covers a complete combat-to-dating-to-combat round trip,
shared run/health/unlocks, sniper damage/death, and blocked spawn selection.
Full local suites: 133 EditMode tests and 28 PlayMode tests passed.
