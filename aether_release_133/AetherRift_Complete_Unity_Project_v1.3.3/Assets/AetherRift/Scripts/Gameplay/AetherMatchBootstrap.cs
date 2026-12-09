using UnityEngine;

namespace AetherRift
{
    /// <summary>Builds a local 5v5 match: one player hero, four allied bots and five opposing bots.</summary>
    public sealed class AetherMatchBootstrap : MonoBehaviour
    {
        [SerializeField] private AetherHeroDefinition[] heroRoster = new AetherHeroDefinition[10];
        [SerializeField] private AetherDifficulty difficulty = AetherDifficulty.Normal;
        [SerializeField] private bool spawnLaneWaves = true;
        [SerializeField] private bool spawnDefensiveStructures = true;
        private Material azureMaterial;
        private Material crimsonMaterial;
        private Material azureGlow;
        private Material crimsonGlow;
        private Material arcaneGlow;
        private Transform unitRoot;

        public void ConfigureRoster(AetherHeroDefinition[] roster) { heroRoster = roster; }
        public void ConfigureDifficulty(AetherDifficulty value) { difficulty = value; }

        private AetherHeroDefinition selectedPlayerHero;
        private bool matchStarted;

        private void Start()
        {
            if (heroRoster == null || heroRoster.Length < AetherGameConfig.TeamSize * 2)
            {
                Debug.LogError("Aether Rift: the hero catalog must contain ten definitions before opening hero select.", this);
                return;
            }
            AetherMatchManager waitingManager = GetComponent<AetherMatchManager>();
            if (waitingManager != null) waitingManager.SetPaused(true);
            AetherHeroSelectionScreen.Show(transform, heroRoster, difficulty, OnHeroSelectionConfirmed);
        }

        private void OnHeroSelectionConfirmed(AetherHeroDefinition selectedHero, AetherDifficulty selectedDifficulty)
        {
            if (matchStarted || selectedHero == null) return;
            selectedPlayerHero = selectedHero;
            difficulty = selectedDifficulty;
            StartMatch();
        }

        private void StartMatch()
        {
            if (matchStarted) return;
            matchStarted = true;
            CreateMaterials();
            unitRoot = new GameObject("Runtime Match Units").transform;
            unitRoot.SetParent(transform, false);

            AetherMatchManager manager = GetComponent<AetherMatchManager>();
            if (manager == null) manager = gameObject.AddComponent<AetherMatchManager>();
            manager.SetDifficulty(difficulty);
            manager.SetPaused(false);
            if (GetComponent<AetherTeamTactics>() == null) gameObject.AddComponent<AetherTeamTactics>();

            if (spawnDefensiveStructures) CreateStructures();
            CreateNeutralBoss();
            SpawnHeroTeams();
            if (spawnLaneWaves)
            {
                AetherMinionWaveSpawner waves = gameObject.AddComponent<AetherMinionWaveSpawner>();
                waves.ConfigureMaterials(azureMaterial, crimsonMaterial);
            }

            AetherTeamTactics tactics = GetComponent<AetherTeamTactics>();
            if (tactics != null) tactics.RefreshNow();
        }

