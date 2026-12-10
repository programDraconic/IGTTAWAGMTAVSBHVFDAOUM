# Nishant Patel AI interaction log

Team 3 — Married to a Vampire Shrimp | TL6 | Updated December 2, 2026

I used Codex to help with implementation, testing, explanations and oral-exam preparation. This is a retrospective record of the exchanges I can currently identify. It is not a complete record of every AI interaction during the semester. The original conversations and Git history provide the supporting evidence.

For the entries below, the tool was **Codex**. The exact underlying model version and generation settings were not recorded. I have not reconstructed or guessed them.

## Shared player health

**Date evidence:** implementation commit `d443f4f`, November 2, 2026. The exact date of the original chat request has not been independently verified.

**My request:** I asked for help working on the health stat so that I could make progress and push code to the team project.

**Assistance used:** I used Codex for implementation assistance, including code drafting for `PlayerHealth.cs`, `PlayerHealthController.cs`, `PlayerHealthDemo.cs`, the health demonstration scene, tests and documentation. The implementation uses the team's existing `PlayerStats.Shared` rather than introducing a separate health store. Its rules cover armour, damage, healing, temporary protection and one death notification per run.

**Verification evidence:** `docs/TL6-Nishant/Player_Health.md` records that 13 selected TL6 tests passed in Unity 6000.5.10f1. This is a historical result recorded with that work; it is not a new test run performed for this log. My saved conversation also contains a Test Runner screenshot and my confirmation that the visible health demo worked.

**Limits:** the health foundation is in the shared repository, but enemy damage and the game-over flow are not established as integrated into the main game. The complete F7 Champion design is not implemented by this health demo.

**My own changes and understanding:** I have not yet identified an independently documented code change that I personally made to this AI suggestion and can substantiate here. I still need to make and explain a genuine edit, verify its effect, and record it before the oral exam. I must be able to explain the code I present; this log does not claim that I already understand every line.

## Oral-exam sheet and class diagrams

**Date:** November 28, 2026.

**My request:** I asked Codex to fill the Student Marking Key professionally in my voice, preserve its existing Word format, and check GitHub, Discord, Canvas and the lecture guidance for evidence. I confirmed that I had no COV reports and no rescue pairing. After Codex found a conflicting date in the original form, I confirmed December 2 at 2:30 p.m. as my oral-exam time.

**Assistance used:** Codex assisted with wording the answer fields in `OralExam_MarkingKey_Student.docx` and replaced the older planned diagrams with diagrams of the current health classes, modifier inheritance and `PlayerDied` event flow. It left the two live-point sections blank as Canvas directed. Codex also wrote conservative banked-point claims; these are claims for Dr. BC to confirm, not awarded grades.

**Verification evidence:** Codex compared the answers with the code, the current GitHub main branch, Canvas lecture grades and six support-log submissions, and relevant project/TL6 and KC/Rinab Discord messages. It checked the supplied Full Instructions and lecture slides as guidance, rendered the Word document and inspected its three pages. My confirmation supports the corrected exam time.

**Limits:** six support-log submissions do not establish six distinct weeks of L1–L3 support. The shrimp prefab is currently documented as a stress-test object. The original source and permission for the reused shrimp artwork still need verification. A completed form does not by itself demonstrate the gameplay-prefab requirement or technical understanding.

**My own changes:** I supplied the factual corrections above. I have not claimed that I personally wrote the generated diagrams or made a documented implementation edit during this form-filling exchange.

## Increase the tests to 35

**Date:** November 28, 2026. **Status:** implemented and verified locally; not yet recorded as pushed to main.

**My request:** “done i need 35 tests minimum before the oral”. I then asked for files I could submit tonight while preparing the explanations tomorrow and Monday.

**Assistance used:** I used Codex for drafting and reviewing `NishantHealthBoundaryTests.cs` (17 tests), `NishantModifierTests.cs` (5 tests) and `Oral_Exam_Test_Plan.md`. Together with my 13 existing cases, these provide 35 tests. The additions cover invalid construction, reset behaviour, armour, healing, protection timing, death observers, independent health instances and exact modifier results. Production gameplay code was not changed for this addition.

**Verification:** Codex reviewed the assertions against my existing implementation and ran my two assemblies in Unity 6000.5.10f1 in an isolated copy of my project. The run finished on November 28 at 9:31 p.m. Pacific: **35 passed, 0 failed, 0 skipped**. `TL6.Health.Tests` passed 25 cases and `TL6_Tests` passed 10. The saved result is `Test_Results_2026-11-28.xml`.

