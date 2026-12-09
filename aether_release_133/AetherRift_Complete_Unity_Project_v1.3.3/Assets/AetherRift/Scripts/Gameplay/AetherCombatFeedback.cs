using System.Collections;
using UnityEngine;

namespace AetherRift
{
    /// <summary>Lightweight hit/respawn visual feedback without creating material instances.</summary>
    [DisallowMultipleComponent]
    public sealed class AetherCombatFeedback : MonoBehaviour
    {
        [SerializeField] private Color hitTint = new Color(1f, 0.48f, 0.36f, 1f);
        [SerializeField, Min(0.03f)] private float hitFlashSeconds = 0.13f;
        [SerializeField, Min(0f)] private float respawnPulseSeconds = 0.28f;

        private Renderer[] cachedRenderers;
        private MaterialPropertyBlock propertyBlock;
        private MaterialPropertyBlock[] originalBlocks;
        private Coroutine activeRoutine;

        private void Awake()
        {
            propertyBlock = new MaterialPropertyBlock();
            BindModel();
        }

        public void BindModel()
        {
            cachedRenderers = GetComponentsInChildren<Renderer>(true);
            originalBlocks = new MaterialPropertyBlock[cachedRenderers.Length];
            for (int i = 0; i < cachedRenderers.Length; i++)
            {
                originalBlocks[i] = new MaterialPropertyBlock();
                if (cachedRenderers[i] != null) cachedRenderers[i].GetPropertyBlock(originalBlocks[i]);
            }
        }

        public void PlayHitFlash()
        {
            if (cachedRenderers == null || cachedRenderers.Length == 0) BindModel();
            StartTint(hitTint, hitFlashSeconds);
        }

        public void PlayRespawnPulse()
        {
            Color cyan = new Color(0.28f, 0.84f, 1f, 1f);
            if (cachedRenderers == null || cachedRenderers.Length == 0) BindModel();
            StartTint(cyan, Mathf.Max(0.08f, respawnPulseSeconds));
        }

        private void StartTint(Color tint, float duration)
        {
            if (!isActiveAndEnabled || cachedRenderers == null || cachedRenderers.Length == 0) return;
            if (activeRoutine != null) StopCoroutine(activeRoutine);
            activeRoutine = StartCoroutine(TintRoutine(tint, duration));
        }

        private IEnumerator TintRoutine(Color tint, float duration)
        {
            int baseColor = Shader.PropertyToID("_BaseColor");
            int colorId = Shader.PropertyToID("_Color");
            int emission = Shader.PropertyToID("_EmissionColor");
            for (int i = 0; i < cachedRenderers.Length; i++)
            {
                Renderer renderer = cachedRenderers[i];
                if (renderer == null) continue;
                renderer.GetPropertyBlock(propertyBlock);
                propertyBlock.SetColor(baseColor, tint);
                propertyBlock.SetColor(colorId, tint);
                propertyBlock.SetColor(emission, tint * 0.45f);
                renderer.SetPropertyBlock(propertyBlock);
            }

            yield return new WaitForSeconds(duration);
            RestoreOriginalBlocks();
            activeRoutine = null;
        }

        private void RestoreOriginalBlocks()
        {
            if (cachedRenderers == null || originalBlocks == null) return;
            for (int i = 0; i < cachedRenderers.Length && i < originalBlocks.Length; i++)
                if (cachedRenderers[i] != null) cachedRenderers[i].SetPropertyBlock(originalBlocks[i]);
        }

        private void OnDestroy()
        {
            if (activeRoutine != null) StopCoroutine(activeRoutine);
            RestoreOriginalBlocks();
        }
    }
}
