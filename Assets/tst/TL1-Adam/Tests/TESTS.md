# TL1 Test Documentation: Run State & Flow (Diagram 0, process 1.0)

48 NUnit EditMode tests in the `Adam_Tests` assembly (`Assets/tst/TL1-Adam/Tests/`).
All of them test plain C# classes (no scene, no MonoBehaviour), so they run in milliseconds and in CI.

| File | Class under test | Tests |
|---|---|---|
| `BindingTests.cs` | `RunState` hierarchy (static vs dynamic binding) | 2 |
| `RunSessionTests.cs` | `RunSession` + the state pattern | 15 |
| `StageSequencerTests.cs` | `StageSequencer` (stage order, failure rules, difficulty, snapshots) | 20 |
| `RunDataTests.cs` | `RunData` data bag | 6 |
| `RunSaveStoreTests.cs` | `RunSaveStore` + resume from a save | 5 |

`TestHelpers.cs` holds the shared builders (`PlayingSession()`, `StandardFlow()`, `NewSequencer()`, `Advance()`) and a `CountingFeature` fake that counts how often it is ticked.

**How to run:** Window > General > Test Runner > EditMode > Run All. CI runs the same suite via GitHub Actions.

**Standard flow indices** (used by the sequencer tests):
0 Tutorial, 1 Hub, 2 RunGun, 3 Combat1, 4 Date1, 5 Combat2, 6 Date2, 7 Combat3, 8 Date3, 9 Combat4, 10 Date4, 11 Combat5, 12 Date5 (mother-in-law), 13 Verdict (Win).

---

## Featured test: (the one I would argue would catch a bug)

**`RunSessionTests.Features_TickOnlyWhilePlaying`**

*Bug class it guards:* "I paused, but the enemies and weapons kept moving." This is the most visible way a pause system can fail.

*What it does:*
1. Starts a session in `PlayingState` and registers a `CountingFeature` (a fake enemy or weapon).
2. Ticks once. Asserts the feature ticked once.
3. Requests a pause, then ticks three more times. Asserts the feature is **still** at 1 tick (frozen).
4. Resumes and ticks once. Asserts the feature is now at 2 ticks (running again).

*Why it beats a state-only check:* a test that only asserts "the state is `PausedState`" would still pass if `PausedState.Tick` wrongly dispatched features. This test checks the behaviour the player sees, in all three phases (running, frozen, running again). It would fail if any of these were broken:
- `PausedState.Tick` ticked features.
- `PlayingState.Tick` stopped dispatching features.
- Resume did not return to `PlayingState`.

It also exercises dynamic binding: `RunSession` calls `Tick` on a `RunState` variable, and which behaviour runs depends on the actual object.

*Honest status:* no test has caught a real bug in this project yet, so the "later caught a bug" answer is N/A.

---

## BindingTests (2)
Static vs dynamic binding on the `RunState` hierarchy, using `Tick` as the virtual function.
*(Descriptions written from the design; check against your own file.)*

| Test | What it checks |
|---|---|
| `BaseRef_ToBase_NoBindingChange` | Happy test. A `RunState` reference pointing to a `BaseOnlyState` (no overrides) runs the base `Tick`. The text differs from what `PlayingState` returns, so the two results are not equal. |
| `BaseRef_ToSubclass_UsesOverride` | A `RunState` reference pointing to a `PlayingState` runs the overridden `Tick` (dynamic binding), not the base version. |

## RunSessionTests (15)
The state machine: Ready, Playing, Paused, LevelUpPaused.

| Test | What it checks |
|---|---|
| `StartRun_EntersReadyAndActivatesRun` | Starting a run with a 3-second countdown puts the session in `ReadyState` and marks the run active. |
| `StartRun_WhileAlreadyActive_ReturnsFalse` | A second `StartRun` during an active run is refused. |
| `StartRun_ResetsDataContainers` | Starting a run wipes the data bag back to defaults (XP set to 50 beforehand is 0 afterwards). |
| `Countdown_MovesToPlayingWhenItReachesZero` | With a 3-second countdown, two 1-second ticks leave the session in `ReadyState`. The third moves it to `PlayingState`. |
| `Pause_FromPlaying_EntersPausedState` | A player pause request from `PlayingState` succeeds, moves to `PausedState` and records `PauseReason.Player`. |
| `Pause_ForLevelUp_EntersLevelUpPausedState` | A `LevelUp` pause goes to `LevelUpPausedState` instead. |
| `Pause_ForShop_EntersPausedStateWithShopReason` | A `Shop` pause uses `PausedState` and records `PauseReason.Shop`. |
| `Pause_DuringCountdown_IsRejected` | Pausing during the 3-2-1 is refused. The state stays `ReadyState` and no pause reason is stored. |
| `Resume_ReturnsToPlayingAndClearsPauseReason` | Resume goes back to `PlayingState` and clears the stored reason. |
| `Resume_WhenNotPaused_ReturnsFalse` | Resume does nothing (returns false) when the game isn't paused. |
| `Features_TickOnlyWhilePlaying` | **Featured.** Registered features tick while playing, freeze while paused, and tick again after resume. |
| `Playing_AdvancesTimeAndRampsDifficulty` | Two 2-second ticks give 4 s of run time and stage time. With base difficulty 1 and +0.5 per second, the scalar is 3. |
| `BeginStage_ResetsStageClockButKeepsRunTime` | Starting a new stage zeroes the stage clock, keeps total run time (3 s) and stays in `PlayingState`. |
| `BeginStage_WithCountdown_EntersReady` | A stage started with the countdown flag goes back to `ReadyState`. |
| `EndRun_DeactivatesRunAndReportsResult` | Ending the run returns the reason (`Victory`) and duration (2 s), marks the run inactive, and leaves the state running so end screens still animate. |

