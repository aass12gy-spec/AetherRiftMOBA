using UnityEngine;

namespace AetherRift
{
    public enum AetherAbilityKind { Self, Directional, GroundTarget, Area }
    public enum AetherAbilityEffect { ArcaneBurst, RestoreAllies, Dash }

    [CreateAssetMenu(fileName = "Ability_New", menuName = "Aether Rift/Ability Definition")]
    public sealed class AetherAbilityDefinition : ScriptableObject
    {
        [Header("Identity")]
        public string abilityId;
        public string displayName;
        [TextArea(2, 4)] public string description;
        public Sprite icon;
        public bool isUltimate;
        public bool isPassive;
        public AetherAbilityKind kind = AetherAbilityKind.GroundTarget;
        public AetherAbilityEffect effect = AetherAbilityEffect.ArcaneBurst;

        [Header("Gameplay Tuning")]
        [Min(0f)] public float cooldownSeconds = 8f;
        [Min(0f)] public float energyCost = 60f;
        [Min(0f)] public float castRange = 10f;
        [Min(0f)] public float castDuration = 0.35f;
        [Min(0f)] public float effectRadius = 2.5f;
        [Min(0f)] public float arcaneCoefficient = 1f;

        [Header("Animation and Visuals")]
        [Tooltip("Trigger name in the hero Animator Controller, for example Cast_1 or Cast_Ultimate.")]
        public string animatorTrigger = "Cast_1";
        [Tooltip("Optional authored impact VFX prefab. Gameplay effects are resolved separately.")]
        public GameObject visualEffectPrefab;
        [Tooltip("Show a pooled arcane travel effect for this cast.")]
        public bool showTravelEffect = true;
        [Min(0.08f)] public float projectileScale = 0.28f;
        [Min(0f)] public float effectLifetime = 4f;
    }
}
