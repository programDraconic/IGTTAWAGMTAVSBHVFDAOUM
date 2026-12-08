# Projectile Prefab

## Purpose
This prefab is the projectile fired by the player's weapon. The weapon
controller creates it at the muzzle and launches it toward the aim direction.

## Components
- `Rigidbody2D` — required by the `Projectile` script.
- `Collider2D` — set to -Is Trigger- so `OnTriggerEnter2D()` detects impacts.
- `Projectile` — controls launch, collision handling, and lifetime.
- `SpriteRenderer` — displays the projectile, if the visual is on this prefab.

## Behavior
When `Launch()` is called, the projectile records its owner, removes gravity,
sets its velocity and rotation, and starts its lifetime timer.

On contact, it ignores its owner and crystal pickups. On its first other
collision, it calls `EnemyHealth.TakeHit()` if an enemy is found, stops, and
destroys itself.

## Use in the level
The projectile is created at runtime by `PistolInput.ShootProjectile()` when the
player fires. It appears at the muzzle and travels in the aim direction. To
show the player how it works, use it in a safe encounter where they can fire
toward a visible target.

## Testing
Enter Play mode and fire the weapon. Confirm that the projectile appears at the
muzzle, travels in the aim direction, passes through crystal pickups, and
disappears after an impact or when its lifetime expires.

## Asset source
Projectile visual source: Hayden Grizzle