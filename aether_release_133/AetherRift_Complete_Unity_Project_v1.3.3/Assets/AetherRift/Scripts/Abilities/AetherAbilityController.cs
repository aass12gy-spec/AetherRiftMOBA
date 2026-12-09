using System;
using UnityEngine;

namespace AetherRift
{
    /// <summary>
    /// Four-slot fictional ability casting shell. It validates range/cooldown/energy,
    /// plays the matching animation and spawns optional VFX. A later battle system
    /// subscribes to AbilityCastRequested to resolve in-game effects.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AetherAbilityController : MonoBehaviour
    {
        [SerializeField] private AetherHeroDefinition hero;
        [SerializeField] private AetherHeroAnimationBridge animationBridge;
        [SerializeField] private Transform visualEffectOrigin;
        [SerializeField, Min(0f)] private float startingEnergy = 500f;
        private readonly float[] cooldownUntil = new float[AetherGameConfig.ActiveAbilityCount];
        private readonly int[] skillRanks = new int[AetherGameConfig.ActiveAbilityCount];
        private float currentEnergy;
        private float bonusEnergyCapacity;
        private float cooldownReductionPercent;

        public event Action<AetherAbilityDefinition, Vector3> AbilityCastRequested;
        public float CurrentEnergy => currentEnergy;
        public Transform VisualEffectOrigin => visualEffectOrigin != null ? visualEffectOrigin : transform;
        public float EnergyCapacity => (hero != null ? hero.energyCapacity : startingEnergy) + bonusEnergyCapacity;

        private void Awake()
        {
            currentEnergy = Mathf.Min(startingEnergy, EnergyCapacity);
            if (animationBridge == null) animationBridge = GetComponentInChildren<AetherHeroAnimationBridge>();
        }

        public void Initialize(AetherHeroDefinition definition, AetherHeroAnimationBridge bridge)
        {
            hero = definition;
            animationBridge = bridge;
            currentEnergy = hero != null ? hero.energyCapacity : startingEnergy;
            Array.Clear(cooldownUntil, 0, cooldownUntil.Length);
            Array.Clear(skillRanks, 0, skillRanks.Length);
        }

        public bool TryCast(int slotIndex, Vector3 aimPoint)
        {
            AetherUnitVitals vitals = GetComponent<AetherUnitVitals>();
            if (vitals != null && !vitals.IsAlive) return false;
            if (hero == null || hero.activeAbilities == null || slotIndex < 0 || slotIndex >= AetherGameConfig.ActiveAbilityCount)
                return false;

            AetherAbilityDefinition ability = hero.activeAbilities[slotIndex];
            if (ability == null || ability.isPassive || ability.cooldownSeconds < 0f || skillRanks[slotIndex] <= 0) return false;
            if (Time.time < cooldownUntil[slotIndex]) return false;
            if (currentEnergy < ability.energyCost) return false;

            Vector3 origin = visualEffectOrigin != null ? visualEffectOrigin.position : transform.position;
            if (ability.kind != AetherAbilityKind.Self && ability.castRange > 0f &&
                Vector3.Distance(origin, aimPoint) > ability.castRange)
                return false;

            currentEnergy -= ability.energyCost;
            float adjustedCooldown = ability.cooldownSeconds * (1f - cooldownReductionPercent / 100f);
            cooldownUntil[slotIndex] = Time.time + Mathf.Max(0.1f, adjustedCooldown);
            if (animationBridge != null) animationBridge.PlayAbility(ability);
            AbilityCastRequested?.Invoke(ability, aimPoint);
            return true;
        }

        public float GetCastRange(int slotIndex)
        {
            if (hero == null || hero.activeAbilities == null || slotIndex < 0 || slotIndex >= hero.activeAbilities.Length) return 0f;
            AetherAbilityDefinition ability = hero.activeAbilities[slotIndex];
            return ability != null ? ability.castRange : 0f;
        }

        public AetherAbilityDefinition GetAbility(int slotIndex)
        {
            if (hero == null || hero.activeAbilities == null || slotIndex < 0 || slotIndex >= hero.activeAbilities.Length) return null;
            return hero.activeAbilities[slotIndex];
        }

        public int GetSkillRank(int slotIndex)
        {
            return slotIndex >= 0 && slotIndex < skillRanks.Length ? skillRanks[slotIndex] : 0;
        }

        public void SetSkillRank(int slotIndex, int rank)
        {
            if (slotIndex < 0 || slotIndex >= skillRanks.Length) return;
            skillRanks[slotIndex] = Mathf.Clamp(rank, 0, slotIndex == 3 ? 3 : 5);
        }

        public float GetPowerScale(AetherAbilityDefinition ability)
        {
            if (ability == null || hero == null || hero.activeAbilities == null) return 1f;
            for (int i = 0; i < hero.activeAbilities.Length && i < skillRanks.Length; i++)
                if (hero.activeAbilities[i] == ability)
                    return skillRanks[i] <= 0 ? 1f : 1f + (skillRanks[i] - 1) * 0.16f;
            return 1f;
        }

        public float GetCooldownRemaining(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= cooldownUntil.Length) return 0f;
            return Mathf.Max(0f, cooldownUntil[slotIndex] - Time.time);
        }

        public void ApplyPermanentBonus(AetherItemStat stat, float amount)
        {
            if (stat == AetherItemStat.Energy)
            {
                bonusEnergyCapacity = Mathf.Max(0f, bonusEnergyCapacity + amount);
                currentEnergy = Mathf.Min(EnergyCapacity, currentEnergy + amount);
            }
            else if (stat == AetherItemStat.Cooldown)
            {
                cooldownReductionPercent = Mathf.Clamp(cooldownReductionPercent + amount, 0f, 40f);
            }
        }

        public void RestoreEnergy(float amount)
        {
            currentEnergy = Mathf.Clamp(currentEnergy + Mathf.Max(0f, amount), 0f, EnergyCapacity);
        }

        public void RestoreForRespawn()
        {
            currentEnergy = EnergyCapacity;
            for (int i = 0; i < cooldownUntil.Length; i++) cooldownUntil[i] = 0f;
        }


    }
}
