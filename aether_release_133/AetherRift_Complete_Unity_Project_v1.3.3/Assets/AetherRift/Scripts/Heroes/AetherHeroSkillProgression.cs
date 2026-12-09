using System;
using UnityEngine;

namespace AetherRift
{
    /// <summary>Per-match skill ranks and spendable points. Rank data is runtime-only; ScriptableObject definitions are never mutated.</summary>
    [DisallowMultipleComponent]
    public sealed class AetherHeroSkillProgression : MonoBehaviour
    {
        private const int MaxSpendableSkillRanks = 18; // 3 normal skills x 5 ranks + ultimate x 3 ranks.
        [SerializeField, Min(0)] private int skillPoints = 1;
        [SerializeField] private int[] ranks = new int[AetherGameConfig.ActiveAbilityCount];
        [SerializeField] private bool autoSpendForAI;
        private AetherHeroProgression progression;
        private AetherAbilityController abilities;
        public event Action SkillStateChanged;
        public int SkillPoints => skillPoints;
        public int GetRank(int slot) => slot >= 0 && slot < ranks.Length ? ranks[slot] : 0;

        private void Awake()
        {
            progression = GetComponent<AetherHeroProgression>();
            abilities = GetComponent<AetherAbilityController>();
            if (progression != null) progression.LevelChanged += OnHeroLevelChanged;
        }

        private void Start()
        {
            SynchronizeRanks();
            if (autoSpendForAI) SpendAvailablePointsForAI();
            SkillStateChanged?.Invoke();
        }

        public void Configure(bool controlledByAI)
        {
            autoSpendForAI = controlledByAI;
        }

        public bool CanUpgrade(int slot)
        {
            if (skillPoints <= 0 || progression == null || abilities == null || slot < 0 || slot >= AetherGameConfig.ActiveAbilityCount)
                return false;
            AetherAbilityDefinition ability = abilities.GetAbility(slot);
            if (ability == null) return false;
            int currentRank = GetRank(slot);
            if (slot == 3)
            {
                if (currentRank >= 3) return false;
                int requiredHeroLevel = 6 + currentRank * 5;
                return progression.Level >= requiredHeroLevel;
            }
            if (currentRank >= 5) return false;
            int requiredLevelForNextRank = 1 + currentRank * 2;
            return progression.Level >= requiredLevelForNextRank;
        }

        public bool TryUpgrade(int slot)
        {
            if (!CanUpgrade(slot)) return false;
            ranks[slot] = Mathf.Clamp(ranks[slot] + 1, 0, slot == 3 ? 3 : 5);
            skillPoints--;
            if (abilities != null) abilities.SetSkillRank(slot, ranks[slot]);
            SkillStateChanged?.Invoke();
            return true;
        }

        private void OnHeroLevelChanged(int newLevel)
        {
            // A hero can learn at most 18 ability ranks. Level 19-20 still
            // improve hero stats/progression, but do not create unusable points.
            if (GetTotalRanks() + skillPoints < MaxSpendableSkillRanks)
                skillPoints++;
            if (autoSpendForAI) SpendAvailablePointsForAI();
            SkillStateChanged?.Invoke();
        }

        private int GetTotalRanks()
        {
            int total = 0;
            for (int i = 0; i < ranks.Length; i++) total += Mathf.Max(0, ranks[i]);
            return total;
        }

        private void SpendAvailablePointsForAI()
        {
            int guard = 32;
            while (skillPoints > 0 && guard-- > 0)
            {
                int selected = CanUpgrade(3) ? 3 : -1;
                // AI takes the ultimate as soon as its level gate opens, then invests in its regular skills.
                if (selected < 0)
                    for (int slot = 0; slot < 3; slot++)
                        if (CanUpgrade(slot)) { selected = slot; break; }
                if (selected < 0 || !TryUpgrade(selected)) break;
            }
        }

        private void SynchronizeRanks()
        {
            if (abilities == null) return;
            for (int i = 0; i < ranks.Length; i++) abilities.SetSkillRank(i, ranks[i]);
        }

        private void OnDestroy()
        {
            if (progression != null) progression.LevelChanged -= OnHeroLevelChanged;
        }
    }
}
