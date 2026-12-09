using System;
using UnityEngine;

namespace AetherRift
{
    /// <summary>Single-hero level progression, capped at the agreed level 20.</summary>
    public sealed class AetherHeroProgression : MonoBehaviour
    {
        [SerializeField, Range(1, AetherGameConfig.MaxHeroLevel)] private int level = 1;
        [SerializeField, Min(0)] private int experience;
        public event Action<int> LevelChanged;
        public int Level => level;
        public int Experience => experience;
        public int ExperienceToNext => level >= AetherGameConfig.MaxHeroLevel ? 0 : ExperienceRequired(level);

        public void AddExperience(int amount)
        {
            if (amount <= 0 || level >= AetherGameConfig.MaxHeroLevel) return;
            experience += amount;
            while (level < AetherGameConfig.MaxHeroLevel && experience >= ExperienceRequired(level))
            {
                experience -= ExperienceRequired(level);
                level++;
                LevelChanged?.Invoke(level);
            }
            if (level >= AetherGameConfig.MaxHeroLevel) experience = 0;
        }

        public void SetLevelForTesting(int newLevel)
        {
            level = Mathf.Clamp(newLevel, 1, AetherGameConfig.MaxHeroLevel);
            experience = 0;
            LevelChanged?.Invoke(level);
        }

        private static int ExperienceRequired(int currentLevel)
        {
            return 100 + currentLevel * 65;
        }
    }
}
