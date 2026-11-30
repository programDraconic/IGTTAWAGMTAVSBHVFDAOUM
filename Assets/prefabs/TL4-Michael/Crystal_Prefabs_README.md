# Crystal Pickup Prefabs

Two collectible crystal prefabs for the roguelike. Each one gives the player crystals and XP when collected. XP feeds `PlayerStats.GainXP`, which drives leveling and the upgrade-card draft.

| | `Crystal.prefab` | `Crystal_1.prefab` |
|---|---|---|
| GameObject name | `Crystal` | `Crystal 1` |
| Crystal value | 1 | 1 |
| **XP value** | **25** | **50** |

Everything else is identical, so `Crystal 1` is the higher-XP variant with different art. Both are configured through the `CrystalPickup` component.

---

## How collection works

Two paths lead to the same `CrystalPickup.Collect(player)` call. The `collected` flag guarantees a crystal pays out once.

1. **Magnet (primary).** `CrystalMagnet` on the player runs `Physics2D.OverlapCircleAll` every `FixedUpdate`. Any crystal within `magnetRadius` (default 4) is pulled toward the player at `pullSpeed` (default 9) through `Rigidbody2D.MovePosition`. Inside `pickupDistance` (default 0.35) it is collected.
2. **Touch (fallback).** The crystal's trigger collider fires `OnTriggerEnter2D` when it overlaps the player's collider. Because the trigger radius (about 0.51) is larger than `pickupDistance`, a crystal can be collected by overlap just before the magnet finishes pulling it in.

On collection, `CrystalPickup`:
- adds `crystalValue` to `PlayerCrystals`
- adds `xpValue` to `PlayerStats.Shared` (this may queue level-ups and card choices)
- destroys the crystal GameObject

---

## Setup

### Player prefab (required)

Add `CrystalMagnet` to the player. It requires `PlayerCrystals`, and Unity adds that automatically. For the touch fallback, the player also needs a `Collider2D`.

### Enemies

Use either option on `EnemyHealth`:

- **Drop table (recommended).** Create a table with *Assets > Create > Roguelike > Crystal Drop Table*. Add one entry per prefab and drag a prefab into **Crystal Prefab**. Set `Weight`, `Min Count`, and `Max Count` on every entry. A new entry may default to 0 for these, which means nothing drops. When a table is assigned, `crystalPrefab` is ignored.
- **Single prefab.** Drag a crystal prefab into the `Crystal Prefab` field. It drops one crystal at the enemy's position.

Example table, mostly common crystals with an occasional rare one:

| Entry | Weight | Min | Max |
|---|---|---|---|
| `Crystal` | 8 | 1 | 3 |
| `Crystal 1` | 2 | 1 | 1 |

`Drop Chance` is the probability that anything drops at all. Set it to `1` for guaranteed drops.

---

## Tuning

Change values on the prefab, not in code.

- **XP per crystal:** `XP Value` on `CrystalPickup`.
- **Crystal currency:** `Crystal Value` on `CrystalPickup`.
- **Pickup feel:** `Magnet Radius`, `Pull Speed`, and `Pickup Distance` on `CrystalMagnet`.
- **Touch size:** the collider radius. It is scaled by the transform, so world radius = `10.24 × 0.05`.

XP reference: level 1 needs 100 XP, and each later level needs 50 more (`100 + (Level - 1) * 50`). One 25-XP crystal is a quarter of the first level, and one 50-XP crystal is half.

---

## Adding another crystal type

1. Duplicate a prefab in the Project window. This duplicates the `CrystalPickup` component too.
2. Change the sprite, `Crystal Value`, and `XP Value`.
3. Add it to a `CrystalDropTable` entry.

No code changes are needed.

---

## Troubleshooting

| Symptom | Check |
|---|---|
| Crystals drop but never get collected | Player needs `CrystalMagnet` and `PlayerCrystals`. |
| Magnet ignores crystals | The crystal's layer must be in `CrystalMagnet > Crystal Layers` (default: Everything). |
| Nothing drops | Check the drop table's weights and min/max counts, and that `Drop Chance` is above 0. |
| Crystals invisible | Raise the SpriteRenderer sorting order or check the sprite reference. |
| Crystals vanish instantly | The player is inside the magnet radius, so they're collected immediately. Test from far away. |
| Collection stops during level-up | Intentional. The magnet skips work while `Time.timeScale == 0`. |

---

## Notes

- `Crystal.prefab` uses Windows (CRLF) line endings and `Crystal_1.prefab` uses Unix (LF). This is harmless, but it may show as a change in version control.