**My own changes and remaining preparation:** I requested the coverage target and supplied the deadline. I have not yet recorded a personal code revision to the AI-drafted tests. Before the oral exam I need to study the tests, explain their expected results, and document a genuine edit if I make one. Passing results do not establish complete F7 gameplay integration. A commit on the team's main branch is still needed before these additions can count as merged project work.

## AI attribution

OpenAI. (2026). Codex [AI coding assistant]. Personal interaction records, November 2026. The underlying model version was not recorded. Codex also helped assemble this retrospective log; its entries were checked against the available conversations, Git history and saved test results.

## Supporting records

- Team repository: https://github.com/programDraconic/IGTTAWAGMTAVSBHVFDAOUM
- Health implementation commit: https://github.com/programDraconic/IGTTAWAGMTAVSBHVFDAOUM/commit/d443f4f
- Health disclosure and historical validation: `docs/TL6-Nishant/Player_Health.md`, especially “Files and validation” and “AI assistance”.
- Health implementation: `Assets/src/TL6-Nishant/PlayerHealth.cs`, `PlayerHealthController.cs` and `PlayerHealthDemo.cs`.
- Health tests: `Assets/tst/TL6-Nishant/HealthTests/PlayerHealthTests.cs` and `PlayerHealthSceneTests.cs`.
- Stress-prefab documentation: `docs/TL6-Nishant/Prefab_Stress_Test.md`.
- Original Codex conversation for these requests, generated outputs and subsequent explanations.

The Champion document contains an unfinished AI-log summary with placeholder fields. This record does not establish the model provenance or personal revisions claimed by that unfinished text. I need to reconcile those placeholders with the actual saved conversations rather than submit them as completed evidence.


## Shared health integration and publication preparation

**Date:** December 1, 2026.

**My request:** I asked for my health work to be integrated and pushed after Adam requested health updates in TL4's shared PlayerStats. I also asked for simple code and short comments I can understand.

**Assistance used:** Codex assisted with implementing the shared damage, armour, healing, protection and death rules in PlayerStats, keeping the existing TL6 health API as a forwarding layer, reconnecting the controller when shared stats change, and routing health pickups through the shared healing rule. Codex also drafted six integration tests. My test file retains only three short study comments, as requested. These changes should not be represented as independently written without assistance.

**Verification:** Codex ran Unity 6000.5.10f1 EditMode tests in an isolated project copy based on the latest team code. The first run had 116 passes and three failures. A health pickup reduced already-over-maximum HP; the remaining failures concerned runtime test setup and scaled-time waiting. After corrections, all 119 selected tests passed, with zero failures. This includes 41 personal TL6 tests: 31 health and 10 other tests. Results are in Test_Results_2026-12-01.xml. No GUI field or teammate XP/card logic was added by this change.

**Remaining understanding and scope:** I still need to study and explain the updated health flow. Pair-programming participants have not been confirmed by this code change, and this work is not evidence that a paired session occurred. Enemy attack delivery and the rest of F7 remain separate. Earlier submitted diagrams describe the earlier implementation and need review against these updated classes.


## Prefab README presentation update

**Date:** December 2, 2026.

**My request:** I asked Codex to use the course Audio Manager prefab README as a structural reference, explain my actual prefab's description, components, features, requirements and setup, and support a demo video.

**Assistance used:** Codex inspected the saved prefab, its movement and stress-test scripts, the existing README and the linked course examples. It revised Prefab_Stress_Test.md, added a standalone Prefab_Stress_Test.html with the actual sprite and a local video selector, and linked them from the prefab folder README. No gameplay C# or scenes were changed for this documentation update.

**Verification and limits:** The browser page was opened and its layout inspected. The component settings and default values were compared with the saved prefab and scripts. No real recording was found or included; choosing a video for local playback does not publish it. Previous test results remain dated December 1; no new Unity test run was claimed for these documentation edits.


## Prefab demonstration recording

**Date:** December 2, 2026.

I supplied a real macOS recording of the Unity stress-test scene. Codex inspected sample frames, preserved the original MOV, made an approximately 18-second silent H.264 MP4 focused on the Game view, and added the clip and poster to the prefab README and browser documentation. The clip shows live spawning and FPS sampling; it ends before the measured stress test finishes. The documentation's October 26 label describes the first recorded prefab version, not the date of this new video.

## Gantt effort estimate

**Date:** December 2, 2026.

I asked Codex to publish the pending updates and estimate the effort for the Gantt. Codex added a separate 10-hour estimate for shared health integration, regression tests and prefab documentation/video, roughly seven hours for integration and tests and three for documentation and video. This is an estimated effort, not a measured time log. The existing five hours for the original stress test and five hours for the health demo were preserved, and the new task's Spent hours field was left blank. The integration, tests and documentation are complete; this does not mark the whole F7 feature complete.

