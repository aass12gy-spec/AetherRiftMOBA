using System.Collections.Generic;
using UnityEngine;

namespace AetherRift
{
    /// <summary>
    /// Lightweight pooled magical travel effect. It is presentation-only; gameplay hit
    /// resolution remains owned by AetherAbilityCombatResolver.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AetherAbilityProjectileVfx : MonoBehaviour
    {
        private const int PoolLimit = 36;
        private static readonly Stack<AetherAbilityProjectileVfx> Pool = new Stack<AetherAbilityProjectileVfx>();
        private static Material sharedMaterial;
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        private Transform cachedTransform;
        private Renderer cachedRenderer;
        private TrailRenderer trail;
        private MaterialPropertyBlock propertyBlock;
        private Vector3 start;
        private Vector3 destination;
        private float elapsed;
        private float duration;

        public static void Spawn(Vector3 origin, Vector3 target, Color tint, float travelSeconds, float scale = 0.28f)
        {
            AetherAbilityProjectileVfx instance = null;
            while (Pool.Count > 0 && instance == null) instance = Pool.Pop();
            if (instance == null) instance = CreatePooled();
            if (instance == null) return;

            instance.gameObject.SetActive(true);
            instance.Initialize(origin, target, tint, travelSeconds, scale);
        }

        private static AetherAbilityProjectileVfx CreatePooled()
        {
            GameObject visual = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            visual.name = "Aether Magical Projectile (Pooled)";
            Collider collider = visual.GetComponent<Collider>();
            if (collider != null) Destroy(collider);

            AetherAbilityProjectileVfx effect = visual.AddComponent<AetherAbilityProjectileVfx>();
            effect.cachedTransform = visual.transform;
            effect.cachedRenderer = visual.GetComponent<Renderer>();
            effect.trail = visual.AddComponent<TrailRenderer>();
            effect.propertyBlock = new MaterialPropertyBlock();
            effect.trail.time = 0.22f;
            effect.trail.minVertexDistance = 0.08f;
            effect.trail.numCapVertices = 3;
            effect.trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            effect.trail.receiveShadows = false;
            EnsureSharedMaterial();
            if (effect.cachedRenderer != null && sharedMaterial != null)
                effect.cachedRenderer.sharedMaterial = sharedMaterial;
            if (effect.trail != null && sharedMaterial != null)
                effect.trail.sharedMaterial = sharedMaterial;
            visual.SetActive(false);
            return effect;
        }

        private static void EnsureSharedMaterial()
        {
            if (sharedMaterial != null) return;
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = Shader.Find("Unlit/Color");
            if (shader == null) shader = Shader.Find("Standard");
            if (shader != null) sharedMaterial = new Material(shader) { name = "MAT_Aether_MagicalProjectile_Shared" };
        }

        private void Initialize(Vector3 origin, Vector3 target, Color tint, float travelSeconds, float scale)
        {
            if (cachedTransform == null) cachedTransform = transform;
            if (propertyBlock == null) propertyBlock = new MaterialPropertyBlock();
            EnsureSharedMaterial();
            start = origin;
            destination = target + Vector3.up * 0.65f;
            elapsed = 0f;
            duration = Mathf.Clamp(travelSeconds, 0.08f, 1.5f);
            cachedTransform.position = start;
            cachedTransform.localScale = Vector3.one * Mathf.Clamp(scale, 0.08f, 0.8f);
            if (trail != null)
            {
                trail.Clear();
                trail.startWidth = Mathf.Clamp(scale * 0.65f, 0.05f, 0.32f);
                trail.endWidth = 0.015f;
                trail.startColor = tint;
                trail.endColor = new Color(tint.r, tint.g, tint.b, 0f);
            }
            if (cachedRenderer != null)
            {
                cachedRenderer.GetPropertyBlock(propertyBlock);
                propertyBlock.SetColor(BaseColorId, tint);
                propertyBlock.SetColor(ColorId, tint);
                propertyBlock.SetColor(EmissionId, tint * 1.4f);
                cachedRenderer.SetPropertyBlock(propertyBlock);
            }
        }

        private void Update()
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float eased = t * t * (3f - 2f * t);
            Vector3 position = Vector3.LerpUnclamped(start, destination, eased);
            position.y += Mathf.Sin(t * Mathf.PI) * 0.85f;
            cachedTransform.position = position;
            if (elapsed >= duration) ReturnToPool();
        }

        private void ReturnToPool()
        {
            if (trail != null) trail.Clear();
            gameObject.SetActive(false);
            if (Pool.Count < PoolLimit) Pool.Push(this);
            else Destroy(gameObject);
        }

        private void OnDestroy()
        {
            // Shared material is intentionally retained for the application's lifetime.
        }
    }
}
