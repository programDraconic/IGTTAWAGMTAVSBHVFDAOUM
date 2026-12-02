using System;
using UnityEngine;

namespace TL6.PlayerCore
{
    [DisallowMultipleComponent]
    public sealed class PlayerHealthController : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float invulnerabilitySeconds = 0.5f;
        private PlayerHealth health;
        private PlayerStats boundStats;

        public int CurrentHP => GetHealth().CurrentHP;
        public int MaxHP => GetHealth().MaxHP;
        public bool IsDead => GetHealth().IsDead;
        public bool IsInvulnerable => GetHealth().IsInvulnerable;
        public event Action PlayerDied;

        private void Awake()
        {
            GetHealth();
        }

        private void Update()
        {
            // Scaled time keeps the protection timer paused with the game.
            GetHealth().Tick(Time.deltaTime);
        }

        public void Initialise()
        {
            GetHealth().Initialise();
        }

        public int ApplyDamage(int amount)
        {
            return GetHealth().ApplyDamage(amount);
        }

        public int Heal(int amount)
        {
            return GetHealth().Heal(amount);
        }

        private PlayerHealth GetHealth()
        {
            PlayerStats current = PlayerStats.Shared;
            if (health == null || !ReferenceEquals(boundStats, current))
            {
                if (health != null) health.PlayerDied -= ReportDeath;
                boundStats = current;
                // The run may replace the stats object. Keep its saved HP instead of filling it.
                health = new PlayerHealth(current, invulnerabilitySeconds);
                health.PlayerDied += ReportDeath;
            }
            return health;
        }

        private void OnDestroy()
        {
            if (health != null) health.PlayerDied -= ReportDeath;
        }

        private void ReportDeath()
        {
            PlayerDied?.Invoke();
        }
    }
}
