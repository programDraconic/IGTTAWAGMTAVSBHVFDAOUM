# Companion artwork

Four original AI-generated PNG sprites, made with the built-in image generator
on November 29, 2026. These are static illustrations, not animation sheets.

| Resource filename | Design / generation prompt subject |
| --- | --- |
| orbiting.png | Friendly aqua baby shrimp, gold eyes, short readable antennae. |
| hunting.png | Determined coral-orange crab, strong claws and turquoise eyes. |
| totem.png | Ivory shell shrine, pink coral arms, teal pearl and stone base. |
| revenge.png | Spectral lavender shrimp, icy cyan markings, magenta eyes and tiny fangs. |

All four prompts requested one complete centered creature/object, chunky crisp
pixel art with dark plum outlines, a limited palette, readable small silhouettes,
a genuine transparent background, and no text, scenery or additional characters.
The source PNG alpha is retained; import downsizes to 256px, uses Point filtering,
disables mipmaps and texture compression, and imports a single Sprite.

SummonGameController loads `GaganSummons/<id>` from Resources so the art also
works for automatically installed controllers in teammate scenes. Each sprite is
rendered without a color tint and normalized to 0.85 world units on its longest
axis. The existing circle sprite remains a fallback if a resource is missing.
The old binding-demo prefab remains available; the complete demo uses these
resources automatically without requiring scene references to be reassigned.

Runtime checks select all four companions, verify distinct resource sprites,
white renderer color and consistent world size. No attack, saving or unlock
rules were changed for the artwork. AI assistance must remain disclosed with
the project's interaction record; no third-party asset license is asserted.

Verified November 29: 49 tests passed before the team scene-flow update; after
merging that update and adapting the integration test to explicit StartRun, all
95 tests passed. All four sprites were also observed in the open Unity demo.
