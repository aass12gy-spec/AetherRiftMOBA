#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;
using AetherRift;

namespace AetherRiftEditor
{
    public static class AetherHeroCatalogFactory
    {
        private const string HeroFolder = "Assets/AetherRift/Data/Heroes";
        private const string AbilityFolder = "Assets/AetherRift/Data/Abilities";

        private sealed class AbilitySeed
        {
            public string id, name, description, trigger;
            public float cooldown, range, cost, radius, coefficient;
            public AetherAbilityKind kind;
            public bool ultimate, passive;
        }

        private sealed class HeroSeed
        {
            public string id, name, lore;
            public AetherHeroRole role;
            public float hp, speed, power, resilience, energy;
            public AbilitySeed[] abilities;
        }

        [MenuItem("Aether Rift/03 - Create Original Hero Catalog", priority = 3)]
        public static void CreateCatalog()
        {
            CreateCatalogInternal(true);
        }

        /// <summary>Generates hero data without modal dialogs for command-line/CI builds.</summary>
        public static void CreateCatalogForBatch()
        {
            CreateCatalogInternal(false);
        }

        private static void CreateCatalogInternal(bool showDialog)
        {
            EnsureFolder("Assets/AetherRift/Data");
            EnsureFolder(HeroFolder);
            EnsureFolder(AbilityFolder);

            HeroSeed[] seeds = BuildSeeds();
            int createdHeroes = 0;
            int createdAbilities = 0;

            foreach (HeroSeed seed in seeds)
            {
                string heroPath = HeroFolder + "/" + seed.id + ".asset";
                AetherHeroDefinition hero = AssetDatabase.LoadAssetAtPath<AetherHeroDefinition>(heroPath);
                if (hero == null)
                {
                    hero = ScriptableObject.CreateInstance<AetherHeroDefinition>();
                    AssetDatabase.CreateAsset(hero, heroPath);
                    createdHeroes++;
                }

                hero.heroId = seed.id;
                hero.displayName = seed.name;
                hero.lore = seed.lore;
                hero.role = seed.role;
                hero.maxHealth = seed.hp;
                hero.baseMoveSpeed = seed.speed;
                hero.arcanePower = seed.power;
                hero.resilience = seed.resilience;
                hero.energyCapacity = seed.energy;
                hero.activeAbilities = new AetherAbilityDefinition[AetherGameConfig.ActiveAbilityCount];

                for (int i = 0; i < seed.abilities.Length; i++)
                {
                    AbilitySeed abilitySeed = seed.abilities[i];
                    string path = AbilityFolder + "/" + abilitySeed.id + ".asset";
                    AetherAbilityDefinition ability = AssetDatabase.LoadAssetAtPath<AetherAbilityDefinition>(path);
                    if (ability == null)
                    {
                        ability = ScriptableObject.CreateInstance<AetherAbilityDefinition>();
                        AssetDatabase.CreateAsset(ability, path);
                        createdAbilities++;
                    }

                    ability.abilityId = abilitySeed.id;
                    ability.displayName = abilitySeed.name;
                    ability.description = abilitySeed.description;
                    ability.animatorTrigger = abilitySeed.trigger;
                    ability.cooldownSeconds = abilitySeed.cooldown;
                    ability.castRange = abilitySeed.range;
                    ability.energyCost = abilitySeed.cost;
                    ability.effectRadius = abilitySeed.radius;
                    ability.arcaneCoefficient = abilitySeed.coefficient;
                    ability.kind = abilitySeed.kind;
                    ability.effect = GetEffect(abilitySeed.id);
                    ability.isUltimate = abilitySeed.ultimate;
                    ability.isPassive = abilitySeed.passive;
                    EditorUtility.SetDirty(ability);

                    if (abilitySeed.passive) hero.passiveAbility = ability;
                    else if (i < AetherGameConfig.ActiveAbilityCount) hero.activeAbilities[i] = ability;
                }

                EditorUtility.SetDirty(hero);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            if (showDialog)
            {
                EditorUtility.DisplayDialog("Aether Rift Hero Catalog",
                    "Catalog ready.\nHeroes: " + seeds.Length +
                    "\nNew hero assets: " + createdHeroes +
                    "\nNew ability assets: " + createdAbilities +
                    "\nEach hero has four active abilities and one passive.\n3D prefabs remain unassigned until final rigged models are imported.", "OK");
            }
        }


        private static AetherAbilityEffect GetEffect(string abilityId)
        {
            switch (abilityId)
            {
                case "sol_pulse": case "solar_crown": case "verdant_bloom": case "heart_of_forest":
                case "tidal_blessing": case "ocean_hymn": case "first_chime": case "daybreak_choir":
                    return AetherAbilityEffect.RestoreAllies;
                case "halo_step": case "gale_shift": case "vine_passage": case "glacial_path":
                case "veil_step": case "river_arc": case "comet_drift": case "echoing_step": case "dusk_shift":
                    return AetherAbilityEffect.Dash;
                default:
                    return AetherAbilityEffect.ArcaneBurst;
            }
        }

        private static HeroSeed[] BuildSeeds()
        {
            return new[]
            {
                Hero("aurion_sol", "Aurion Sol", AetherHeroRole.Guardian, 1480, 4.8f, 112, 72, 520,
                    "A radiant protector who shapes sunlight into barriers and restorative fields.",
                    A("sol_pulse","Sunward Pulse","A bright pulse restores nearby allies.","Cast_1",7,8,55,3,0.8f,AetherAbilityKind.Area),
                    A("halo_step","Halo Step","A short luminous movement that leaves a protective trace.","Cast_2",10,7,60,2,0.6f,AetherAbilityKind.Directional),
                    A("dawn_bastion","Dawn Bastion","Creates a broad ward around a chosen area.","Cast_3",14,9,90,4,1.0f,AetherAbilityKind.GroundTarget),
                    A("solar_crown","Solar Crown","Calls a radiant dome that empowers nearby allies.","Cast_Ultimate",68,11,150,6,1.7f,AetherAbilityKind.Area,true),
                    P("radiant_oath","Radiant Oath","Nearby allies slowly recover a small amount of energy.")),
                Hero("zevra_tempest", "Zevra Tempest", AetherHeroRole.Arcanist, 1040, 5.5f, 145, 34, 650,
                    "A sky scholar who bends stormlight into precise patterns of energy.",
                    A("storm_lattice","Storm Lattice","Places a crackling lattice on the ground.","Cast_1",6,10,65,2.5f,1.0f,AetherAbilityKind.GroundTarget),
                    A("gale_shift","Gale Shift","Dashes in a chosen direction on a gust of wind.","Cast_2",9,8,70,1.5f,0.7f,AetherAbilityKind.Directional),
                    A("skyfall_ring","Skyfall Ring","Summons a ring of harmlessly stylized storm energy.","Cast_3",13,12,95,4.5f,1.2f,AetherAbilityKind.Area),
                    A("tempest_crown","Tempest Crown","Unleashes a large swirling storm field.","Cast_Ultimate",72,13,170,6,2.0f,AetherAbilityKind.Area,true),
                    P("storm_memory","Storm Memory","Casting abilities gradually improves energy recovery.")),
                Hero("sylva_thorn", "Sylva Thorn", AetherHeroRole.Guardian, 1380, 5.0f, 120, 68, 560,
                    "Keeper of the ancient grove, accompanied by leaves and living light.",
                    A("verdant_bloom","Verdant Bloom","Opens a healing bloom at a chosen point.","Cast_1",8,9,60,3,0.9f,AetherAbilityKind.GroundTarget),
                    A("vine_passage","Vine Passage","Moves swiftly along a path of glowing vines.","Cast_2",11,8,65,2,0.75f,AetherAbilityKind.Directional),
                    A("living_canopy","Living Canopy","Raises a protective canopy around allies.","Cast_3",15,10,95,4,1.1f,AetherAbilityKind.Area),
                    A("heart_of_forest","Heart of Forest","Awakens a vast forest sanctuary.","Cast_Ultimate",75,12,165,7,1.8f,AetherAbilityKind.Area,true),
                    P("rooted_grace","Rooted Grace","Standing near nature markers slowly restores energy.")),
                Hero("eira_frost", "Eira Frost", AetherHeroRole.Controller, 1100, 5.1f, 138, 40, 620,
                    "A crystal artisan who shapes frost into elegant geometric constructs.",
                    A("crystal_needle","Crystal Needle","Sends a narrow shard of blue light forward.","Cast_1",5,11,55,1,0.95f,AetherAbilityKind.Directional),
                    A("glacial_path","Glacial Path","Creates a short ice path for rapid repositioning.","Cast_2",10,8,65,2,0.7f,AetherAbilityKind.Directional),
                    A("frozen_prism","Frozen Prism","Places a reflecting prism at a chosen point.","Cast_3",14,10,90,3.5f,1.15f,AetherAbilityKind.GroundTarget),
                    A("aurora_prison","Aurora Prison","Forms a wide aurora dome that slows movement in-game.","Cast_Ultimate",78,12,175,6,1.9f,AetherAbilityKind.Area,true),
                    P("winter_mirror","Winter Mirror","A brief crystal shimmer appears after a successful cast.")),
                Hero("noctis_vey", "Noctis Vey", AetherHeroRole.Striker, 1120, 5.8f, 132, 36, 570,
                    "A quiet wanderer who bends shadows into decoys and quick passages.",
                    A("shade_ripple","Shade Ripple","Sends a wave of violet light across the ground.","Cast_1",6,9,58,2.4f,0.9f,AetherAbilityKind.Directional),
                    A("veil_step","Veil Step","Briefly slips through a nearby shadow.","Cast_2",9,7,62,1.5f,0.7f,AetherAbilityKind.Directional),
                    A("night_orbit","Night Orbit","Creates orbiting lights around the hero.","Cast_3",13,0,80,3,1.0f,AetherAbilityKind.Self),
                    A("eclipse_field","Eclipse Field","Creates a broad eclipse field around a target area.","Cast_Ultimate",70,12,160,5.5f,1.8f,AetherAbilityKind.Area,true),
                    P("umbral_echo","Umbral Echo","The next movement leaves a short-lived visual echo.")),
                Hero("thalor_tide", "Thalor Tide", AetherHeroRole.Support, 1260, 5.1f, 118, 54, 640,
                    "A tide caller whose flowing water forms shields and restorative currents.",
                    A("tidal_blessing","Tidal Blessing","A current restores energy to nearby allies.","Cast_1",8,8,60,3,0.8f,AetherAbilityKind.Area),
                    A("river_arc","River Arc","Moves along a curved stream of water.","Cast_2",10,8,65,2,0.75f,AetherAbilityKind.Directional),
                    A("coral_ward","Coral Ward","Creates a sturdy coral-colored barrier field.","Cast_3",15,9,100,4,1.0f,AetherAbilityKind.GroundTarget),
                    A("ocean_hymn","Ocean Hymn","Summons a large restorative wave around the team.","Cast_Ultimate",80,12,180,6.5f,1.7f,AetherAbilityKind.Area,true),
                    P("deep_resonance","Deep Resonance","Support abilities provide a small energy bonus.")),
                Hero("kael_orbit", "Kael Orbit", AetherHeroRole.Arcanist, 1080, 5.4f, 142, 38, 660,
                    "An astronomer who maps constellations into floating constructs.",
                    A("star_mark","Star Mark","Places a bright star marker at a selected point.","Cast_1",6,10,58,2,0.95f,AetherAbilityKind.GroundTarget),
                    A("comet_drift","Comet Drift","Glides forward inside a comet-shaped light trail.","Cast_2",11,8,72,2,0.8f,AetherAbilityKind.Directional),
                    A("orbiting_spheres","Orbiting Spheres","Summons three rotating spheres of starlight.","Cast_3",14,0,90,3,1.05f,AetherAbilityKind.Self),
                    A("celestial_map","Celestial Map","Draws a large constellation field over the arena.","Cast_Ultimate",76,13,175,6,2.0f,AetherAbilityKind.Area,true),
                    P("astral_compass","Astral Compass","The hero's next cast briefly highlights its area.")),
                Hero("mira_dawn", "Mira Dawn", AetherHeroRole.Support, 1190, 5.3f, 125, 48, 630,
                    "A dawn singer whose notes become visible waves of warm light.",
                    A("first_chime","First Chime","Sends a small restorative sound wave.","Cast_1",6,8,52,2.5f,0.8f,AetherAbilityKind.Area),
                    A("echoing_step","Echoing Step","Moves quickly and leaves a glowing note behind.","Cast_2",10,7,62,1.7f,0.7f,AetherAbilityKind.Directional),
                    A("chorus_circle","Chorus Circle","Creates a circle that boosts ally movement.","Cast_3",14,10,94,4,1.0f,AetherAbilityKind.GroundTarget),
                    A("daybreak_choir","Daybreak Choir","A broad wave of light passes through the battlefield.","Cast_Ultimate",74,13,165,6,1.8f,AetherAbilityKind.Area,true),
                    P("gentle_cadence","Gentle Cadence","Support casts grant a short movement bonus.")),
                Hero("varya_moon", "Varya Moon", AetherHeroRole.Controller, 1150, 5.0f, 136, 46, 610,
                    "A lunar keeper who creates mirrored zones and moonlit paths.",
                    A("moon_shard","Moon Shard","Launches a crescent of pale blue energy.","Cast_1",6,10,60,1.8f,0.95f,AetherAbilityKind.Directional),
                    A("mirror_gate","Mirror Gate","Places a short-lived mirrored passage.","Cast_2",12,9,72,2,0.7f,AetherAbilityKind.GroundTarget),
                    A("silver_tide","Silver Tide","Expands a wave-shaped lunar field.","Cast_3",15,11,98,4.5f,1.1f,AetherAbilityKind.Area),
                    A("moonlit_domain","Moonlit Domain","Creates a large luminous moon domain.","Cast_Ultimate",82,14,185,7,2.0f,AetherAbilityKind.Area,true),
                    P("lunar_reflection","Lunar Reflection","A faint mirror image follows each ultimate cast.")),
                Hero("ren_solstice", "Ren Solstice", AetherHeroRole.Guardian, 1420, 4.9f, 116, 70, 590,
                    "A quiet sentinel whose solar and lunar sigils keep each other in balance.",
                    A("balance_wave","Balance Wave","Sends out a balanced wave of gold and violet light.","Cast_1",7,9,58,2.8f,0.9f,AetherAbilityKind.Area),
                    A("dusk_shift","Dusk Shift","Shifts a short distance between two light markers.","Cast_2",10,8,68,2,0.7f,AetherAbilityKind.Directional),
                    A("equinox_ward","Equinox Ward","Creates a protective ring around the hero.","Cast_3",15,0,96,4,1.1f,AetherAbilityKind.Self),
                    A("solstice_sanctum","Solstice Sanctum","Summons a large gold-violet sanctuary.","Cast_Ultimate",80,12,180,6.5f,1.9f,AetherAbilityKind.Area,true),
                    P("paired_horizon","Paired Horizon","Alternating ability colors make the next cast brighter."))
            };
        }

        private static HeroSeed Hero(string id, string name, AetherHeroRole role,
            float hp, float speed, float power, float resilience, float energy, string lore,
            AbilitySeed a1, AbilitySeed a2, AbilitySeed a3, AbilitySeed ultimate, AbilitySeed passive)
        {
            return new HeroSeed
            {
                id = id, name = name, lore = lore, role = role, hp = hp, speed = speed,
                power = power, resilience = resilience, energy = energy,
                abilities = new[] { a1, a2, a3, ultimate, passive }
            };
        }

        private static AbilitySeed A(string id, string name, string desc, string trigger, float cd,
            float range, float cost, float radius, float coefficient, AetherAbilityKind kind, bool ultimate = false)
        {
            return new AbilitySeed
            {
                id = id, name = name, description = desc, trigger = trigger, cooldown = cd,
                range = range, cost = cost, radius = radius, coefficient = coefficient,
                kind = kind, ultimate = ultimate, passive = false
            };
        }

        private static AbilitySeed P(string id, string name, string desc)
        {
            return new AbilitySeed
            {
                id = id, name = name, description = desc, trigger = string.Empty, cooldown = 0,
                range = 0, cost = 0, radius = 0, coefficient = 0,
                kind = AetherAbilityKind.Self, ultimate = false, passive = true
            };
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            string leaf = Path.GetFileName(path);
            if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, leaf);
        }
    }
}
#endif
