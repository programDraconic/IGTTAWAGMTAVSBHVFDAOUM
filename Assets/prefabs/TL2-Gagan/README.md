# GaganOrbitingSummon

For the new four-behavior system, choose **Gagan > Open Complete Summon Demo**.
Its SummonGameController instantiates this prefab as a view, disables the old
orbit-only driver on that instance, and drives it through SummonFacade instead.
See `Assets/src/TL2-Gagan/SUMMON_SETUP.md` for integration and persistence details.
The orbit-only setup below remains valid for the original small demo.

## Purpose and current scope

A visible companion that circles a player's position. This prefab demonstrates
orbit movement and dynamic binding. It does not yet attack, deal damage, unlock,
or connect to the main game's run and save systems.

## Contents

- Transform and circle Sprite Renderer.
- GaganOrbitController: creates an OrbitingSummon, activates it through a Summon
  reference, calls UpdateBehavior each frame, and applies the calculated position.
- The controller deactivates its model when its GameObject is destroyed.

## Place and configure

1. Drag GaganOrbitingSummon.prefab into a 2D scene with a camera and player.
2. On that scene instance, drag the player's Transform into **Player**. A prefab
   asset cannot store a reference to a player in a scene, so this field is empty
   on the asset by design. Without a player, the summon stays still.
3. Set **Radius** (world units; default 2) and **Degrees Per Second** (default 90).
   Positive speed rotates counterclockwise; negative speed reverses direction.
   Radius 0 places it at the player's position. Configure these before Play;
   the model copies them in Awake.
4. Use scale (0.4, 0.4, 1) for the small companion seen in the demo. Keep it at
   a visible Z position within the camera view. No collider or Rigidbody2D is
   required for the current movement demonstration.

## Demo and verification

Open Assets/src/TL2-Gagan/TL2-Gagan-Demo.unity. Its summon instance references
GaganDemoPlayer and uses radius 2 and speed 90.

- Enter Play Mode: the circle should complete an orbit in about four seconds.
- Move GaganDemoPlayer using its Transform while playing: the orbit center should
  follow it. This scene does not provide keyboard player movement.
- Pause: movement should stop; resume: movement should continue.
- On a fresh instance, leave Player empty: it should remain still without a
  missing-reference exception.
- Run Gagan's EditMode binding tests as an additional check of subclass dispatch.
  Those tests alone do not verify the visual prefab setup or orbit geometry.

If it does not move, check the Player assignment, enabled controller, nonzero
speed, and whether the editor is paused. If invisible, check the camera, sprite
color, scale, and Z position.

## Teaching the player without text

The existing demo shows the circle orbiting a square in an uncluttered camera
view. It illustrates the spatial relationship, but is not yet a playable
tutorial or proof of combat behavior.

For a playable introduction, start the companion beside a clearly distinct
player in a safe open area with enough room for the entire orbit. Let the player
move before introducing enemies so they see the circle remain centered on them.
Once attacking is implemented, introduce one isolated enemy in its attack range
and show clear hit feedback. That later placement should teach combat through
visible cause and effect; it is a proposal, not a completed part of this demo.
