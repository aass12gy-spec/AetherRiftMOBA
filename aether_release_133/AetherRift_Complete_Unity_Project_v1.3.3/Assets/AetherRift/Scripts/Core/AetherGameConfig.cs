using UnityEngine;

namespace AetherRift
{
    public enum AetherDifficulty
    {
        Easy,
        Normal,
        Hard,
        VeryHard,
        Professional,
        Addicted
    }

    public enum AetherTeam { Azure, Crimson, Neutral }

    public static class AetherGameConfig
    {
        public const int TeamSize = 5;
        public const int MaxHeroLevel = 20;
        public const int ActiveAbilityCount = 4;
        public const int PassiveAbilityCount = 1;

        public static readonly string[] DifficultyNames =
        {
            "Easy", "Normal", "Hard", "Very Hard", "Professional", "Addicted"
        };

        // Values tune fictional opponent decision cadence, not real-world behavior.
        public static float GetAIFactor(AetherDifficulty difficulty)
        {
            switch (difficulty)
            {
                case AetherDifficulty.Easy: return 0.72f;
                case AetherDifficulty.Normal: return 0.90f;
                case AetherDifficulty.Hard: return 1.00f;
                case AetherDifficulty.VeryHard: return 1.14f;
                case AetherDifficulty.Professional: return 1.28f;
                case AetherDifficulty.Addicted: return 1.42f;
                default: return 1.00f;
            }
        }
    }
}
