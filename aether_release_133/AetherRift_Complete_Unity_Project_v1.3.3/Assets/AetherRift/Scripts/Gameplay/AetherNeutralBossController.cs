using System;
using System.Collections.Generic;
using UnityEngine;

namespace AetherRift
{
    /// <summary>
    /// Three-phase neutral objective with threat-based targeting, telegraphed attacks,
    /// leash reset, team reward and timed respawn. A single instance is expected per match.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(AetherUnitVitals))]
    public sealed class AetherNeutralBossController : MonoBehaviour
    {
        private const int MaxTargets = 64;
        private const float TargetRefreshSeconds = 0.35f;
        private const float PhaseTwoThreshold = 0.65f;
        private const float PhaseThreeThreshold = 0.30f;

        public static AetherNeutralBossController Active { get; private set; }
        public static event Action<AetherTeam> BossDefeated;
        public static event Action BossRespawned;

        [Header("Awareness")]
        [SerializeField, Min(1f)] private float aggroRadius = 12f;
        [SerializeField, Min(3f)] private float leashRadius = 22f;
        [SerializeField, Min(0.1f)] private float chaseSpeed = 2.35f;
        [SerializeField, Min(0.1f)] private float turnSpeed = 420f;
        [SerializeField, Min(0f)] private float threatDecayPerSecond = 1.5f;

        [Header("Attacks")]
        [SerializeField, Min(0.1f)] private float attackPower = 145f;
        [SerializeField, Min(0.1f)] private float phaseOneInterval = 2.05f;
        [SerializeField, Min(0.1f)] private float phaseTwoInterval = 1.9f;
        [SerializeField, Min(0.1f)] private float phaseThreeInterval = 2.35f;
        [SerializeField, Min(0.1f)] private float phaseOneWindup = 0.48f;
        [SerializeField, Min(0.1f)] private float phaseTwoWindup = 0.72f;
        [SerializeField, Min(0.1f)] private float phaseThreeWindup = 0.92f;
        [SerializeField, Min(0.5f)] private float cleaveRadius = 4.1f;
        [SerializeField, Min(0.5f)] private float shockwaveRadius = 7.2f;
        [SerializeField, Range(0.1f, 3f)] private float phaseTwoDamageMultiplier = 1.12f;
        [SerializeField, Range(0.1f, 3f)] private float phaseThreeDamageMultiplier = 1.42f;

        [Header("Objective Cycle")]
        [SerializeField, Min(1f)] private float respawnDelay = 95f;
        [SerializeField, Min(0f)] private float respawnProtection = 1.5f;
        [SerializeField, Min(0)] private int teamGoldReward = 180;
        [SerializeField, Min(0)] private int teamExperienceReward = 220;

        private readonly Collider[] targetBuffer = new Collider[MaxTargets];
        private readonly HashSet<AetherUnitVitals> affectedTargets = new HashSet<AetherUnitVitals>();
        private readonly Dictionary<AetherUnitVitals, float> threat = new Dictionary<AetherUnitVitals, float>();
        private readonly List<AetherUnitVitals> staleThreat = new List<AetherUnitVitals>();
        private readonly List<KeyValuePair<AetherUnitVitals, float>> threatUpdates = new List<KeyValuePair<AetherUnitVitals, float>>();
        private Renderer[] bossRenderers;
        private bool[] rendererStateBeforeDeath;
        private AetherUnitVitals vitals;
        private AetherUnitVitals currentTarget;
        private AetherUnitVitals telegraphedTarget;
        private Vector3 telegraphPoint;
        private Vector3 homePosition;
        private Quaternion homeRotation;
        private float nextTargetRefresh;
        private float nextAttackTime;
        private float impactTime;
        private float respawnAt;
        private bool telegraphing;
        private bool waitingForRespawn;
        private int phase = 1;
        private int pendingPhase;
        private AetherTeam lastCreditedTeam = AetherTeam.Neutral;

        public AetherUnitVitals Vitals => vitals;
        public int Phase => phase;
        public string PhaseLabel => phase == 1 ? "AWAKENED" : phase == 2 ? "ENRAGED" : "RIFT FRENZY";
        public bool IsTelegraphing => telegraphing;
        public bool IsWaitingForRespawn => waitingForRespawn;
        public float SecondsUntilRespawn => waitingForRespawn ? Mathf.Max(0f, respawnAt - Time.time) : 0f;
        public float RespawnDelay => respawnDelay;

