# SuitorCard Prefab

**Path:** `Assets/prefabs/TL5-Wyatt/Resources/SuitorCard.prefab`
**Owner:** TL5 — Wyatt
**Feature:** Dating System & Relationship Metagame

## What it is
`SuitorCard` is the interactive card the player meets in the dating hub (scene
`S3-S7-Dating`) between combat runs. It is the gameplay element the player
directly engages with to woo a suitor: it shows who they are talking to and
turns the player's button presses into gifts and conversation.

It is the one prefab the dating feature instantiates at runtime, so every
suitor the player meets is this same prefab, re-bound to different data.

## Components
- **`SuitorView` (MonoBehaviour).** The only script on the prefab. It holds a
  reference to one `Suitor` and the `DatingController`, draws the card
  (portrait, name, relationship stage, affection, and the gift / converse /
  advance buttons) through `OnGUI`, and routes each button back to the
  controller.

## How it is used at runtime
1. `DatingSceneController.Start()` loads this prefab from `Resources`
   (`Resources.Load<GameObject>("SuitorCard")`) and instantiates exactly one
   copy.
2. It calls `SuitorView.Bind(suitor, index, controller)` to point the card at
   the current suitor.
3. **Prev / Next** re-bind the same card to a different suitor, so one prefab
   instance serves all four. Nothing is destroyed or re-instantiated when the
   player flips between suitors.
4. The portrait is loaded by the suitor's `Id` from
   `Resources/Portraits/<id>.png`, and swaps to a mood variant
   (`<id>_<Mood>.png`) when one exists.

## How to add a new suitor
You do **not** edit this prefab. Add a new `Suitor` subclass and register it in
`DatingController.EnterDatingPhase()`, then drop a
`Resources/Portraits/<newid>.png`. The card picks it up automatically.

## Why it is documented here (meta)
- *What question is this answering?* "How does a teammate reuse or extend the
  dating card without reading all of `SuitorView`?"
- *Who is asking?* Another developer on the team wiring the dating hub, or
  future-me adding a fifth suitor.
- *What else might they need?* That the card is **instantiated from `Resources`
  at runtime**, not placed in the scene by hand — so searching the scene for it
  finds nothing; it appears only in Play Mode.
