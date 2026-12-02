# Nishant Patel oral exam test plan

I use these tests to check my player health rules, stat modifiers, reusable shrimp prefab and demonstration scenes. My current total is **41 tests: 13 original tests, 22 boundary/modifier additions, and 6 shared-health integration tests**. I count individual `[Test]` and `[UnityTest]` cases, rather than the number of assertions inside them.

**Current verification (December 1): 119 passed, 0 failed across the selected team assemblies; 41 are my personal tests (31 health, 10 other).** The six new shared-health tests are in SharedPlayerHealthTests.cs.

**Historical verification (November 28): 35 passed, 0 failed, 0 skipped.** Codex ran both personal test assemblies in Unity 6000.5.10f1 using an isolated copy of my project on November 28, 2026 at 9:31 p.m. Pacific. The run included the saved-scene and prefab tests. The result is saved in `Test_Results_2026-11-28.xml`; this is automated verification, not a claim that I have personally demonstrated the tests in the oral exam.

| My test group | Existing | New | Total |
|---|---:|---:|---:|
| Health rules | 7 | 17 | 24 |
| Saved health demonstration scene | 1 | 0 | 1 |
| Binding and modifier results | 2 | 5 | 7 |
| Shrimp prefab | 2 | 0 | 2 |
| Saved stress-test scene | 1 | 0 | 1 |
| Shared-health integration | 0 | 6 | 6 |
| **Total** | **13** | **28** | **41** |

## What I test

My existing health tests check armour reduction, the protection timer, fully blocked hits, invalid damage and healing amounts, healing limits, death notifications and armour upgrades. My saved health scene test checks that the demonstration uses the team's shared player statistics and forwards a death notification.

My 17 new health tests cover these additional cases:

1. I reject a missing statistics object.
2. I reject a negative protection duration.
3. I reject a NaN protection duration.
4. I reject infinite protection durations.
5. I start a new run using the latest maximum health.
6. I repair a nonpositive maximum health when starting a run.
7. I clear an active protection window when starting a run.
8. I prevent negative armour from increasing damage.
9. I allow consecutive hits when protection is configured as zero.
10. I avoid publishing death when the player survives a hit.
11. I return zero healing when health is already full.
12. I allow healing during protection without cancelling that protection.
13. I end protection after a large valid elapsed time.
14. I ignore nonfinite elapsed times without losing the original protection window.
15. I ensure a death listener sees zero health and a dead state; another hit from that listener cannot trigger another death.
16. I stop notifying a listener after it unsubscribes.
17. I keep two health objects and their statistics independent.

My five new modifier tests check exact results: the base modifier changes 10 to 30; the flat modifier changes 10 to 15; the percentage modifier changes 10 to 12; a percentage applied to zero stays zero; and adding five to 2.5 gives 7.5. The subclass tests call `Apply` through a `StatModifier` variable, so I can demonstrate dynamic binding.

My two existing prefab tests check that the shrimp can be instantiated with its sprite and physics components, and that changing one instance's modifier does not change another instance. My existing stress-scene test checks spawning, movement, measurement and clearing.

## How I read a test

I follow **Arrange, Act, Assert**:

- **Arrange:** I create the object and choose its starting values.
- **Act:** I call the behaviour I want to check.
- **Assert:** I compare the actual result with a specific expected result.

For example, I can start with 100 HP and armour of −3, apply 10 damage, and check that exactly 10 HP was lost and 90 HP remains. This protects the rule that invalid negative armour must not make an attack stronger.

## How I run my tests in Unity

1. I save my files and wait for Unity to finish importing and compiling. I resolve any red Console errors before running tests.
2. I open **Window → General → Test Runner** and select **EditMode**.
3. I find **TL6.Health.Tests** in the test tree. It should contain **25 tests**: 24 health-rule tests and one health-scene test. I select that assembly and click **Run Selected**.
4. I find **TL6_Tests**. It should contain **10 tests**: seven binding/modifier tests, two prefab tests and one stress-scene test. I select it and click **Run Selected**.
5. If the list is crowded, I use the search box to find one of those assembly names, then clear the search before finding the other assembly.
6. I let the scene tests finish entering and leaving Play Mode. I avoid moving objects or pressing Play while they run.
7. I save the result or capture a screenshot showing my test names, passing count and zero failures. I count my two assemblies rather than presenting the whole team's total as mine.

## What I explain in the oral exam

I will choose one preventive regression test and explain the behaviour it protects. For `Death_ClampsHealthAndFiresOnceUntilANewRun`, I can explain why lethal damage must leave zero HP, why one run must publish only one death notification, and why starting a new run permits a later death notification.

Passing these tests demonstrates the specific cases above. It does not prove that my full Champion feature is complete or that enemy damage is integrated into the main game. These are software tests I can explain and demonstrate; they do not automatically award exam marks or guarantee a grade.

## AI assistance record

Codex helped draft the 22 additional tests and this test plan. The actual request and assistance are recorded in my AI interaction log. The tests were checked against my implementation and run in Unity; I still need to study and explain each test I submit. I will record genuine changes I make and the actual test results rather than claiming work or verification I have not performed.