        private void SpawnHeroTeams()
        {
            if (heroRoster == null || heroRoster.Length == 0)
            {
                Debug.LogError("Aether Rift: run the Hero Catalog tool before creating a playable match.", this);
                return;
            }

            Transform playerTarget = null;
            for (int i = 0; i < AetherGameConfig.TeamSize * 2; i++)
            {
                AetherTeam team = i < AetherGameConfig.TeamSize ? AetherTeam.Azure : AetherTeam.Crimson;
                int teamSlot = i % AetherGameConfig.TeamSize;
                AetherHeroDefinition definition;
                if (team == AetherTeam.Azure && teamSlot == 0)
                    definition = selectedPlayerHero != null ? selectedPlayerHero : heroRoster[0];
                else
                    definition = GetDistinctBotHero(i);
                if (definition == null) continue;
                int lane = teamSlot == 1 ? 0 : teamSlot == 2 ? 2 : 1;
                Vector3 spawn = AetherLaneRoute.GetSpawn(team, lane, teamSlot);
                spawn.y = 0f;
                GameObject hero = new GameObject((team == AetherTeam.Azure ? "Azure" : "Crimson") + " Hero | " + definition.displayName);
                hero.transform.SetParent(unitRoot, true);
                hero.transform.position = spawn;
                hero.transform.rotation = Quaternion.LookRotation(team == AetherTeam.Azure ? Vector3.right : Vector3.left);

                if (team == AetherTeam.Azure && teamSlot == 0)
                {
                    CharacterController controller = hero.AddComponent<CharacterController>();
                    controller.center = new Vector3(0f, 1.05f, 0f);
                    controller.height = 2.1f;
                    controller.radius = 0.62f;
                }
                else
                {
                    CapsuleCollider collider = hero.AddComponent<CapsuleCollider>();
                    collider.center = new Vector3(0f, 1.05f, 0f);
                    collider.height = 2.1f;
                    collider.radius = 0.62f;
                }

                AetherUnitVitals vitals = hero.AddComponent<AetherUnitVitals>();
                vitals.Configure(team, AetherUnitKind.Hero, definition.maxHealth, definition.resilience,
                    definition.arcanePower * 0.55f, 4.0f, 1.1f);
                AetherHeroRespawnController respawn = hero.AddComponent<AetherHeroRespawnController>();
                respawn.Configure(team, lane, teamSlot);
                hero.AddComponent<AetherCombatFeedback>();
                hero.AddComponent<AetherHeroProgression>();
                AetherEconomy economy = hero.AddComponent<AetherEconomy>();
                if (team == AetherTeam.Azure && teamSlot == 0) hero.AddComponent<AetherTalentSystem>();

                AetherAbilityController abilityController = hero.AddComponent<AetherAbilityController>();
                AetherHeroSkillProgression skillProgression = hero.AddComponent<AetherHeroSkillProgression>();
                skillProgression.Configure(!(team == AetherTeam.Azure && teamSlot == 0));
                AetherHeroModelBinder binder = null;
                if (definition.modelPrefab != null)
                {
                    binder = hero.AddComponent<AetherHeroModelBinder>();
                }
                else
                {
                    AetherHeroPlaceholder.Create(hero.transform, definition.displayName, Vector3.zero,
                        team == AetherTeam.Azure ? azureMaterial : crimsonMaterial,
                        team == AetherTeam.Azure ? azureGlow : crimsonGlow, team == AetherTeam.Azure);
                }
                AetherHeroRuntimeSetup setup = hero.AddComponent<AetherHeroRuntimeSetup>();
                setup.Configure(definition, binder, abilityController);
                hero.AddComponent<AetherAbilityCombatResolver>();

                if (team == AetherTeam.Azure && teamSlot == 0)
                {
                    AetherPlayerController player = hero.AddComponent<AetherPlayerController>();
                    player.SetMoveSpeed(definition.baseMoveSpeed);
                    AetherCanvasHUD hud = hero.AddComponent<AetherCanvasHUD>();
                    hud.Bind(player);
                    hero.AddComponent<AetherSkillUpgradeHUD>();
                    hero.AddComponent<AetherObjectiveHUD>();
                    playerTarget = hero.transform;
                }
                else
                {
                    AetherBotBrain brain = hero.AddComponent<AetherBotBrain>();
                    brain.LaneIndex = lane;
                    brain.SetTeamSlot(teamSlot);
                    brain.SetBaseMoveSpeed(definition.baseMoveSpeed);
                    brain.SetDifficulty(difficulty);
                }
            }

            MobaCameraRig cameraRig = Camera.main != null ? Camera.main.GetComponent<MobaCameraRig>() : null;
            if (cameraRig != null && playerTarget != null) cameraRig.target = playerTarget;
        }

        private AetherHeroDefinition GetDistinctBotHero(int matchSlot)
        {
            if (heroRoster == null || heroRoster.Length == 0) return null;
            int selectedIndex = System.Array.IndexOf(heroRoster, selectedPlayerHero);
            if (selectedIndex < 0) selectedIndex = 0;
            int offset = Mathf.Max(1, matchSlot);
            int index = (selectedIndex + offset) % heroRoster.Length;
            return heroRoster[index];
        }

        private void CreateStructures()
        {
            CreateCore(AetherTeam.Azure, AetherLaneRoute.GetCorePosition(AetherTeam.Azure));
            CreateCore(AetherTeam.Crimson, AetherLaneRoute.GetCorePosition(AetherTeam.Crimson));
            float[] xPositions = { -36f, -19f, 19f, 36f };
            float[] laneZ = { -27f, 0f, 27f };
            for (int lane = 0; lane < laneZ.Length; lane++)
            {
                for (int x = 0; x < xPositions.Length; x++)
                {
                    AetherTeam team = xPositions[x] < 0f ? AetherTeam.Azure : AetherTeam.Crimson;
                    CreateTower(team, lane, xPositions[x], laneZ[lane]);
                }
            }
        }

