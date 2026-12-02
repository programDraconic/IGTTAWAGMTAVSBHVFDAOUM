using System;

namespace TL6.PlayerCore
{
    // Keep the existing TL6 API while the shared PlayerStats owns the health rules.
    public sealed class PlayerHealth
    {
        private readonly PlayerStats stats;
        private readonly float invulnerabilitySeconds;

        public int CurrentHP => Math.Max(0, stats.Health);
        public int MaxHP => Math.Max(1, stats.MaxHealth);
        public bool IsDead => stats.IsDead;
        public bool IsInvulnerable => stats.IsInvulnerable;
        public event Action PlayerDied
        {
            add { stats.PlayerDied += value; }
            remove { stats.PlayerDied -= value; }
        }

        public PlayerHealth(PlayerStats stats, float invulnerabilitySeconds = 0.5f)
        {
            if (stats == null) throw new ArgumentNullException(nameof(stats));
            if (invulnerabilitySeconds < 0f || float.IsNaN(invulnerabilitySeconds) ||
                float.IsInfinity(invulnerabilitySeconds))
                throw new ArgumentOutOfRangeException(nameof(invulnerabilitySeconds));
            this.stats = stats;
            this.invulnerabilitySeconds = invulnerabilitySeconds;
        }

        public void Initialise()
        {
            stats.InitialiseHealth();
        }

        public void Tick(float deltaTime)
        {
            stats.TickHealth(deltaTime);
        }

        public int ApplyDamage(int amount)
        {
            return stats.ApplyHealthDamage(amount, invulnerabilitySeconds);
        }

        public int Heal(int amount)
        {
            return stats.RestoreHealth(amount);
        }
    }
}
