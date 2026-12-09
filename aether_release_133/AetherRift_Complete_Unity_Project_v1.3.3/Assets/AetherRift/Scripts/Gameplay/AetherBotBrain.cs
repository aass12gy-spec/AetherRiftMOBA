using UnityEngine;

namespace AetherRift
{
    /// <summary>Offline lane AI for allied and opposing MOBA bots; no networking dependency.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(AetherUnitVitals))]
    public sealed class AetherBotBrain : MonoBehaviour
    {
        [SerializeField, Range(0, 2)] private int laneIndex = 1;
        [SerializeField, Min(0.5f)] private float moveSpeed = 4.8f;
        [SerializeField, Min(1f)] private float targetSearchRadius = 12f;
        [SerializeField, Min(0.1f)] private float thinkInterval = 0.28f;

        private AetherUnitVitals self;
        private AetherUnitVitals target;
        private int waypointIndex;
        private float nextThinkTime;
        private float scaledMoveSpeed;
        private AetherHeroAnimationBridge animationBridge;
        private AetherAbilityController abilityController;
        private AetherNavigationMotor navigationMotor;
        private float aiFactor = 1f;
        private float nextAbilityDecisionTime;
        private float nextSupportDecisionTime;
        private AetherHeroDefinition heroDefinition;
        private int teamSlot = -1;
        private AetherBotDirective currentDirective = AetherBotDirective.LaneAdvance;
        private readonly Collider[] targetBuffer = new Collider[64];

        public int TeamSlot => teamSlot;
        public AetherBotDirective CurrentDirective => currentDirective;
        public void SetTeamSlot(int value) { teamSlot = Mathf.Clamp(value, 0, AetherGameConfig.TeamSize - 1); }

        public int LaneIndex { get => laneIndex; set => laneIndex = Mathf.Clamp(value, 0, 2); }
        public void SetBaseMoveSpeed(float value) { moveSpeed = Mathf.Max(0.5f, value); scaledMoveSpeed = moveSpeed; }

        private void Awake()
        {
            self = GetComponent<AetherUnitVitals>();
            animationBridge = GetComponentInChildren<AetherHeroAnimationBridge>();
            abilityController = GetComponent<AetherAbilityController>();
            navigationMotor = GetComponent<AetherNavigationMotor>();
            if (navigationMotor == null) navigationMotor = gameObject.AddComponent<AetherNavigationMotor>();
            AetherHeroRuntimeSetup runtimeSetup = GetComponent<AetherHeroRuntimeSetup>();
            if (runtimeSetup != null) heroDefinition = runtimeSetup.Definition;
            scaledMoveSpeed = moveSpeed;
        }

        public void SetDifficulty(AetherDifficulty difficulty)
        {
            aiFactor = AetherGameConfig.GetAIFactor(difficulty);
            scaledMoveSpeed = moveSpeed * Mathf.Lerp(0.88f, 1.10f, (aiFactor - 0.72f) / 0.70f);
        }

        private void Update()
        {
            if (animationBridge == null) animationBridge = GetComponentInChildren<AetherHeroAnimationBridge>(true);
            if (self == null || !self.IsAlive) return;
            if (heroDefinition == null)
            {
                AetherHeroRuntimeSetup runtimeSetup = GetComponent<AetherHeroRuntimeSetup>();
                if (runtimeSetup != null) heroDefinition = runtimeSetup.Definition;
            }
            TrySupportAbility();

            if (self.UnitKind == AetherUnitKind.Hero && self.Health01 < 0.22f)
            {
                Vector3 retreatPoint = AetherLaneRoute.GetSpawn(self.Team, laneIndex, 1);
                retreatPoint.y = transform.position.y;
                if (FlatDistance(transform.position, retreatPoint) < 5f) self.Heal(12f * Time.deltaTime);
                else MoveTowards(retreatPoint);
                return;
            }

            if (Time.time >= nextThinkTime)
            {
                target = FindTarget();
                nextThinkTime = Time.time + thinkInterval;
            }

            if (target != null && target.IsAlive)
            {
                float distance = FlatDistance(transform.position, target.transform.position);
                TryCastAbility(distance);
                if (distance <= self.BasicRange)
                {
                    self.TryBasicAttack(target);
                    Face(target.transform.position);
                    UpdateAnimation(0f);
                    return;
                }
                MoveTowards(target.transform.position);
                return;
            }

            Vector3 waypoint = AetherLaneRoute.GetWaypoint(self.Team, laneIndex, waypointIndex);
            if (FlatDistance(transform.position, waypoint) < 2.4f && waypointIndex < 6)
            {
                waypointIndex++;
                waypoint = AetherLaneRoute.GetWaypoint(self.Team, laneIndex, waypointIndex);
            }

            Vector3 tacticalDestination;
            AetherBotDirective tacticalDirective;
            AetherTeamTactics tactics = AetherTeamTactics.Instance;
            if (tactics != null && tactics.TryGetDirective(this, out tacticalDestination, out tacticalDirective))
            {
                currentDirective = tacticalDirective;
                MoveTowards(tacticalDestination);
                return;
            }
            currentDirective = AetherBotDirective.LaneAdvance;
            MoveTowards(waypoint);
        }

