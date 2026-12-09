using UnityEngine;

namespace AetherRift
{
    /// <summary>Connects a hero data asset to its visual model and four-slot ability controller.</summary>
    [DefaultExecutionOrder(-20)]
    [DisallowMultipleComponent]
    public sealed class AetherHeroRuntimeSetup : MonoBehaviour
    {
        [SerializeField] private AetherHeroDefinition definition;
        [SerializeField] private AetherHeroModelBinder modelBinder;
        [SerializeField] private AetherAbilityController abilityController;
        [SerializeField] private bool spawnModelOnStart = true;

        public AetherHeroDefinition Definition => definition;

        public void Configure(AetherHeroDefinition heroDefinition, AetherHeroModelBinder binder, AetherAbilityController controller)
        {
            definition = heroDefinition;
            modelBinder = binder;
            abilityController = controller;
        }

        private void Awake()
        {
            if (modelBinder == null) modelBinder = GetComponent<AetherHeroModelBinder>();
            if (abilityController == null) abilityController = GetComponent<AetherAbilityController>();
        }

        private void Start()
        {
            if (definition == null)
            {
                Debug.LogWarning("Aether Rift: assign a Hero Definition to this hero instance.", this);
                return;
            }

            AetherHeroAnimationBridge bridge = null;
            if (spawnModelOnStart && modelBinder != null && modelBinder.Bind(definition))
                bridge = modelBinder.AnimationBridge;

            if (abilityController != null)
                abilityController.Initialize(definition, bridge);
            AetherCombatFeedback feedback = GetComponent<AetherCombatFeedback>();
            if (feedback != null) feedback.BindModel();
        }
    }
}