## Health and summon integration check

**Date:** December 8, 2026.

I asked Codex to prepare my part of the assigned integration work with Gagan using simple code. Codex reviewed Gagan's existing combat integration, drafted SummonHealthIntegrationTests.cs in my test folder, added the required test assembly references, and wrote Pair_Programming.md. The test checks that ordinary damage keeps the summon active and that player death clears it and reports death only once. No production gameplay code was changed.

The first compile needed the summon profile's Wyatt.Game reference. After adding it, the new test passed. Codex then ran TL6.Health.Tests, TL6_Tests and Gagan.Tests together in an isolated Unity 6000.5.10f1 project with a separate save location: all 74 tests passed, including 42 personal TL6 tests. The results are in Pair_Integration_Test_Results_2026-12-08.xml.

I confirmed that I have not yet had a live pairing session with Gagan. The notes leave that session pending and do not claim his existing implementation as my work. I still need to review and explain this test with him.

## Phone browser deployment

**Date:** December 9, 2026.

I asked Codex to build and deploy the Unity game for phones and generate a scan-to-play QR code. Codex drafted PhoneInput.cs, the browser touch controls, the WebGL build helper, and the small input changes in the existing movement, aim and pistol scripts. After I requested the original Unity appearance, Codex removed the extra web heading, toolbar and instructions and used Unity's standard loading logo and progress bar.

Unity 6000.5.10f1 completed the WebGL build. Codex checked the built game in Brave, including moving and shooting through the on-screen sticks and opening Pause at an 844 by 390 browser size. The QR was decoded with the Mac's barcode reader to verify its address. Physical phone testing has not yet been confirmed. The editable source stays in the team repository; the playable build is hosted from my vampire-shrimp-play repository because I do not have administrator permission to enable Pages on the team repository.

I then requested a game-name address and asked about the Jump button and phone rotation. Codex made Jump appear only during the side-scrolling RunGun stage, added a first-tap fullscreen and landscape request for supported Android browsers, and published a public game-name page using the same Unity assets. The original GitHub page remains a backup. The renamed page's menu and tutorial were checked in Brave; automatic rotation has not yet been confirmed on a physical device.

## Demo poster and speaking materials

**Dates:** December 9-10, 2026.

I asked Codex to make a game poster, revise it using examples, include our player and enemies, add real gameplay screenshots and the playable QR, and prepare a short presentation with a practice script. Codex used the built-in image generation tool for promotional artwork based on our game assets. The actual tutorial screenshots, QR and typeset details were placed separately. The final poster is an illustration with real gameplay insets, not a claim that the illustrated scene is a gameplay screenshot.

Codex drafted six slides, native presenter notes, an offline slide PDF and a side-by-side speech practice PDF. The online slide editor failed, so the deliverable is a local editable PowerPoint. The saved slides, notes and practice pages were inspected, and the final poster and slide QR codes decoded to the game address. These materials support the demo and do not establish a course requirement to give a formal presentation.

## Summon-health test repair

**Date:** December 10, 2026.

I asked Codex to investigate the failing summon-health integration test and publish the finished work. Codex reproduced the failure in an isolated Unity project. The combat scene had an unused Combat encounter object with no player or authored enemies, left over from the older fixed-enemy arena. The current scene uses PoolEnemySpawner. Codex removed the unused object and changed the test to load RuntimeEnvironment explicitly, rather than relying on the old arena's startup code. The damage, summon lifetime and single death-event assertions were kept. The selected test passed after these changes; the XML is saved as Summon_Health_Test_Results_2026-12-10.xml. Broader regression results are recorded separately.

I requested 9 hours for deployment and related demo preparation in my existing Gantt task, rather than a new section. This is the effort figure I supplied. After I provided the signed-in workbook link, Codex updated existing Gantt row 102 to Phone deployment & demo preparation, kept its original 9-hour estimate, entered 9 spent hours, and marked the completed work at 100% in week 15. The variance formula remained intact and displayed 0.0. The TL6 spent-hours total recalculated from 25.5 to 34.5. No rows or sections were added. The saved workbook and completion bar were checked, and Nishant_Gantt_2026-12-10.jpg records the resulting view.

## December 10, 2026 — Direct game QR

At my request, Codex replaced the current poster and slide QR with the existing GitHub-hosted game address and refreshed the copies. The artwork and gameplay stayed the same. The updated poster and slide QR were decoded to verify the destination. The previous hosted page was kept available for older printed QR codes.
