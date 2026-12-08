using UnityEngine;

namespace Gagan.Summons
{
    public sealed class SummonEnemyTarget : ISummonTarget
    {
        private readonly EnemyHealth health;
        public SummonEnemyTarget(EnemyHealth health) { this.health = health; }
        public string Id => health != null ? health.GetEntityId().ToString() : null;
        public bool IsValid => health != null && health.isActiveAndEnabled && !health.IsDead;
        public Vector2 Position => health != null ? (Vector2)health.transform.position : Vector2.zero;
        public void ReceiveHit() { if (IsValid) health.TakeHit(); }
    }

    // TL2 owns ammo/cooldown/range. EnemyHealth owns hit counting/death/loot.
    // EnemyHealth currently has TakeHit(), not a numerical damage API.
    public sealed class SummonWeaponAdapter : ISummonRunAttackService
    {
        private WeaponBase weapon;
        private readonly System.Func<WeaponBase> factory;
        private float reloadAt = -1f;
        private readonly float reloadSeconds;
        public SummonWeaponAdapter(System.Func<WeaponBase> factory, float reloadSeconds = 1.5f)
        { this.factory = factory; this.reloadSeconds = Mathf.Max(0.01f, reloadSeconds); ResetForRun(); }
        public void ResetForRun() { weapon = factory(); reloadAt = -1f; }
        public bool TryAttack(AttackRequest request, float time)
        {
            var enemy = request.Target as SummonEnemyTarget;
            if (enemy == null || !enemy.IsValid || weapon == null) return false;
            if (Vector2.Distance(request.Origin, enemy.Position) > weapon.Range) return false;
            if (reloadAt >= 0f)
            {
                if (time < reloadAt) return false;
                weapon.Reload(); reloadAt = -1f;
            }
            if (!weapon.HasAmmo) { reloadAt = time + reloadSeconds; return false; }
            if (!enemy.IsValid || !weapon.TryFire(time)) return false;
            enemy.ReceiveHit();
            return true;
        }
    }
}