        private void CreateCore(AetherTeam team, Vector3 position)
        {
            string baseName = team == AetherTeam.Azure ? "Azure Citadel" : "Crimson Citadel";
            GameObject core = new GameObject(team + " | Ancient Core Gameplay Root");
            core.transform.SetParent(unitRoot, true);
            core.transform.position = new Vector3(position.x, 0f, position.z);
            AttachGeneratedVisuals(core.transform, baseName + " |");
            SphereCollider collider = core.AddComponent<SphereCollider>();
            collider.center = new Vector3(0f, 2.8f, 0f);
            collider.radius = 3.4f;
            collider.isTrigger = true;
            AetherUnitVitals vitals = core.AddComponent<AetherUnitVitals>();
            vitals.Configure(team, AetherUnitKind.Core, 6800f, 60f, 0f, 0f, 999f);
            core.AddComponent<AetherCoreController>();
        }

        private void CreateTower(AetherTeam team, int lane, float x, float z)
        {
            int structureIndex = x < 0f ? (x < -25f ? 0 : 1) : (x < 25f ? 2 : 3);
            string visualPrefix = "Tower | lane " + lane + " | " + structureIndex;
            GameObject tower = new GameObject(team + " | Lane " + lane + " | Tower Gameplay Root");
            tower.transform.SetParent(unitRoot, true);
            tower.transform.position = new Vector3(x, 0f, z);
            AttachGeneratedVisuals(tower.transform, visualPrefix);
            SphereCollider collider = tower.AddComponent<SphereCollider>();
            collider.center = new Vector3(0f, 3.0f, 0f);
            collider.radius = 3.2f;
            collider.isTrigger = true;
            AetherUnitVitals vitals = tower.AddComponent<AetherUnitVitals>();
            vitals.Configure(team, AetherUnitKind.Tower, 2600f, 45f, 0f, 0f, 999f);
            tower.AddComponent<AetherTowerController>();
        }

        private void AttachGeneratedVisuals(Transform destination, string namePrefix)
        {
            Transform generated = transform.Find("_GENERATED_ARENA");
            if (generated == null) return;
            for (int i = generated.childCount - 1; i >= 0; i--)
            {
                Transform child = generated.GetChild(i);
                if (child.name.StartsWith(namePrefix, System.StringComparison.Ordinal))
                    child.SetParent(destination, true);
            }
        }

        private void CreateNeutralBoss()
        {
            GameObject boss = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            boss.name = "Neutral | Verdant Rift Guardian";
            boss.transform.SetParent(unitRoot, true);
            boss.transform.position = new Vector3(0f, 2.35f, 13f);
            boss.transform.localScale = new Vector3(2.25f, 2.25f, 2.25f);
            Renderer renderer = boss.GetComponent<Renderer>();
            if (renderer != null) renderer.sharedMaterial = arcaneGlow;

            AetherUnitVitals vitals = boss.AddComponent<AetherUnitVitals>();
            vitals.Configure(AetherTeam.Neutral, AetherUnitKind.Neutral, 4800f, 52f, 145f, 3.8f, 1.9f);
            boss.AddComponent<AetherNeutralBossController>();
        }

        private void CreateMaterials()
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            azureMaterial = new Material(shader) { name = "MAT_Match_Azure", color = new Color(0.12f, 0.42f, 0.72f) };
            crimsonMaterial = new Material(shader) { name = "MAT_Match_Crimson", color = new Color(0.72f, 0.16f, 0.2f) };
            azureGlow = new Material(shader) { name = "MAT_Match_Azure_Glow", color = new Color(0.25f, 0.8f, 1f), enableInstancing = true };
            crimsonGlow = new Material(shader) { name = "MAT_Match_Crimson_Glow", color = new Color(1f, 0.27f, 0.24f), enableInstancing = true };
            arcaneGlow = new Material(shader) { name = "MAT_Match_Arcane_Glow", color = new Color(0.56f, 0.27f, 0.95f), enableInstancing = true };
            SetEmission(azureGlow, new Color(0.1f, 0.55f, 1f));
            SetEmission(crimsonGlow, new Color(0.9f, 0.08f, 0.07f));
            SetEmission(arcaneGlow, new Color(0.38f, 0.08f, 0.95f));
        }

        private static void SetEmission(Material material, Color color)
        {
            if (material != null && material.HasProperty("_EmissionColor"))
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", color);
            }
        }

        private void OnDestroy()
        {
            if (azureMaterial != null) Destroy(azureMaterial);
            if (crimsonMaterial != null) Destroy(crimsonMaterial);
            if (azureGlow != null) Destroy(azureGlow);
            if (crimsonGlow != null) Destroy(crimsonGlow);
            if (arcaneGlow != null) Destroy(arcaneGlow);
        }
    }
}
