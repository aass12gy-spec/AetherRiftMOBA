using System;
using UnityEngine;

namespace AetherRift
{
    public enum AetherUnitKind { Hero, Minion, Tower, Core, Neutral }
    public enum AetherDamageType { Physical, Arcane, True }

    /// <summary>Shared health, damage, combat feedback and lifecycle for match units.</summary>
    [DisallowMultipleComponent]
    public sealed class AetherUnitVitals : MonoBehaviour
    {
        [SerializeField] private AetherTeam team = AetherTeam.Azure;
        [SerializeField] private AetherUnitKind unitKind = AetherUnitKind.Hero;
        [SerializeField, Min(1f)] private float maxHealth = 1000f;
        [SerializeField, Min(0f)] private float resilience = 40f;
        [SerializeField, Min(0f)] private float arcaneResilience = 40f;
        [SerializeField, Min(0f)] private float basicPower = 90f;
        [SerializeField, Min(0.5f)] private float basicRange = 3.2f;
        [SerializeField, Min(0.1f)] private float basicInterval = 1.15f;

        private float currentHealth;
        private float nextBasicAttackTime;
        private float invulnerableUntil;
        private bool isDead;
        private Collider[] disabledOnDeath;
        private bool[] colliderEnabledBeforeDeath;

        public event Action<AetherUnitVitals, AetherUnitVitals> Died;
        public event Action<AetherUnitVitals, float, float> HealthChanged;
        public event Action<AetherUnitVitals, AetherUnitVitals, float, float> DamageTaken;
        public event Action<AetherUnitVitals> Revived;

        public AetherTeam Team => team;
        public AetherUnitKind UnitKind => unitKind;
        public float MaxHealth => maxHealth;
        public float CurrentHealth => currentHealth;
        public float Health01 => maxHealth <= 0f ? 0f : currentHealth / maxHealth;
        public float Resilience => resilience;
        public float ArcaneResilience => arcaneResilience;
        public float BasicPower => basicPower;
        public float BasicRange => basicRange;
        public float BasicInterval => basicInterval;
        public bool IsAlive => !isDead && currentHealth > 0f;
        public bool IsDead => isDead;
        public bool IsInvulnerable => Time.time < invulnerableUntil;
        public float InvulnerabilityRemaining => Mathf.Max(0f, invulnerableUntil - Time.time);

        private void Awake()
        {
            currentHealth = Mathf.Max(1f, maxHealth);
            arcaneResilience = Mathf.Max(0f, arcaneResilience);
        }

        public void Configure(AetherTeam newTeam, AetherUnitKind kind, float health,
            float newResilience, float power, float range, float interval)
        {
            team = newTeam;
            unitKind = kind;
            maxHealth = Mathf.Max(1f, health);
            resilience = Mathf.Max(0f, newResilience);
            arcaneResilience = Mathf.Max(0f, newResilience);
            basicPower = Mathf.Max(0f, power);
            basicRange = Mathf.Max(0.5f, range);
            basicInterval = Mathf.Max(0.1f, interval);
            currentHealth = maxHealth;
            isDead = false;
            invulnerableUntil = 0f;
            nextBasicAttackTime = 0f;
        }

        public void SetArcaneResilience(float value)
        {
            arcaneResilience = Mathf.Max(0f, value);
        }

        public bool CanAttack(AetherUnitVitals target)
        {
            if (!IsAlive || target == null || !target.IsAlive || target.Team == team ||
                (target.Team == AetherTeam.Neutral && target.UnitKind != AetherUnitKind.Neutral))
                return false;
            return Time.time >= nextBasicAttackTime &&
                   Vector3.Distance(transform.position, target.transform.position) <= basicRange;
        }

