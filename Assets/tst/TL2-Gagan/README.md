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

Regressions caught while developing this feature: reused File.Replace backup
paths could fail during repeated saves on Windows; the demo Stop button could
accidentally reactivate the summon through production fallback logic. See the
feature's VERIFICATION.md for observed results and remaining release checks.
