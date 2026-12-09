using System.Collections.Generic;
using UnityEngine;

namespace AetherRift
{
    /// <summary>
    /// Model-independent bridge between gameplay and a Humanoid Animator Controller.
    /// Animator parameter metadata is cached once per binding to avoid repeated array allocations.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AetherHeroAnimationBridge : MonoBehaviour
    {
        [SerializeField] private Animator animator;
        [SerializeField] private string moveSpeedParameter = "MoveSpeed";
        [SerializeField] private string groundedParameter = "Grounded";
        [SerializeField] private string hitTrigger = "Hit";
        [SerializeField] private string victoryTrigger = "Victory";
        [SerializeField] private string defeatTrigger = "Defeat";
        [SerializeField] private string respawnTrigger = "Respawn";
        [SerializeField, Min(0.1f)] private float comboResetSeconds = 1.15f;

        private readonly HashSet<int> floatParameters = new HashSet<int>();
        private readonly HashSet<int> boolParameters = new HashSet<int>();
        private readonly HashSet<int> intParameters = new HashSet<int>();
        private readonly HashSet<int> triggerParameters = new HashSet<int>();
        private int moveSpeedHash;
        private int comboIndexHash;
        private int groundedHash;
        private int hitHash;
        private int victoryHash;
        private int defeatHash;
        private int respawnHash;
        private int comboStep;
        private float comboExpiresAt;

        public Animator Animator => animator;

        private void Awake()
        {
            if (animator == null) animator = GetComponentInChildren<Animator>(true);
            CacheHashes();
            CacheParameters();
        }

        public void Bind(Animator target)
        {
            animator = target;
            CacheHashes();
            CacheParameters();
            comboStep = 0;
            comboExpiresAt = 0f;
        }

        public void SetLocomotion(float worldSpeed, bool grounded = true)
        {
            if (animator == null) return;
            if (floatParameters.Contains(moveSpeedHash))
                animator.SetFloat(moveSpeedHash, Mathf.Max(0f, worldSpeed), 0.12f, Time.deltaTime);
            if (boolParameters.Contains(groundedHash))
                animator.SetBool(groundedHash, grounded);
        }

        public void PlayAbility(AetherAbilityDefinition ability)
        {
            if (ability == null) return;
            string trigger = string.IsNullOrWhiteSpace(ability.animatorTrigger) ? "Cast_1" : ability.animatorTrigger;
            PlayAbilityTrigger(trigger);
        }

        public void PlayAbilityTrigger(string triggerName)
        {
            PlayTrigger(triggerName);
        }

        /// <summary>Cycles through three authored basic-attack clips, then resets after inactivity.</summary>
        public void PlayBasicAttack()
        {
            if (Time.time > comboExpiresAt) comboStep = 0;
            comboStep = (comboStep % 3) + 1;
            comboExpiresAt = Time.time + Mathf.Max(0.25f, comboResetSeconds);
            if (animator != null && intParameters.Contains(comboIndexHash))
                animator.SetInteger(comboIndexHash, comboStep - 1);

            string trigger = comboStep == 1 ? "BasicAttack" : "BasicAttack_" + comboStep;
            if (!PlayTrigger(trigger) && comboStep != 1)
            {
                comboStep = 1;
                if (animator != null && intParameters.Contains(comboIndexHash))
                    animator.SetInteger(comboIndexHash, 0);
                PlayTrigger("BasicAttack");
            }
        }

        public void PlayHit() { PlayTrigger(hitTrigger); }
        public void PlayVictory() { PlayTrigger(victoryTrigger); }
        public void PlayDefeat() { PlayTrigger(defeatTrigger); }

        public void PlayRespawn()
        {
            if (animator == null) return;
            ResetTrigger(defeatTrigger);
            if (!PlayTrigger(respawnTrigger)) animator.Rebind();
            comboStep = 0;
            comboExpiresAt = 0f;
        }

        public void SetAnimatorEnabled(bool enabledState)
        {
            if (animator != null) animator.enabled = enabledState;
        }

        private bool PlayTrigger(string triggerName)
        {
            if (animator == null || string.IsNullOrWhiteSpace(triggerName)) return false;
            int hash = Animator.StringToHash(triggerName);
            if (!triggerParameters.Contains(hash)) return false;
            animator.ResetTrigger(hash);
            animator.SetTrigger(hash);
            return true;
        }

        private void ResetTrigger(string triggerName)
        {
            if (animator == null || string.IsNullOrWhiteSpace(triggerName)) return;
            int hash = Animator.StringToHash(triggerName);
            if (triggerParameters.Contains(hash)) animator.ResetTrigger(hash);
        }

        private void CacheHashes()
        {
            moveSpeedHash = Animator.StringToHash(moveSpeedParameter);
            comboIndexHash = Animator.StringToHash("ComboIndex");
            groundedHash = Animator.StringToHash(groundedParameter);
            hitHash = Animator.StringToHash(hitTrigger);
            victoryHash = Animator.StringToHash(victoryTrigger);
            defeatHash = Animator.StringToHash(defeatTrigger);
            respawnHash = Animator.StringToHash(respawnTrigger);
        }

        private void CacheParameters()
        {
            floatParameters.Clear();
            boolParameters.Clear();
            intParameters.Clear();
            triggerParameters.Clear();
            if (animator == null) return;

            AnimatorControllerParameter[] parameters = animator.parameters;
            for (int i = 0; i < parameters.Length; i++)
            {
                int hash = parameters[i].nameHash;
                switch (parameters[i].type)
                {
                    case AnimatorControllerParameterType.Float: floatParameters.Add(hash); break;
                    case AnimatorControllerParameterType.Bool: boolParameters.Add(hash); break;
                    case AnimatorControllerParameterType.Int: intParameters.Add(hash); break;
                    case AnimatorControllerParameterType.Trigger: triggerParameters.Add(hash); break;
                }
            }
        }
    }
}
