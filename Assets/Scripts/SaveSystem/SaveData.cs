using System;
using System.Collections.Generic;

namespace SkylineEscape
{
    [Serializable]
    public class LevelResult
    {
        public int level;
        public int stars;
        public int bestScore;
    }

    [Serializable]
    public class SaveData
    {
        public const int CurrentVersion = 1;

        public int version = CurrentVersion;
        public int coins;
        public int gems;
        public int highestUnlockedLevel = 1;
        public int selectedCharacter;
        public List<LevelResult> levelResults = new List<LevelResult>();
        public List<string> unlockedCharacters = new List<string> { "runner_default" };
        public List<string> ownedOutfits = new List<string>();
        public List<string> powerUpInventory = new List<string>();
        public List<string> achievementsDone = new List<string>();
        public long lastDailyRewardUtcTicks;
        public int dailyRewardStreak;
        public float musicVolume = 0.8f;
        public float sfxVolume = 1f;
        public bool vibration = true;

        /// <summary>Clamps and repairs values so a corrupt or hand-edited file can't break the game.</summary>
        public void Validate()
        {
            coins = Math.Max(0, coins);
            gems = Math.Max(0, gems);
            highestUnlockedLevel = Math.Max(1, highestUnlockedLevel);
            selectedCharacter = Math.Max(0, selectedCharacter);
            musicVolume = Math.Clamp(musicVolume, 0f, 1f);
            sfxVolume = Math.Clamp(sfxVolume, 0f, 1f);
            levelResults ??= new List<LevelResult>();
            unlockedCharacters ??= new List<string>();
            if (unlockedCharacters.Count == 0) unlockedCharacters.Add("runner_default");
            ownedOutfits ??= new List<string>();
            powerUpInventory ??= new List<string>();
            achievementsDone ??= new List<string>();
        }

        public LevelResult GetResult(int level)
        {
            foreach (var r in levelResults) if (r.level == level) return r;
            return null;
        }
    }
}
