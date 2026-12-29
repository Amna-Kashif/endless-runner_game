using System.Collections.Generic;
using UnityEngine;

namespace SkylineEscape
{
    /// <summary>
    /// Runs all timed power-ups. Each activation applies its effect through GameManager/PlayerController,
    /// raises events for UI/audio/VFX, and reverts when the timer ends.
    /// Shield is charge-based (one hit); the rest are time-based.
    /// </summary>
    public class PowerUpManager : MonoBehaviour
    {
        public static PowerUpManager Instance { get; private set; }

        [System.Serializable]
        public class Config
        {
            public PowerUpType type;
            public float duration = 8f;
            public float cooldown = 0f;     // seconds before it can be picked up again
        }

        [SerializeField] PlayerController player;
        public float magnetRadius = 9f;
        [SerializeField] float speedBoostFactor = 1.6f;
        [SerializeField] int scoreMultiplier = 2;
        [SerializeField] List<Config> configs = new List<Config>
        {
            new Config { type = PowerUpType.CoinMagnet },
            new Config { type = PowerUpType.Shield, duration = 20f },
            new Config { type = PowerUpType.SpeedBoost, duration = 5f, cooldown = 3f },
            new Config { type = PowerUpType.DoubleCoins, duration = 10f },
            new Config { type = PowerUpType.Hoverboard, duration = 6f, cooldown = 5f },
            new Config { type = PowerUpType.ScoreMultiplier, duration = 10f },
        };

        readonly Dictionary<PowerUpType, float> remaining = new Dictionary<PowerUpType, float>();
        readonly Dictionary<PowerUpType, float> readyAt = new Dictionary<PowerUpType, float>();
        readonly List<PowerUpType> scratch = new List<PowerUpType>();

        void Awake() => Instance = this;

        public bool IsActive(PowerUpType t) => remaining.ContainsKey(t);
        public float Remaining(PowerUpType t) => remaining.TryGetValue(t, out var r) ? r : 0f;

        Config Get(PowerUpType t) => configs.Find(c => c.type == t);

        public bool Activate(PowerUpType t)
        {
            var cfg = Get(t);
            if (cfg == null) return false;
            if (readyAt.TryGetValue(t, out var ready) && Time.time < ready) return false;

            bool refresh = IsActive(t);
            remaining[t] = cfg.duration;
            if (!refresh) Apply(t, true);
            GameEvents.RaisePowerUpStart(t, cfg.duration);
            return true;
        }

        /// <summary>Called by the player on collision. Returns true if a shield absorbed the hit.</summary>
        public bool ConsumeShield()
        {
            if (!IsActive(PowerUpType.Shield)) return false;
            End(PowerUpType.Shield);
            return true;
        }

        void Update()
        {
            if (remaining.Count == 0) return;
            scratch.Clear();
            scratch.AddRange(remaining.Keys);
            foreach (var t in scratch)
            {
                remaining[t] -= Time.deltaTime;
                if (remaining[t] <= 0f) End(t);
            }
        }

        void End(PowerUpType t)
        {
            remaining.Remove(t);
            Apply(t, false);
            var cfg = Get(t);
            if (cfg != null && cfg.cooldown > 0f) readyAt[t] = Time.time + cfg.cooldown;
            GameEvents.RaisePowerUpEnd(t);
        }

        void Apply(PowerUpType t, bool on)
        {
            var gm = GameManager.Instance;
            switch (t)
            {
                case PowerUpType.SpeedBoost:
                    gm.SpeedMultiplier = on ? speedBoostFactor : 1f;
                    if (player) player.Invulnerable = on;   // boost is safe, like the genre standard
                    break;
                case PowerUpType.DoubleCoins: gm.CoinMultiplier = on ? 2 : 1; break;
                case PowerUpType.ScoreMultiplier: gm.ScoreMultiplier = on ? scoreMultiplier : 1; break;
                case PowerUpType.Hoverboard: if (player) player.Invulnerable = on; break;
                // CoinMagnet: read by Coin.Update. Shield: read by PlayerController.Hit.
            }
        }
    }
}
