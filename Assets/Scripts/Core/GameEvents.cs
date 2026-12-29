using System;

namespace SkylineEscape
{
    public enum GameState { Boot, Menu, Running, Paused, GameOver, LevelComplete }

    public enum PowerUpType { CoinMagnet, Shield, SpeedBoost, DoubleCoins, Hoverboard, ScoreMultiplier }

    /// <summary>Static event bus. Gameplay, UI, audio and VFX talk through this instead of direct references.</summary>
    public static class GameEvents
    {
        public static event Action<GameState> StateChanged;
        public static event Action<int> CoinsCollected;        // amount added this pickup
        public static event Action<int> GemsCollected;
        public static event Action<int> ScoreChanged;
        public static event Action<float> DistanceChanged;
        public static event Action PlayerJumped;
        public static event Action PlayerSlid;
        public static event Action PlayerChangedLane;
        public static event Action PlayerCrashed;
        public static event Action ShieldBroken;
        public static event Action<PowerUpType, float> PowerUpStarted;   // type, duration
        public static event Action<PowerUpType> PowerUpEnded;

        public static void RaiseState(GameState s) => StateChanged?.Invoke(s);
        public static void RaiseCoins(int n) => CoinsCollected?.Invoke(n);
        public static void RaiseGems(int n) => GemsCollected?.Invoke(n);
        public static void RaiseScore(int n) => ScoreChanged?.Invoke(n);
        public static void RaiseDistance(float d) => DistanceChanged?.Invoke(d);
        public static void RaiseJump() => PlayerJumped?.Invoke();
        public static void RaiseSlide() => PlayerSlid?.Invoke();
        public static void RaiseLane() => PlayerChangedLane?.Invoke();
        public static void RaiseCrash() => PlayerCrashed?.Invoke();
        public static void RaiseShieldBroken() => ShieldBroken?.Invoke();
        public static void RaisePowerUpStart(PowerUpType t, float d) => PowerUpStarted?.Invoke(t, d);
        public static void RaisePowerUpEnd(PowerUpType t) => PowerUpEnded?.Invoke(t);
    }
}