        private void Awake()
        {
            vitals = GetComponent<AetherUnitVitals>();
            homePosition = transform.position;
            homeRotation = transform.rotation;
            bossRenderers = GetComponentsInChildren<Renderer>(true);
            if (Active == null || Active == this) Active = this;
            else Debug.LogWarning("Aether Rift: more than one neutral boss controller is active; HUD tracks the latest one.", this);
        }

        private void OnEnable()
        {
            if (vitals == null) vitals = GetComponent<AetherUnitVitals>();
            if (vitals != null)
            {
                vitals.DamageTaken += HandleDamageTaken;
                vitals.Died += HandleBossDefeated;
                vitals.Revived += HandleBossRevived;
            }
        }

        private void Update()
        {
            if (vitals == null) return;
            if (waitingForRespawn)
            {
                TryRespawn();
                return;
            }
            if (!vitals.IsAlive) return;

            UpdatePhase();
            DecayThreat();
            if (Time.time >= nextTargetRefresh) RefreshTarget();

            if (telegraphing)
            {
                if (Time.time >= impactTime) ResolveTelegraphedAttack();
                return;
            }

            if (currentTarget == null || !currentTarget.IsAlive)
            {
                if (FlatDistance(transform.position, homePosition) > 1.75f) ResetLeash();
                else ReturnHome();
                return;
            }

            if (Vector3.Distance(transform.position, homePosition) > leashRadius)
            {
                ResetLeash();
                return;
            }

            FaceTarget(currentTarget.transform.position);
            float distance = FlatDistance(transform.position, currentTarget.transform.position);
            float attackRange = vitals.BasicRange + (phase == 1 ? 0.6f : 0.2f);
            if (distance > attackRange)
            {
                MoveToward(currentTarget.transform.position);
                return;
            }

            if (Time.time >= nextAttackTime) BeginTelegraphedAttack(currentTarget);
        }

        private void HandleDamageTaken(AetherUnitVitals target, AetherUnitVitals source, float amount, float remaining)
        {
            if (source == null || source.Team == AetherTeam.Neutral || !source.IsAlive || amount <= 0f) return;
            float current;
            threat.TryGetValue(source, out current);
            threat[source] = current + amount * 1.25f + 2f;
        }

        private void RefreshTarget()
        {
            nextTargetRefresh = Time.time + TargetRefreshSeconds;
            if (Vector3.Distance(transform.position, homePosition) > leashRadius) return;
            int count = Physics.OverlapSphereNonAlloc(transform.position, aggroRadius, targetBuffer,
                Physics.AllLayers, QueryTriggerInteraction.Collide);
            for (int i = 0; i < count; i++)
            {
                Collider collider = targetBuffer[i];
                if (collider == null) continue;
                AetherUnitVitals candidate = collider.GetComponentInParent<AetherUnitVitals>();
                if (candidate == null || !candidate.IsAlive || candidate.Team == AetherTeam.Neutral) continue;
                if (!threat.ContainsKey(candidate)) threat.Add(candidate, 1f);
            }

            AetherUnitVitals best = null;
            float bestScore = float.MinValue;
            staleThreat.Clear();
            foreach (KeyValuePair<AetherUnitVitals, float> entry in threat)
            {
                AetherUnitVitals candidate = entry.Key;
                if (candidate == null || !candidate.IsAlive ||
                    FlatDistance(candidate.transform.position, homePosition) > leashRadius)
                {
                    staleThreat.Add(candidate);
                    continue;
                }
                float distance = FlatDistance(transform.position, candidate.transform.position);
                float proximity = Mathf.Max(0f, aggroRadius - distance) * 1.4f;
                float score = entry.Value + proximity;
                if (score > bestScore) { bestScore = score; best = candidate; }
            }
            for (int i = 0; i < staleThreat.Count; i++)
                threat.Remove(staleThreat[i]);
            currentTarget = best;
        }

        private void DecayThreat()
        {
            if (threat.Count == 0 || threatDecayPerSecond <= 0f) return;
            float decay = threatDecayPerSecond * Time.deltaTime;
            staleThreat.Clear();
            threatUpdates.Clear();
            foreach (KeyValuePair<AetherUnitVitals, float> entry in threat)
            {
                if (entry.Key == null || !entry.Key.IsAlive || entry.Value <= decay)
                    staleThreat.Add(entry.Key);
                else
                    threatUpdates.Add(new KeyValuePair<AetherUnitVitals, float>(entry.Key, entry.Value - decay));
            }
            for (int i = 0; i < staleThreat.Count; i++) threat.Remove(staleThreat[i]);
            for (int i = 0; i < threatUpdates.Count; i++) threat[threatUpdates[i].Key] = threatUpdates[i].Value;
        }