        public bool TryBasicAttack(AetherUnitVitals target)
        {
            if (!CanAttack(target)) return false;
            nextBasicAttackTime = Time.time + basicInterval;
            Vector3 look = target.transform.position - transform.position;
            look.y = 0f;
            if (look.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(look.normalized);
            target.TakeDamage(this, basicPower, AetherDamageType.Physical);
            AetherHeroAnimationBridge bridge = GetComponentInChildren<AetherHeroAnimationBridge>(true);
            if (bridge != null) bridge.PlayBasicAttack();
            return true;
        }

        public void TakeDamage(AetherUnitVitals source, float rawAmount)
        {
            TakeDamage(source, rawAmount, AetherDamageType.Physical);
        }

        public void TakeDamage(AetherUnitVitals source, float rawAmount, AetherDamageType damageType)
        {
            if (!IsAlive || IsInvulnerable || rawAmount <= 0f) return;
            if (source == this || (source != null && source.Team == team && source.Team != AetherTeam.Neutral)) return;

            float defense = damageType == AetherDamageType.Arcane ? arcaneResilience : resilience;
            float mitigated = damageType == AetherDamageType.True
                ? rawAmount
                : rawAmount * (100f / (100f + Mathf.Max(0f, defense)));
            if (mitigated <= 0f) return;

            float previous = currentHealth;
            currentHealth = Mathf.Max(0f, currentHealth - mitigated);
            float applied = previous - currentHealth;
            HealthChanged?.Invoke(this, previous, currentHealth);
            DamageTaken?.Invoke(this, source, applied, currentHealth);

            AetherHeroAnimationBridge bridge = GetComponentInChildren<AetherHeroAnimationBridge>(true);
            if (bridge != null) bridge.PlayHit();
            AetherCombatFeedback feedback = GetComponent<AetherCombatFeedback>();
            if (feedback != null) feedback.PlayHitFlash();
            if (GetComponent<AetherPlayerController>() != null)
                MobaCameraRig.Active?.AddImpactShake(0.28f, 0.20f);
            else if (source != null && source.GetComponent<AetherPlayerController>() != null)
                MobaCameraRig.Active?.AddImpactShake(0.07f, 0.10f);

            if (currentHealth <= 0f) HandleDeath(source);
        }

        private void HandleDeath(AetherUnitVitals source)
        {
            if (isDead) return;
            isDead = true;
            nextBasicAttackTime = float.MaxValue;
            AetherHeroAnimationBridge bridge = GetComponentInChildren<AetherHeroAnimationBridge>(true);
            if (bridge != null) bridge.PlayDefeat();
            DisableCollidersForDeath();
            AwardElimination(source);
            Died?.Invoke(this, source);

            // Heroes respawn at base; the neutral guardian owns its timed objective cycle.
            AetherHeroRespawnController respawn = GetComponent<AetherHeroRespawnController>();
            if (unitKind == AetherUnitKind.Hero && respawn != null && respawn.IsConfigured)
                return;
            if (unitKind == AetherUnitKind.Neutral && GetComponent<AetherNeutralBossController>() != null)
                return;
            if (unitKind != AetherUnitKind.Core) Destroy(gameObject, 1.5f);
        }

        private void AwardElimination(AetherUnitVitals source)
        {
            if (source == null || source == this) return;
            AetherEconomy wallet = source.GetComponent<AetherEconomy>();
            if (wallet != null)
            {
                int reward = unitKind == AetherUnitKind.Hero ? 220 :
                    unitKind == AetherUnitKind.Minion ? 45 :
                    unitKind == AetherUnitKind.Tower ? 180 :
                    unitKind == AetherUnitKind.Neutral ? 300 : 0;
                if (reward > 0) wallet.AddGold(reward);
            }
            AetherHeroProgression progression = source.GetComponent<AetherHeroProgression>();
            if (progression != null)
            {
                if (unitKind == AetherUnitKind.Hero) progression.AddExperience(180);
                else if (unitKind == AetherUnitKind.Minion) progression.AddExperience(35);
                else if (unitKind == AetherUnitKind.Neutral) progression.AddExperience(350);
            }
            if (unitKind == AetherUnitKind.Hero && source.UnitKind == AetherUnitKind.Hero &&
                source.Team != team && AetherMatchManager.Instance != null)
                AetherMatchManager.Instance.RecordHeroElimination(source.Team);
        }

        private void DisableCollidersForDeath()
        {
            disabledOnDeath = GetComponentsInChildren<Collider>(true);
            colliderEnabledBeforeDeath = new bool[disabledOnDeath.Length];
            for (int i = 0; i < disabledOnDeath.Length; i++)
            {
                colliderEnabledBeforeDeath[i] = disabledOnDeath[i] != null && disabledOnDeath[i].enabled;
                if (disabledOnDeath[i] != null) disabledOnDeath[i].enabled = false;
            }
        }

        public bool ReviveAt(Vector3 position, Quaternion rotation, float protectionSeconds)
        {
            if (!isDead || unitKind != AetherUnitKind.Hero) return false;
            CharacterController characterController = GetComponent<CharacterController>();
            if (characterController != null) characterController.enabled = false;
            transform.SetPositionAndRotation(position, rotation);
            if (characterController != null) characterController.enabled = true;

            RestoreCollidersAfterDeath();
            currentHealth = maxHealth;
            isDead = false;
            invulnerableUntil = Time.time + Mathf.Max(0f, protectionSeconds);
            nextBasicAttackTime = Time.time + 0.35f;
            HealthChanged?.Invoke(this, 0f, currentHealth);

            AetherAbilityController abilities = GetComponent<AetherAbilityController>();
            if (abilities != null) abilities.RestoreForRespawn();
            AetherPlayerController player = GetComponent<AetherPlayerController>();
            if (player != null) player.ResetAfterRespawn();
            AetherHeroAnimationBridge bridge = GetComponentInChildren<AetherHeroAnimationBridge>(true);
            if (bridge != null) bridge.PlayRespawn();
            AetherCombatFeedback feedback = GetComponent<AetherCombatFeedback>();
            if (feedback != null) feedback.PlayRespawnPulse();
            Revived?.Invoke(this);
            return true;
        }


        /// <summary>Revives the neutral objective at its home position after its respawn timer.</summary>
        public bool ReviveNeutralAt(Vector3 position, Quaternion rotation, float protectionSeconds)
        {
            if (!isDead || unitKind != AetherUnitKind.Neutral) return false;
            transform.SetPositionAndRotation(position, rotation);
            RestoreCollidersAfterDeath();
            currentHealth = maxHealth;
            isDead = false;
            invulnerableUntil = Time.time + Mathf.Max(0f, protectionSeconds);
            nextBasicAttackTime = Time.time + 0.35f;
            HealthChanged?.Invoke(this, 0f, currentHealth);
            Revived?.Invoke(this);
            return true;
        }

        /// <summary>Restores a neutral objective to full health when it is pulled beyond its leash.</summary>
        public void RestoreObjectiveHealth()
        {
            if (unitKind != AetherUnitKind.Neutral || !IsAlive) return;
            float previous = currentHealth;
            currentHealth = maxHealth;
            invulnerableUntil = Time.time + 0.75f;
            HealthChanged?.Invoke(this, previous, currentHealth);
        }

        private void RestoreCollidersAfterDeath()
        {
            if (disabledOnDeath == null) return;
            for (int i = 0; i < disabledOnDeath.Length; i++)
            {
                if (disabledOnDeath[i] != null)
                    disabledOnDeath[i].enabled = colliderEnabledBeforeDeath != null &&
                        i < colliderEnabledBeforeDeath.Length ? colliderEnabledBeforeDeath[i] : true;
            }
        }

        public void ApplyPermanentBonus(AetherItemStat stat, float amount)
        {
            if (Mathf.Approximately(amount, 0f)) return;
            AetherAbilityController abilityController = GetComponent<AetherAbilityController>();
            if (abilityController != null) abilityController.ApplyPermanentBonus(stat, amount);
            switch (stat)
            {
                case AetherItemStat.Attack: basicPower = Mathf.Max(0f, basicPower + amount); break;
                case AetherItemStat.Health:
                {
                    float previous = currentHealth;
                    maxHealth = Mathf.Max(1f, maxHealth + amount);
                    currentHealth = amount > 0f ? Mathf.Min(maxHealth, currentHealth + amount) : Mathf.Min(currentHealth, maxHealth);
                    HealthChanged?.Invoke(this, previous, currentHealth);
                    break;
                }
                case AetherItemStat.Resilience:
                    resilience = Mathf.Max(0f, resilience + amount);
                    arcaneResilience = Mathf.Max(0f, arcaneResilience + amount);
                    break;
            }
        }

        public void Heal(float amount)
        {
            if (!IsAlive || amount <= 0f) return;
            float previous = currentHealth;
            currentHealth = Mathf.Min(maxHealth, currentHealth + amount);
            HealthChanged?.Invoke(this, previous, currentHealth);
        }
    }
}
