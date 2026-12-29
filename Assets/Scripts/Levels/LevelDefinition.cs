using System;
using UnityEngine;

namespace SkylineEscape
{
    public enum ObjectiveType { Distance, Coins, Time }

    /// <summary>One level, loaded from Resources/Data/levels.json. No per-level scenes.</summary>
    [Serializable]
    public class LevelDefinition
    {
        public int id;
        public int world;               // 0-4 index into WorldTheme list
        public string name;
        public string objective;        // "Distance" | "Coins" | "Time"
        public float target;            // metres, coins, or seconds survived
        public float baseSpeed;
        public float maxSpeed;
        public float acceleration;      // m/s gained per second
        public float obstacleDensity;   // 0..1 chance a row spawns obstacles
        public float coinDensity;       // 0..1
        public float movingChance;      // 0..1 of obstacles that move
        public int[] starScores;        // 3 score thresholds

        public ObjectiveType Objective =>
            Enum.TryParse(objective, true, out ObjectiveType t) ? t : ObjectiveType.Distance;
    }

    [Serializable]
    public class LevelList { public LevelDefinition[] levels; }

    public static class LevelDatabase
    {
        static LevelDefinition[] cache;

        public static LevelDefinition[] All
        {
            get
            {
                if (cache != null) return cache;
                var ta = Resources.Load<TextAsset>("Data/levels");
                cache = ta ? JsonUtility.FromJson<LevelList>(ta.text).levels : new LevelDefinition[0];
                return cache;
            }
        }

        public static LevelDefinition Get(int id)
        {
            foreach (var l in All) if (l.id == id) return l;
            return All.Length > 0 ? All[0] : null;
        }
    }
}