        private void UpdatePhase()
        {
            float health = vitals.Health01;
            int desired = health <= PhaseThreeThreshold ? 3 : health <= PhaseTwoThreshold ? 2 : 1;
            if (desired <= phase) return;
            phase = desired;
            Color color = phase == 2 ? new Color(1f, 0.38f, 0.08f, 1f) : new Color(0.88f, 0.12f, 0.42f, 1f);
            AetherAbilityVfxPulse.Spawn(transform.position, phase == 2 ? 8f : 11f, color, 0.9f);
            Debug.Log("Aether Rift Guardian entered phase " + phase + " (" + PhaseLabel + ").", this);
        }

        private void BeginTelegraphedAttack(AetherUnitVitals target)
        {
            if (target == null || !target.IsAlive) return;
            telegraphing = true;
            pendingPhase = phase;
            telegraphedTarget = target;
            float windup;
            Vector3 cuePosition;
            float cueDiameter;
            Color cueColor;
            if (phase == 1)
            {
                windup = phaseOneWindup;
                cuePosition = target.transform.position;
                cueDiameter = 2.5f;
                cueColor = new Color(1f, 0.68f, 0.16f, 1f);
            }
            else if (phase == 2)
            {
                windup = phaseTwoWindup;
                cuePosition = target.transform.position;
                cueDiameter = cleaveRadius * 2f;
                cueColor = new Color(1f, 0.31f, 0.08f, 1f);
            }
            else
            {
                windup = phaseThreeWindup;
                cuePosition = transform.position;
                cueDiameter = shockwaveRadius * 2f;
                cueColor = new Color(0.95f, 0.12f, 0.38f, 1f);
            }
            telegraphPoint = cuePosition;
            impactTime = Time.time + windup;
            float interval = phase == 1 ? phaseOneInterval : phase == 2 ? phaseTwoInterval : phaseThreeInterval;
            nextAttackTime = impactTime + interval;
            AetherAbilityVfxPulse.Spawn(cuePosition, cueDiameter, cueColor, windup);
        }

        private void ResolveTelegraphedAttack()
        {
            telegraphing = false;
            AetherUnitVitals target = telegraphedTarget;
            telegraphedTarget = null;
            if (vitals == null || !vitals.IsAlive) return;

            if (pendingPhase == 1)
            {
                if (target != null && target.IsAlive &&
                    FlatDistance(transform.position, target.transform.position) <= vitals.BasicRange + 1.4f)
                    target.TakeDamage(vitals, attackPower, AetherDamageType.Physical);
                AetherAbilityVfxPulse.Spawn(transform.position, 3.3f, new Color(1f, 0.72f, 0.22f, 1f), 0.38f);
            }
            else if (pendingPhase == 2)
            {
                if (target != null && target.IsAlive)
                    ApplyAreaDamage(telegraphPoint, cleaveRadius, attackPower * phaseTwoDamageMultiplier);
                AetherAbilityVfxPulse.Spawn(telegraphPoint, cleaveRadius * 2f, new Color(1f, 0.3f, 0.05f, 1f), 0.48f);
            }
            else
            {
                ApplyAreaDamage(transform.position, shockwaveRadius, attackPower * phaseThreeDamageMultiplier);
                AetherAbilityVfxPulse.Spawn(transform.position, shockwaveRadius * 2f, new Color(0.9f, 0.08f, 0.36f, 1f), 0.6f);
            }
        }

        private void ApplyAreaDamage(Vector3 center, float radius, float power)
        {
            int count = Physics.OverlapSphereNonAlloc(center, radius, targetBuffer,
                Physics.AllLayers, QueryTriggerInteraction.Collide);
            affectedTargets.Clear();
            for (int i = 0; i < count; i++)
            {
                Collider collider = targetBuffer[i];
                if (collider == null) continue;
                AetherUnitVitals target = collider.GetComponentInParent<AetherUnitVitals>();
                if (target == null || target == vitals || !target.IsAlive ||
                    target.Team == AetherTeam.Neutral || !affectedTargets.Add(target)) continue;
                target.TakeDamage(vitals, power, AetherDamageType.Physical);
            }
            if (count == targetBuffer.Length)
                Debug.LogWarning("Aether Rift Guardian: overlap buffer capacity reached; increase MaxTargets for dense battles.", this);
        }

