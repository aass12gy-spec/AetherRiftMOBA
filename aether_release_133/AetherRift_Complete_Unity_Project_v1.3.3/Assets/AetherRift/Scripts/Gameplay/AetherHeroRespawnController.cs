using System.Collections;
using UnityEngine;

namespace AetherRift
{
    /// <summary>Returns defeated heroes to their team's base after a level-scaled delay.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(AetherUnitVitals))]
    public sealed class AetherHeroRespawnController : MonoBehaviour
    {
        [SerializeField, Min(1f)] private float baseRespawnSeconds = 8f;
        [SerializeField, Min(0f)] private float secondsPerLevel = 0.62f;
        [SerializeField, Min(1f)] private float maximumRespawnSeconds = 20f;
        [SerializeField, Min(0f)] private float spawnProtectionSeconds = 2.25f;

        private AetherUnitVitals vitals;
        private AetherTeam team;
        private int laneIndex = 1;
        private int teamSlot;
        private bool configured;
        private Coroutine respawnRoutine;

        public float LastRespawnDelay { get; private set; }
        public float RemainingRespawnSeconds => respawnRoutine == null ? 0f : Mathf.Max(0f, respawnAtTime - Time.time);
        public bool IsWaitingToRespawn => respawnRoutine != null;
        public bool IsConfigured => configured;
        private float respawnAtTime;

        private void Awake()
        {
            vitals = GetComponent<AetherUnitVitals>();
        }

        public void Configure(AetherTeam newTeam, int lane, int slot)
        {
            if (vitals == null) vitals = GetComponent<AetherUnitVitals>();
            if (vitals != null) vitals.Died -= HandleDeath;
            team = newTeam;
            laneIndex = Mathf.Clamp(lane, 0, AetherLaneRoute.LaneCount - 1);
            teamSlot = Mathf.Clamp(slot, 0, AetherGameConfig.TeamSize - 1);
            configured = vitals != null && vitals.UnitKind == AetherUnitKind.Hero;
            if (configured) vitals.Died += HandleDeath;
        }

        private void HandleDeath(AetherUnitVitals deadUnit, AetherUnitVitals source)
        {
            if (!configured || respawnRoutine != null ||
                (AetherMatchManager.Instance != null && AetherMatchManager.Instance.IsMatchOver)) return;
            AetherHeroProgression progression = GetComponent<AetherHeroProgression>();
            int level = progression != null ? progression.Level : 1;
            LastRespawnDelay = Mathf.Clamp(baseRespawnSeconds + Mathf.Max(0, level - 1) * secondsPerLevel,
                baseRespawnSeconds, maximumRespawnSeconds);
            respawnAtTime = Time.time + LastRespawnDelay;
            respawnRoutine = StartCoroutine(RespawnAfterDelay(LastRespawnDelay));
        }

        private IEnumerator RespawnAfterDelay(float delay)
        {
            yield return new WaitForSeconds(delay);
            respawnRoutine = null;
            respawnAtTime = 0f;
            if (vitals == null || !vitals.IsDead ||
                (AetherMatchManager.Instance != null && AetherMatchManager.Instance.IsMatchOver)) yield break;

            Vector3 spawn = AetherLaneRoute.GetSpawn(team, laneIndex, teamSlot);
            spawn.y = 0f;
            Quaternion facing = Quaternion.LookRotation(team == AetherTeam.Azure ? Vector3.right : Vector3.left);
            vitals.ReviveAt(spawn, facing, spawnProtectionSeconds);
        }

        private void OnDestroy()
        {
            if (vitals != null) vitals.Died -= HandleDeath;
            if (respawnRoutine != null) StopCoroutine(respawnRoutine);
        }
    }
}