## StageSequencerTests (20)
The flow of the run: which stage comes next, what failure does, and what difficulty does.

| Test | What it checks |
|---|---|
| `Begin_StartsAtTheTutorial` | A new flow starts at index 0, type Tutorial, result `InProgress`. |
| `Success_AdvancesThroughTheFlow` (5 cases) | Completing N stages successfully lands on the right stage type: 1 Hub, 2 RunGun, 3 Combat, 4 Dating, 13 Win. |
| `BeginAt_JumpsToTheRequestedStep` | `BeginAt(Easy, 7)` starts on `Combat3` at index 7 (used by dev shortcuts). |
| `Failure_InCombat_EndsTheRun` | Failing a combat stage sets the result to `Lost` and moves to the Loss step. |
| `Failure_InTutorial_RetriesAndRestoresStartState` | Failing the tutorial stays on the tutorial, keeps the run `InProgress` and restores the stage-start snapshot (75 XP earned in the failed attempt is back to 0). |
| `Failure_InAnEarlyDate_IsCountedAndTheRunContinues` | Failing Date 1 increments `datesFailed` and moves on to Combat 2. The run is not lost. |
| `Success_InADate_IsCounted` | Passing Date 1 increments `datesPassed`. |
| `Failure_OnTheMotherInLaw_EndsTheRun` | Failing Date 5 (the mother-in-law) loses the run and moves to Loss. |
| `FailingTwoEarlyDates_StillAllowsAWin` | Fail Date 1, pass Date 2, fail Date 3, then pass the rest including Date 5. The result is `Won` with 2 failed and 3 passed. |
| `CompletingTheWinStep_EndsTheFlow` | Completing the Verdict step returns null (no next stage). |
| `CompletingTheLossStep_EndsTheFlow` | Completing the Loss step returns null. |
| `SpawnPool_FollowsDifficulty` (3 cases) | Easy gives a spawn pool of 50, Medium 200, Hard 350. |
| `SpawnPool_IsScaledByTheStepMultiplier` | A step with a 2x multiplier on Easy gives 100. |
| `StartSnapshot_IgnoresWhatHappensDuringTheStage` | The snapshot taken at stage start holds 120 XP. The 500 XP earned mid-stage is not in it, so resuming gives 120 at the right stage. This is the anti save-scumming rule. |

## RunDataTests (6)
The data bag that carries player stats and run progress between scenes.

| Test | What it checks |
|---|---|
| `Get_CreatesDefaults` | The first `Get<PlayerStatsData>()` creates it with default max health and 0 XP. |
| `Get_ReturnsTheSameInstanceEachTime` | Repeated `Get` calls return the same object, so every script sees the same data. |
| `ResetForNewRun_RestoresDefaults` | Reset puts XP and defense back to defaults on the same object. |
| `Json_RoundTripPreservesValues` | Saving to JSON and loading into a new bag keeps XP 42 and defense 3. |
| `LoadJson_OverwritesExistingContainersInPlace` | Loading JSON updates the existing container instead of replacing it, so scripts holding a reference see the new values. |
| `LoadJson_ResetsContainersMissingFromTheSnapshot` | A container that isn't in the snapshot is reset to defaults (2 dates passed becomes 0). It never keeps stale data. |

## RunSaveStoreTests (5)
Disk persistence. Each test uses a unique temp file that is deleted afterwards.

| Test | What it checks |
|---|---|
| `SaveThenLoad_ReturnsTheSameSnapshot` | Whatever is saved comes back unchanged. |
| `TryLoad_WithNoFile_ReturnsFalse` | A missing file reports false and a null result (the Continue button stays disabled). |
| `TryLoad_WithACorruptFile_ReturnsFalse` | Garbage in the file reports false instead of throwing. |
| `Delete_RemovesTheSave` | After `Delete`, `Exists` is false (done on win or loss). |
| `SavedStageStart_ResumesTheSameStage` | Advance to stage 4 on Hard, save, load into fresh objects, resume. The index is 4 and the difficulty is Hard. |

---

## Notes for the oral exam
- The `Adam_Tests` suite is 48 tests. The Test Runner root also shows other teams' tests (127 in total).
- Tests that use `TestHelpers.PlayingSession()` rely on dynamic binding: the helper ticks once and `ReadyState.Tick` must run to reach `PlayingState`. With `virtual`/`override` removed from `Tick`, the countdown never finishes, so many session tests go red.