        private void MoveToward(Vector3 destination)
        {
            Vector3 next = Vector3.MoveTowards(transform.position,
                new Vector3(destination.x, transform.position.y, destination.z), chaseSpeed * Time.deltaTime);
            transform.position = next;
        }

        private void FaceTarget(Vector3 destination)
        {
            Vector3 direction = destination - transform.position;
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.001f) return;
            Quaternion desired = Quaternion.LookRotation(direction.normalized, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, desired, turnSpeed * Time.deltaTime);
        }

        private void ReturnHome()
        {
            if (FlatDistance(transform.position, homePosition) > 0.35f)
            {
                MoveToward(homePosition);
                FaceTarget(homePosition);
            }
        }

        private void ResetLeash()
        {
            threat.Clear();
            currentTarget = null;
            telegraphedTarget = null;
            telegraphing = false;
            phase = 1;
            nextAttackTime = Time.time + 1.25f;
            vitals.RestoreObjectiveHealth();
            ReturnHome();
            AetherAbilityVfxPulse.Spawn(homePosition, 8f, new Color(0.24f, 0.85f, 0.72f, 1f), 0.8f);
        }

        private void HandleBossDefeated(AetherUnitVitals dead, AetherUnitVitals killer)
        {
            if (dead != vitals || waitingForRespawn) return;
            waitingForRespawn = true;
            respawnAt = Time.time + respawnDelay;
            lastCreditedTeam = killer != null ? killer.Team : AetherTeam.Neutral;
            telegraphing = false;
            currentTarget = null;
            telegraphedTarget = null;
            threat.Clear();
            SetBossVisible(false);
            if (lastCreditedTeam != AetherTeam.Neutral) GrantTeamReward(lastCreditedTeam);
            BossDefeated?.Invoke(lastCreditedTeam);
        }

        private void GrantTeamReward(AetherTeam team)
        {
            AetherUnitVitals[] units = FindObjectsByType<AetherUnitVitals>(FindObjectsSortMode.None);
            for (int i = 0; i < units.Length; i++)
            {
                AetherUnitVitals unit = units[i];
                if (unit == null || unit.UnitKind != AetherUnitKind.Hero || unit.Team != team) continue;
                AetherEconomy economy = unit.GetComponent<AetherEconomy>();
                if (economy != null) economy.AddGold(teamGoldReward);
                AetherHeroProgression progression = unit.GetComponent<AetherHeroProgression>();
                if (progression != null) progression.AddExperience(teamExperienceReward);
            }
        }

        private void TryRespawn()
        {
            if (Time.time < respawnAt || vitals == null || !vitals.IsDead) return;
            if (vitals.ReviveNeutralAt(homePosition, homeRotation, respawnProtection))
            {
                waitingForRespawn = false;
                respawnAt = 0f;
                lastCreditedTeam = AetherTeam.Neutral;
                threat.Clear();
                currentTarget = null;
                phase = 1;
                nextAttackTime = Time.time + 1.6f;
            }
        }

        private void HandleBossRevived(AetherUnitVitals revived)
        {
            if (revived != vitals) return;
            SetBossVisible(true);
            AetherAbilityVfxPulse.Spawn(homePosition, 8.5f, new Color(0.25f, 0.86f, 0.78f, 1f), 0.9f);
            BossRespawned?.Invoke();
        }

        private void SetBossVisible(bool visible)
        {
            if (bossRenderers == null || bossRenderers.Length == 0)
                bossRenderers = GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < bossRenderers.Length; i++)
            {
                if (bossRenderers[i] == null) continue;
                if (!visible)
                {
                    if (rendererStateBeforeDeath == null || rendererStateBeforeDeath.Length != bossRenderers.Length)
                        rendererStateBeforeDeath = new bool[bossRenderers.Length];
                    rendererStateBeforeDeath[i] = bossRenderers[i].enabled;
                    bossRenderers[i].enabled = false;
                }
                else
                    bossRenderers[i].enabled = rendererStateBeforeDeath == null || i >= rendererStateBeforeDeath.Length || rendererStateBeforeDeath[i];
            }
        }

        private static float FlatDistance(Vector3 a, Vector3 b)
        {
            a.y = 0f;
            b.y = 0f;
            return Vector3.Distance(a, b);
        }

        private void OnDisable()
        {
            if (vitals != null)
            {
                vitals.DamageTaken -= HandleDamageTaken;
                vitals.Died -= HandleBossDefeated;
                vitals.Revived -= HandleBossRevived;
            }
        }

        private void OnDestroy()
        {
            if (Active == this) Active = null;
        }
    }
}
