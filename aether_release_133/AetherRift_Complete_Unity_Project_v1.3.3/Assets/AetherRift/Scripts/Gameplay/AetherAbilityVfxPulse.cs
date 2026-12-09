using System.Collections.Generic;
using UnityEngine;

namespace AetherRift
{
    /// <summary>Reusable ground cue for ability casts; avoids per-cast material and GameObject churn.</summary>
    public sealed class AetherAbilityVfxPulse : MonoBehaviour
    {
        private const int PoolLimit = 28;
        private static readonly Stack<AetherAbilityVfxPulse> Pool = new Stack<AetherAbilityVfxPulse>();
        private static Material sharedMaterial;

        private Vector3 startScale;
        private float duration = 0.48f;
        private float elapsed;
        private Renderer cachedRenderer;
        private MaterialPropertyBlock block;

        public static void Spawn(Vector3 position, float diameter, Color color, float lifetime)
        {
            AetherAbilityVfxPulse pulse = null;
            while (Pool.Count > 0 && pulse == null) pulse = Pool.Pop();
            if (pulse == null) pulse = CreatePooledPulse();
            if (pulse == null) return;
            pulse.gameObject.SetActive(true);
            pulse.InitializeInternal(position, diameter, color, lifetime);
        }

        private static AetherAbilityVfxPulse CreatePooledPulse()
        {
            GameObject visual = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            visual.name = "Aether Ability Ground Pulse (Pooled)";
            Collider collider = visual.GetComponent<Collider>();
            if (collider != null) Destroy(collider);
            AetherAbilityVfxPulse pulse = visual.AddComponent<AetherAbilityVfxPulse>();
            pulse.cachedRenderer = visual.GetComponent<Renderer>();
            pulse.block = new MaterialPropertyBlock();
            EnsureSharedMaterial();
            if (pulse.cachedRenderer != null && sharedMaterial != null)
                pulse.cachedRenderer.sharedMaterial = sharedMaterial;
            visual.SetActive(false);
            return pulse;
        }

        private static void EnsureSharedMaterial()
        {
            if (sharedMaterial != null) return;
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = Shader.Find("Unlit/Color");
            if (shader == null) shader = Shader.Find("Standard");
            if (shader != null) sharedMaterial = new Material(shader) { name = "MAT_Aether_AbilityPulse_Shared" };
        }

        /// <summary>Compatibility initializer for editor tests or manually-authored cues.</summary>
        public void Initialize(float radius, Color color, float lifetime)
        {
            InitializeInternal(transform.position, radius, color, lifetime);
        }

        private void InitializeInternal(Vector3 position, float diameter, Color color, float lifetime)
        {
            if (cachedRenderer == null) cachedRenderer = GetComponent<Renderer>();
            if (block == null) block = new MaterialPropertyBlock();
            EnsureSharedMaterial();
            if (cachedRenderer != null && sharedMaterial != null) cachedRenderer.sharedMaterial = sharedMaterial;
            transform.position = new Vector3(position.x, 0.11f, position.z);
            startScale = new Vector3(Mathf.Max(0.5f, diameter), 0.035f, Mathf.Max(0.5f, diameter));
            duration = Mathf.Clamp(lifetime, 0.2f, 1.2f);
            elapsed = 0f;
            transform.localScale = startScale * 0.42f;
            if (cachedRenderer != null)
            {
                cachedRenderer.GetPropertyBlock(block);
                block.SetColor(Shader.PropertyToID("_BaseColor"), color);
                block.SetColor(Shader.PropertyToID("_Color"), color);
                block.SetColor(Shader.PropertyToID("_EmissionColor"), color * 1.2f);
                cachedRenderer.SetPropertyBlock(block);
            }
        }

        private void Update()
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float eased = 1f - Mathf.Pow(1f - t, 2f);
            transform.localScale = Vector3.Lerp(startScale * 0.42f, startScale, eased);
            if (elapsed >= duration) ReturnToPool();
        }

        private void ReturnToPool()
        {
            gameObject.SetActive(false);
            if (Pool.Count < PoolLimit) Pool.Push(this);
            else Destroy(gameObject);
        }
    }
}
