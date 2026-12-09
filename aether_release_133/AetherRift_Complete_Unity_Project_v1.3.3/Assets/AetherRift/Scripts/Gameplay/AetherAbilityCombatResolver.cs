using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace AetherRift
{
    /// <summary>Resolves cast requests and applies area, restorative and movement effects.</summary>
    [DisallowMultipleComponent]
    public sealed class AetherAbilityCombatResolver : MonoBehaviour
    {
        private const int MaxOverlapResults = 64;
        private readonly Collider[] overlapBuffer = new Collider[MaxOverlapResults];
        private readonly HashSet<AetherUnitVitals> affected = new HashSet<AetherUnitVitals>();
        private AetherAbilityController controller;
        private AetherHeroDefinition definition;
        private AetherUnitVitals selfVitals;
        private bool subscribed;

        private void Awake()
        {
            controller = GetComponent<AetherAbilityController>();
            selfVitals = GetComponent<AetherUnitVitals>();
            AetherHeroRuntimeSetup setup = GetComponent<AetherHeroRuntimeSetup>();
            if (setup != null) definition = setup.Definition;
            SubscribeIfReady();
        }

        private void Update()
        {
            if (controller == null) controller = GetComponent<AetherAbilityController>();
            SubscribeIfReady();
            if (definition == null)
            {
                AetherHeroRuntimeSetup setup = GetComponent<AetherHeroRuntimeSetup>();
                if (setup != null) definition = setup.Definition;
            }
        }

        private void SubscribeIfReady()
        {
            if (controller == null || subscribed) return;
            controller.AbilityCastRequested += ResolveCast;
            subscribed = true;
        }

        private void ResolveCast(AetherAbilityDefinition ability, Vector3 aimPoint)
        {
            if (ability == null || (selfVitals != null && !selfVitals.IsAlive)) return;

            float radius = Mathf.Max(ability.effectRadius, ability.kind == AetherAbilityKind.Directional ? 2.2f : 0.8f);
            Vector3 origin = controller != null
                ? controller.VisualEffectOrigin.position
                : transform.position + Vector3.up * 1.05f;
            if (ability.kind == AetherAbilityKind.Self) aimPoint = transform.position;

            if (ability.effect == AetherAbilityEffect.Dash)
            {
                Vector3 direction = aimPoint - transform.position;
                direction.y = 0f;
                if (direction.sqrMagnitude > 0.01f)
                {
                    float distance = Mathf.Min(3.0f, ability.castRange * 0.4f, direction.magnitude);
                    Vector3 displacement = direction.normalized * distance;
                    CharacterController characterController = GetComponent<CharacterController>();
                    if (characterController != null && characterController.enabled)
                        characterController.Move(displacement);
                    else transform.position += displacement;
                    transform.rotation = Quaternion.LookRotation(direction.normalized);
                }
                aimPoint = transform.position;
            }
            else if (ability.showTravelEffect && ability.kind != AetherAbilityKind.Self)
            {
                Color projectileColor = ability.effect == AetherAbilityEffect.RestoreAllies
                    ? new Color(0.22f, 1f, 0.62f, 1f)
                    : new Color(0.62f, 0.34f, 1f, 1f);
                float travelTime = Mathf.Clamp(ability.castDuration, 0.08f, 1.2f);
                AetherAbilityProjectileVfx.Spawn(origin, aimPoint, projectileColor, travelTime, ability.projectileScale);
            }

            float impactDelay = ability.effect == AetherAbilityEffect.Dash
                ? 0.06f
                : Mathf.Clamp(ability.castDuration, 0.08f, 1.2f);
            StartCoroutine(ResolveAtImpact(ability, aimPoint, radius, impactDelay));
        }

        private IEnumerator ResolveAtImpact(AetherAbilityDefinition ability, Vector3 aimPoint, float radius, float delay)
        {
            if (delay > 0f) yield return new WaitForSeconds(delay);
            if (ability == null || (selfVitals != null && !selfVitals.IsAlive)) yield break;

            SpawnGroundPulse(aimPoint, radius, ability);
            if (ability.visualEffectPrefab != null)
            {
                Quaternion facing = Quaternion.LookRotation((aimPoint - transform.position).sqrMagnitude > 0.001f
                    ? (aimPoint - transform.position).normalized : Vector3.forward, Vector3.up);
                GameObject impact = Instantiate(ability.visualEffectPrefab, aimPoint, facing);
                if (ability.effectLifetime > 0f) Destroy(impact, ability.effectLifetime);
            }

            int hitCount = Physics.OverlapSphereNonAlloc(aimPoint, radius, overlapBuffer,
                Physics.AllLayers, QueryTriggerInteraction.Collide);
            affected.Clear();
            float power = definition != null ? definition.arcanePower : 80f;
            float rankScale = controller != null ? controller.GetPowerScale(ability) : 1f;
            float effectPower = power * Mathf.Max(0.2f, ability.arcaneCoefficient) * rankScale;

            for (int i = 0; i < hitCount; i++)
            {
                Collider hit = overlapBuffer[i];
                if (hit == null) continue;
                AetherUnitVitals target = hit.GetComponentInParent<AetherUnitVitals>();
                if (target == null || !target.IsAlive || !affected.Add(target)) continue;
                if (ability.effect == AetherAbilityEffect.RestoreAllies)
                {
                    if (selfVitals == null || target.Team != selfVitals.Team) continue;
                    target.Heal(Mathf.Max(30f, effectPower));
                }
                else
                {
                    if (selfVitals == null || target.Team == selfVitals.Team ||
                        (target.Team == AetherTeam.Neutral && target.UnitKind != AetherUnitKind.Neutral)) continue;
                    target.TakeDamage(selfVitals, effectPower, AetherDamageType.Arcane);
                }
            }

            if (hitCount == overlapBuffer.Length)
                Debug.LogWarning("Aether Rift: ability overlap buffer reached capacity; increase MaxOverlapResults if battle density requires it.", this);
        }

        private static void SpawnGroundPulse(Vector3 point, float radius, AetherAbilityDefinition ability)
        {
            Color color = ability.effect == AetherAbilityEffect.RestoreAllies
                ? new Color(0.18f, 0.9f, 0.48f, 1f)
                : ability.effect == AetherAbilityEffect.Dash
                    ? new Color(0.12f, 0.78f, 1f, 1f)
                    : new Color(0.58f, 0.32f, 1f, 1f);
            float diameter = Mathf.Clamp(radius * 1.35f, 1.4f, 10f);
            AetherAbilityVfxPulse.Spawn(point, diameter, color, Mathf.Max(0.35f, ability.effectLifetime));
        }

        private void OnDestroy()
        {
            if (controller != null && subscribed) controller.AbilityCastRequested -= ResolveCast;
        }
    }
}
