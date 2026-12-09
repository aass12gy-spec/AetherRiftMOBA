using UnityEngine;

namespace AetherRift
{
    public enum AetherHeroRole
    {
        Guardian,
        Arcanist,
        Support,
        Controller,
        Striker
    }

    [CreateAssetMenu(fileName = "Hero_New", menuName = "Aether Rift/Hero Definition")]
    public sealed class AetherHeroDefinition : ScriptableObject
    {
        [Header("Identity")]
        public string heroId;
        public string displayName;
        [TextArea(2, 5)] public string lore;
        public AetherHeroRole role;
        public Sprite portrait;

        [Header("3D Presentation")]
        [Tooltip("Final rigged character prefab. Keep null until a checked model is imported.")]
        public GameObject modelPrefab;
        public RuntimeAnimatorController animatorController;
        [Min(0.1f)] public float modelScale = 1f;

        [Header("Base Attributes")]
        [Min(1f)] public float maxHealth = 1200f;
        [Min(0f)] public float baseMoveSpeed = 5.2f;
        [Min(0f)] public float arcanePower = 100f;
        [Min(0f)] public float resilience = 45f;
        [Min(0f)] public float energyCapacity = 500f;

        [Header("Abilities")]
        public AetherAbilityDefinition[] activeAbilities = new AetherAbilityDefinition[AetherGameConfig.ActiveAbilityCount];
        public AetherAbilityDefinition passiveAbility;

        private void OnValidate()
        {
            if (activeAbilities == null || activeAbilities.Length != AetherGameConfig.ActiveAbilityCount)
                System.Array.Resize(ref activeAbilities, AetherGameConfig.ActiveAbilityCount);
            modelScale = Mathf.Clamp(modelScale, 0.1f, 3f);
            maxHealth = Mathf.Max(1f, maxHealth);
            baseMoveSpeed = Mathf.Max(0f, baseMoveSpeed);
        }
    }
}
