using UnityEngine;

namespace AetherRift
{
    /// <summary>Creates three minions per lane for both teams at a steady offline wave interval.</summary>
    public sealed class AetherMinionWaveSpawner : MonoBehaviour
    {
        [SerializeField, Min(5f)] private float waveInterval = 28f;
        [SerializeField, Min(1)] private int minionsPerLane = 3;
        [SerializeField] private Material azureMaterial;
        [SerializeField] private Material crimsonMaterial;
        [SerializeField] private float minionHealth = 360f;
        [SerializeField] private float minionPower = 38f;
        private float nextWaveTime;
        private Transform spawnedRoot;

        public void ConfigureMaterials(Material azure, Material crimson)
        {
            azureMaterial = azure;
            crimsonMaterial = crimson;
        }

        private void Start()
        {
            spawnedRoot = new GameObject("Spawned Minion Waves").transform;
            spawnedRoot.SetParent(transform, false);
            SpawnAllLanes();
            nextWaveTime = Time.time + waveInterval;
        }

        private void Update()
        {
            if (AetherMatchManager.Instance != null && AetherMatchManager.Instance.IsMatchOver) return;
            if (Time.time < nextWaveTime) return;
            SpawnAllLanes();
            nextWaveTime = Time.time + waveInterval;
        }

        private void SpawnAllLanes()
        {
            for (int lane = 0; lane < AetherLaneRoute.LaneCount; lane++)
            {
                SpawnTeamWave(AetherTeam.Azure, lane);
                SpawnTeamWave(AetherTeam.Crimson, lane);
            }
        }

        private void SpawnTeamWave(AetherTeam team, int lane)
        {
            for (int i = 0; i < minionsPerLane; i++)
            {
                Vector3 position = AetherLaneRoute.GetSpawn(team, lane, i) + new Vector3(0f, 0f, (i - 1) * 1.4f);
                GameObject unit = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                unit.name = team + " | Lane " + lane + " | Minion " + (i + 1);
                unit.transform.SetParent(spawnedRoot, true);
                unit.transform.position = position;
                unit.transform.localScale = new Vector3(0.72f, 0.9f, 0.72f);
                Renderer renderer = unit.GetComponent<Renderer>();
                Material material = team == AetherTeam.Azure ? azureMaterial : crimsonMaterial;
                if (material != null) renderer.sharedMaterial = material;
                AetherUnitVitals vitals = unit.AddComponent<AetherUnitVitals>();
                vitals.Configure(team, AetherUnitKind.Minion, minionHealth, 12f, minionPower, 2.1f, 1.45f);
                AetherBotBrain brain = unit.AddComponent<AetherBotBrain>();
                brain.LaneIndex = lane;
                brain.SetDifficulty(AetherMatchManager.Instance != null ? AetherMatchManager.Instance.Difficulty : AetherDifficulty.Normal);
            }
        }
    }
}