        private void TryCastAbility(float distance)
        {
            if (abilityController == null || Time.time < nextAbilityDecisionTime) return;
            nextAbilityDecisionTime = Time.time + Mathf.Lerp(3.0f, 1.25f, Mathf.InverseLerp(0.72f, 1.42f, aiFactor));
            if (Random.value > Mathf.Clamp01(0.24f * aiFactor)) return;

            // Try an ally-centered cast for restorative abilities, otherwise cast toward the enemy.
            for (int slot = AetherGameConfig.ActiveAbilityCount - 1; slot >= 0; slot--)
            {
                AetherAbilityDefinition ability = abilityController.GetAbility(slot);
                if (ability == null) continue;
                if (ability.effect == AetherAbilityEffect.RestoreAllies)
                {
                    AetherUnitVitals ally = FindLowestHealthAlly(ability.castRange);
                    if (ally != null && abilityController.TryCast(slot, ally.transform.position)) return;
                    continue;
                }
                if (ability.kind != AetherAbilityKind.Self && distance > ability.castRange * 0.92f) continue;
                Vector3 point = ability.kind == AetherAbilityKind.Self ? transform.position : target.transform.position;
                if (abilityController.TryCast(slot, point)) return;
            }
        }

        private void TrySupportAbility()
        {
            if (abilityController == null || Time.time < nextSupportDecisionTime) return;
            nextSupportDecisionTime = Time.time + Mathf.Lerp(3.8f, 1.8f, Mathf.InverseLerp(0.72f, 1.42f, aiFactor));
            for (int slot = AetherGameConfig.ActiveAbilityCount - 1; slot >= 0; slot--)
            {
                AetherAbilityDefinition ability = abilityController.GetAbility(slot);
                if (ability == null || ability.effect != AetherAbilityEffect.RestoreAllies) continue;
                AetherUnitVitals ally = FindLowestHealthAlly(ability.castRange);
                if (ally == null || ally.Health01 > 0.82f) continue;
                if (Random.value <= Mathf.Clamp01(0.35f * aiFactor) && abilityController.TryCast(slot, ally.transform.position)) return;
            }
        }

        private AetherUnitVitals FindLowestHealthAlly(float range)
        {
            int hitCount = Physics.OverlapSphereNonAlloc(transform.position, Mathf.Max(2f, range), targetBuffer, Physics.AllLayers, QueryTriggerInteraction.Collide);
            AetherUnitVitals best = null;
            float lowestHealth = 0.83f;
            for (int i = 0; i < hitCount; i++)
            {
                AetherUnitVitals candidate = targetBuffer[i] != null ? targetBuffer[i].GetComponentInParent<AetherUnitVitals>() : null;
                if (candidate == null || !candidate.IsAlive || candidate.Team != self.Team) continue;
                if (candidate.Health01 < lowestHealth)
                {
                    lowestHealth = candidate.Health01;
                    best = candidate;
                }
            }
            return best;
        }

        private AetherUnitVitals FindTarget()
        {
            int hitCount = Physics.OverlapSphereNonAlloc(transform.position, targetSearchRadius, targetBuffer, Physics.AllLayers, QueryTriggerInteraction.Collide);
            AetherUnitVitals best = null;
            float bestDistance = float.MaxValue;
            for (int i = 0; i < hitCount; i++)
            {
                AetherUnitVitals candidate = targetBuffer[i] != null ? targetBuffer[i].GetComponentInParent<AetherUnitVitals>() : null;
                if (candidate == null || candidate == self || !candidate.IsAlive || candidate.Team == self.Team ||
                    (candidate.Team == AetherTeam.Neutral && candidate.UnitKind != AetherUnitKind.Neutral))
                    continue;
                float distance = FlatDistance(transform.position, candidate.transform.position);
                float priority = candidate.UnitKind == AetherUnitKind.Hero ? 0.8f :
                    candidate.UnitKind == AetherUnitKind.Minion ? 1f :
                    candidate.UnitKind == AetherUnitKind.Tower ? 1.15f :
                    candidate.UnitKind == AetherUnitKind.Neutral ? 1.30f : 1.25f;
                float score = distance * priority;
                if (score < bestDistance) { bestDistance = score; best = candidate; }
            }
            return best;
        }

        private void MoveTowards(Vector3 destination)
        {
            Vector3 flat = destination - transform.position;
            flat.y = 0f;
            if (flat.sqrMagnitude < 0.04f) { UpdateAnimation(0f); return; }
            Vector3 direction = navigationMotor != null ? navigationMotor.GetSteeredDirection(flat.normalized) : flat.normalized;
            transform.position += direction * scaledMoveSpeed * Time.deltaTime;
            Face(transform.position + direction);
            UpdateAnimation(scaledMoveSpeed);
        }

        private void Face(Vector3 point)
        {
            Vector3 direction = point - transform.position;
            direction.y = 0f;
            if (direction.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(direction), 12f * Time.deltaTime);
        }

        private void UpdateAnimation(float speed)
        {
            if (animationBridge != null) animationBridge.SetLocomotion(speed);
        }

        private static float FlatDistance(Vector3 a, Vector3 b)
        {
            a.y = 0f; b.y = 0f;
            return Vector3.Distance(a, b);
        }
    }
}
