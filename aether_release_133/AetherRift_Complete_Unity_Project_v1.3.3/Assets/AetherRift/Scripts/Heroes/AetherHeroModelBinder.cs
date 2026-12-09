using UnityEngine;

namespace AetherRift
{
    /// <summary>Loads a checked 3D hero prefab and binds its Humanoid Animator at runtime.</summary>
    [DisallowMultipleComponent]
    public sealed class AetherHeroModelBinder : MonoBehaviour
    {
        [SerializeField] private Transform modelAnchor;
        [SerializeField] private bool disableRootMotion = true;
        [SerializeField] private bool optimizeAnimatorCulling = true;
        private GameObject spawnedModel;
        private AetherHeroAnimationBridge animationBridge;

        public GameObject SpawnedModel => spawnedModel;
        public AetherHeroAnimationBridge AnimationBridge => animationBridge;

        private void Reset()
        {
            modelAnchor = transform;
        }

        public bool Bind(AetherHeroDefinition definition)
        {
            if (definition == null || definition.modelPrefab == null)
            {
                Debug.LogWarning("Aether Rift: hero definition or 3D model prefab is missing.", this);
                return false;
            }

            ClearModel();
            if (modelAnchor == null) modelAnchor = transform;
            spawnedModel = Instantiate(definition.modelPrefab, modelAnchor, false);
            spawnedModel.name = definition.displayName + "_3D";
            spawnedModel.transform.localPosition = Vector3.zero;
            spawnedModel.transform.localRotation = Quaternion.identity;
            spawnedModel.transform.localScale = Vector3.one * definition.modelScale;

            Animator animator = spawnedModel.GetComponentInChildren<Animator>(true);
            if (animator == null)
            {
                Debug.LogError("Aether Rift: imported character has no Animator component.", spawnedModel);
                ClearModel();
                return false;
            }

            if (definition.animatorController != null)
                animator.runtimeAnimatorController = definition.animatorController;

            if (disableRootMotion) animator.applyRootMotion = false;
            if (optimizeAnimatorCulling) animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;

            animationBridge = spawnedModel.GetComponent<AetherHeroAnimationBridge>();
            if (animationBridge == null) animationBridge = spawnedModel.AddComponent<AetherHeroAnimationBridge>();
            animationBridge.Bind(animator);

            Avatar avatar = animator.avatar;
            if (avatar == null || !avatar.isValid || !avatar.isHuman)
                Debug.LogWarning("Aether Rift: this model is not using a valid Humanoid Avatar. Check its FBX Rig import settings.", spawnedModel);

            return true;
        }

        public void ClearModel()
        {
            if (spawnedModel == null) return;
            if (Application.isPlaying) Destroy(spawnedModel);
            else DestroyImmediate(spawnedModel);
            spawnedModel = null;
            animationBridge = null;
        }

        private void OnDestroy()
        {
            if (spawnedModel != null && Application.isPlaying) Destroy(spawnedModel);
        }
    }
}
