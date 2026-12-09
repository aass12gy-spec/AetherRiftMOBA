using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace AetherRift
{
    /// <summary>
    /// Builds the first 3D environment blockout: three lanes, river crossings,
    /// two bases, defensive towers, jungle pockets, a neutral objective and spawn pads.
    /// Replace the procedural placeholders with licensed final art as production advances.
    /// </summary>
    public sealed class AetherArenaGenerator : MonoBehaviour
    {
        [Header("Arena dimensions")]
        [Min(60f)] public float arenaLength = 116f;
        [Min(60f)] public float arenaWidth = 88f;
        [Range(32, 160)] public int terrainResolution = 96;
        [Range(0, 200)] public int treeCount = 74;
        [Range(0, 200)] public int rockCount = 54;
        public bool includeSpawnShowcases = true;
        public int randomSeed = 90210;

        [Header("Generated materials")]
        public Color terrainColor = new Color(0.20f, 0.30f, 0.24f);
        public Color laneColor = new Color(0.39f, 0.39f, 0.37f);
        public Color riverColor = new Color(0.035f, 0.31f, 0.39f);
        public Color azureColor = new Color(0.10f, 0.72f, 1.00f);
        public Color crimsonColor = new Color(1.00f, 0.20f, 0.24f);
        public Color arcaneColor = new Color(0.48f, 0.26f, 1.00f);

        private Transform generatedRoot;
        private Material terrainMat, laneMat, riverMat, foliageMat, foliageLightMat;
        private Material stoneMat, stoneLightMat, azureMat, crimsonMat, arcaneMat, crystalMat;

        public void GeneratePreview()
        {
            ClearGenerated();
            Random.InitState(randomSeed);
            generatedRoot = new GameObject("_GENERATED_ARENA").transform;
            generatedRoot.SetParent(transform, false);
            CreateMaterials();
            BuildTerrain();
            BuildLanesAndRiver();
            BuildBridges();
            BuildBasesAndTowers();
            BuildJungle();
            BuildNeutralObjective();
            if (includeSpawnShowcases) BuildSpawnShowcases();
            BuildAtmosphere();
        }

        public void ClearGenerated()
        {
            Transform old = transform.Find("_GENERATED_ARENA");
            if (old != null)
            {
#if UNITY_EDITOR
                if (!Application.isPlaying) DestroyImmediate(old.gameObject);
                else Destroy(old.gameObject);
#else
                Destroy(old.gameObject);
#endif
            }
        }

        private void CreateMaterials()
        {
            terrainMat = MakeMaterial("MAT_Terrain_Moss", terrainColor, 0.02f, Color.black);
            laneMat = MakeMaterial("MAT_Ancient_Path", laneColor, 0.32f, new Color(0.10f, 0.08f, 0.05f) * 0.05f);
            riverMat = MakeMaterial("MAT_Azure_Water", riverColor, 0.80f, new Color(0.02f, 0.26f, 0.38f) * 0.42f);
            foliageMat = MakeMaterial("MAT_Foliage_Deep", new Color(0.075f, 0.22f, 0.16f), 0.05f, Color.black);
            foliageLightMat = MakeMaterial("MAT_Foliage_Light", new Color(0.16f, 0.34f, 0.20f), 0.05f, Color.black);
            stoneMat = MakeMaterial("MAT_Ancient_Stone", new Color(0.25f, 0.27f, 0.29f), 0.28f, Color.black);
            stoneLightMat = MakeMaterial("MAT_Stone_Edge", new Color(0.44f, 0.43f, 0.39f), 0.32f, Color.black);
            azureMat = MakeMaterial("MAT_Azure_Team", azureColor, 0.42f, azureColor * 0.36f);
            crimsonMat = MakeMaterial("MAT_Crimson_Team", crimsonColor, 0.42f, crimsonColor * 0.30f);
            arcaneMat = MakeMaterial("MAT_Arcane_Violet", arcaneColor, 0.55f, arcaneColor * 0.42f);
            crystalMat = MakeMaterial("MAT_Crystal_Glow", new Color(0.36f, 0.86f, 1f), 0.16f, new Color(0.12f, 0.64f, 1f) * 1.1f);
        }

        private Material MakeMaterial(string assetName, Color color, float smoothness, Color emission)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            Material mat = new Material(shader) { name = assetName, color = color, enableInstancing = true };
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smoothness);
            if (emission.maxColorComponent > 0.001f && mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emission);
            }
            return SaveMaterial(mat, assetName);
        }

        private Material SaveMaterial(Material material, string assetName)
        {
#if UNITY_EDITOR
            if (!Application.isPlaying)
            {
                const string folder = "Assets/AetherRift/Generated/Materials";
                EnsureFolder("Assets/AetherRift/Generated");
                EnsureFolder(folder);
                string path = folder + "/" + assetName + ".mat";
                Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (existing != null)
                {
                    existing.CopyPropertiesFromMaterial(material);
                    DestroyImmediate(material);
                    EditorUtility.SetDirty(existing);
                    return existing;
                }
                AssetDatabase.CreateAsset(material, path);
            }
#endif
            return material;
        }

        private void BuildTerrain()
        {
            int resolution = Mathf.Clamp(terrainResolution, 32, 160);
            var mesh = new Mesh { name = "Aether_Rift_Terrain_Procedural" };
            mesh.indexFormat = resolution * resolution > 65000
                ? UnityEngine.Rendering.IndexFormat.UInt32
                : UnityEngine.Rendering.IndexFormat.UInt16;
            var vertices = new Vector3[resolution * resolution];
            var uv = new Vector2[vertices.Length];
            var triangles = new int[(resolution - 1) * (resolution - 1) * 6];
            for (int z = 0; z < resolution; z++)
            {
                for (int x = 0; x < resolution; x++)
                {
                    float u = x / (float)(resolution - 1);
                    float v = z / (float)(resolution - 1);
                    float wx = (u - 0.5f) * arenaLength;
                    float wz = (v - 0.5f) * arenaWidth;
                    float broad = Mathf.PerlinNoise((wx + randomSeed) * 0.027f, (wz + randomSeed) * 0.027f);
                    float detail = Mathf.PerlinNoise((wx + 240f) * 0.085f, (wz - 120f) * 0.085f);
                    float riverFlatten = Mathf.Clamp01(Mathf.Abs(wx) / 11f);
                    float y = (broad - 0.48f) * 2.0f * riverFlatten + (detail - 0.5f) * 0.36f;
                    vertices[z * resolution + x] = new Vector3(wx, y, wz);
                    uv[z * resolution + x] = new Vector2(u * 7f, v * 7f);
                }
            }
            int t = 0;
            for (int z = 0; z < resolution - 1; z++)
            {
                for (int x = 0; x < resolution - 1; x++)
                {
                    int i = z * resolution + x;
                    triangles[t++] = i; triangles[t++] = i + resolution; triangles[t++] = i + 1;
                    triangles[t++] = i + 1; triangles[t++] = i + resolution; triangles[t++] = i + resolution + 1;
                }
            }
            mesh.vertices = vertices;
            mesh.uv = uv;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            mesh = SaveMesh(mesh, "Aether_Rift_Terrain");
            var ground = new GameObject("Terrain | sculpted base");
            ground.transform.SetParent(generatedRoot, false);
            ground.AddComponent<MeshFilter>().sharedMesh = mesh;
            ground.AddComponent<MeshRenderer>().sharedMaterial = terrainMat;
            ground.AddComponent<MeshCollider>().sharedMesh = mesh;
        }

        private void BuildLanesAndRiver()
        {
            float[] laneZ = { -27f, 0f, 27f };
            string[] names = { "Top", "Mid", "Bottom" };
            for (int i = 0; i < laneZ.Length; i++)
            {
                var points = new List<Vector3>
                {
                    new Vector3(-55f, 0.43f, laneZ[i] - 2f),
                    new Vector3(-33f, 0.42f, laneZ[i]),
                    new Vector3(-13f, 0.42f, laneZ[i] + (i == 1 ? 0f : 1.6f)),
                    new Vector3(13f, 0.42f, laneZ[i] - (i == 1 ? 0f : 1.6f)),
                    new Vector3(33f, 0.42f, laneZ[i]),
                    new Vector3(55f, 0.43f, laneZ[i] + 2f)
                };
                CreateRibbon("Lane | " + names[i], points, 7.6f, laneMat);
                CreateRibbon("Lane rune edge | " + names[i], points, 0.28f, stoneLightMat, 0.10f);
                for (int p = 1; p < points.Count - 1; p++)
                {
                    Vector3 marker = Vector3.Lerp(points[p], points[p + 1], 0.5f);
                    CreatePrimitive("Lane marker", PrimitiveType.Cube, marker + Vector3.up * 0.10f,
                        new Vector3(1.1f, 0.10f, 0.18f), (i == 1) ? crystalMat : stoneLightMat, Quaternion.identity);
                }
            }

            var river = new List<Vector3>
            {
                new Vector3(0f, 0.10f, -45f), new Vector3(1.3f, 0.10f, -27f),
                new Vector3(-0.6f, 0.10f, -10f), new Vector3(0.9f, 0.10f, 10f),
                new Vector3(-1.2f, 0.10f, 28f), new Vector3(0f, 0.10f, 45f)
            };
            CreateRibbon("The Luminous Divide | river", river, 8.8f, riverMat);
            CreateRibbon("Riverbank | west", ShiftRiver(river, -1f, -5.2f), 0.42f, stoneMat, 0.25f);
            CreateRibbon("Riverbank | east", ShiftRiver(river, 1f, 5.2f), 0.42f, stoneMat, 0.25f);
        }

        private List<Vector3> ShiftRiver(List<Vector3> source, float side, float zOffset)
        {
            var result = new List<Vector3>(source.Count);
            foreach (Vector3 p in source) result.Add(new Vector3(p.x + side * 0.7f, p.y + 0.12f, p.z + zOffset));
            return result;
        }

        private void CreateRibbon(string objectName, List<Vector3> points, float width, Material material, float yLift = 0f)
        {
            var vertices = new List<Vector3>();
            var uv = new List<Vector2>();
            var triangles = new List<int>();
            for (int i = 0; i < points.Count; i++)
            {
                Vector3 forward = i == points.Count - 1 ? points[i] - points[i - 1] : points[i + 1] - points[i];
                Vector3 side = Vector3.Cross(Vector3.up, forward.normalized).normalized * (width * 0.5f);
                Vector3 center = points[i] + Vector3.up * yLift;
                vertices.Add(center - side);
                vertices.Add(center + side);
                uv.Add(new Vector2(0f, i));
                uv.Add(new Vector2(1f, i));
                if (i < points.Count - 1)
                {
                    int index = i * 2;
                    triangles.Add(index); triangles.Add(index + 2); triangles.Add(index + 1);
                    triangles.Add(index + 1); triangles.Add(index + 2); triangles.Add(index + 3);
                }
            }
            var mesh = new Mesh { name = objectName.Replace(' ', '_') + "_Mesh" };
            mesh.SetVertices(vertices); mesh.SetUVs(0, uv); mesh.SetTriangles(triangles, 0); mesh.RecalculateNormals(); mesh.RecalculateBounds();
            mesh = SaveMesh(mesh, objectName.Replace(" | ", "_").Replace(' ', '_'));
            var go = new GameObject(objectName);
            go.transform.SetParent(generatedRoot, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = material;
        }

        private void BuildBridges()
        {
            float[] laneZ = { -27f, 0f, 27f };
            for (int i = 0; i < laneZ.Length; i++)
            {
                Vector3 center = new Vector3(0f, 0.52f, laneZ[i]);
                CreatePrimitive("Bridge | " + i, PrimitiveType.Cube, center,
                    new Vector3(12.2f, 0.62f, 8.6f), stoneMat, Quaternion.identity);
                CreatePrimitive("Bridge inlay | " + i, PrimitiveType.Cube, center + Vector3.up * 0.33f,
                    new Vector3(10.4f, 0.07f, 6.8f), laneMat, Quaternion.identity);
                for (int s = -1; s <= 1; s += 2)
                {
                    for (int j = -1; j <= 1; j += 2)
                    {
                        Vector3 pillar = center + new Vector3(s * 5.1f, -0.2f, j * 4.5f);
                        CreatePrimitive("Bridge pillar", PrimitiveType.Cylinder, pillar,
                            new Vector3(0.85f, 0.65f, 0.85f), stoneLightMat, Quaternion.identity);
                    }
                }
            }
        }

        private void BuildBasesAndTowers()
        {
            CreateBase("Azure Citadel", new Vector3(-50f, 0.2f, 0f), azureMat, azureColor);
            CreateBase("Crimson Citadel", new Vector3(50f, 0.2f, 0f), crimsonMat, crimsonColor);
            float[] laneZ = { -27f, 0f, 27f };
            float[] towerX = { -36f, -19f, 19f, 36f };
            for (int lane = 0; lane < laneZ.Length; lane++)
            {
                for (int x = 0; x < towerX.Length; x++)
                {
                    bool azure = towerX[x] < 0f;
                    CreateTower(new Vector3(towerX[x], 0.35f, laneZ[lane]), azure ? azureMat : crimsonMat, lane, x);
                }
            }
        }

        private void CreateBase(string label, Vector3 position, Material teamMat, Color glow)
        {
            CreatePrimitive(label + " | foundation", PrimitiveType.Cylinder, position,
                new Vector3(17f, 0.65f, 17f), stoneMat, Quaternion.identity);
            CreatePrimitive(label + " | upper ring", PrimitiveType.Cylinder, position + Vector3.up * 0.72f,
                new Vector3(12f, 0.32f, 12f), stoneLightMat, Quaternion.identity);
            CreatePrimitive(label + " | heart plinth", PrimitiveType.Cylinder, position + Vector3.up * 1.15f,
                new Vector3(6.8f, 0.8f, 6.8f), teamMat, Quaternion.identity);
            CreatePrimitive(label + " | arcane heart", PrimitiveType.Sphere, position + Vector3.up * 3.1f,
                new Vector3(3.0f, 4.3f, 3.0f), crystalMat, Quaternion.identity);
            for (int i = 0; i < 8; i++)
            {
                float angle = i * Mathf.PI * 2f / 8f;
                Vector3 p = position + new Vector3(Mathf.Cos(angle) * 7.2f, 1.0f, Mathf.Sin(angle) * 7.2f);
                CreatePrimitive(label + " | obelisk", PrimitiveType.Cube, p,
                    new Vector3(0.65f, 2.7f, 0.65f), teamMat, Quaternion.Euler(0f, i * 45f, 0f));
            }
            CreatePrimitive(label + " | crest", PrimitiveType.Sphere, position + Vector3.up * 5.5f,
                Vector3.one * 0.65f, teamMat, Quaternion.identity);
        }

        private void CreateTower(Vector3 position, Material teamMat, int lane, int index)
        {
            string label = "Tower | lane " + lane + " | " + index;
            CreatePrimitive(label + " base", PrimitiveType.Cylinder, position,
                new Vector3(4.6f, 0.65f, 4.6f), stoneMat, Quaternion.identity);
            CreatePrimitive(label + " shaft", PrimitiveType.Cylinder, position + Vector3.up * 2.1f,
                new Vector3(2.0f, 2.0f, 2.0f), stoneLightMat, Quaternion.identity);
            CreatePrimitive(label + " ring", PrimitiveType.Cylinder, position + Vector3.up * 3.9f,
                new Vector3(3.0f, 0.24f, 3.0f), teamMat, Quaternion.identity);
            CreatePrimitive(label + " crown", PrimitiveType.Sphere, position + Vector3.up * 5.1f,
                new Vector3(1.5f, 2.0f, 1.5f), crystalMat, Quaternion.identity);
            CreatePrimitive(label + " upper rune", PrimitiveType.Cube, position + Vector3.up * 6.0f,
                new Vector3(0.38f, 1.4f, 0.38f), teamMat, Quaternion.Euler(0f, 0f, 45f));
        }

        private void BuildJungle()
        {
            // Keep jungle dressing outside the lanes; deterministic placement makes every preview reproducible.
            int placedTrees = 0;
            int attempts = 0;
            while (placedTrees < treeCount && attempts < treeCount * 12)
            {
                attempts++;
                float x = Random.Range(-48f, 48f);
                float z = Random.Range(-37f, 37f);
                if (Mathf.Abs(x) < 7f || Mathf.Abs(z) < 7f) continue;
                if (Mathf.Min(Mathf.Abs(z + 27f), Mathf.Abs(z), Mathf.Abs(z - 27f)) < 7.8f) continue;
                if (Mathf.Abs(x) > 42f && Mathf.Abs(z) < 13f) continue;
                CreateTree(new Vector3(x, 0.15f, z), Random.Range(0.8f, 1.35f));
                placedTrees++;
            }
            for (int i = 0; i < rockCount; i++)
            {
                float x = Random.Range(-53f, 53f);
                float z = Random.Range(-40f, 40f);
                if (Mathf.Min(Mathf.Abs(z + 27f), Mathf.Abs(z), Mathf.Abs(z - 27f)) < 6.8f) continue;
                if (Mathf.Abs(x) < 8f) continue;
                CreateRock(new Vector3(x, 0.1f, z), Random.Range(0.65f, 1.6f));
            }
            CreateJungleCamp(new Vector3(-25f, 0.2f, -13f), "Verdant Camp");
            CreateJungleCamp(new Vector3(25f, 0.2f, 13f), "Dusk Camp");
            CreateJungleCamp(new Vector3(-25f, 0.2f, 13f), "Azure Camp");
            CreateJungleCamp(new Vector3(25f, 0.2f, -13f), "Crimson Camp");
        }

        private void CreateTree(Vector3 position, float scale)
        {
            var trunk = CreatePrimitive("Jungle tree trunk", PrimitiveType.Cylinder,
                position + Vector3.up * (2.0f * scale), new Vector3(0.72f, 2.0f, 0.72f) * scale,
                stoneMat, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
            var crownA = CreatePrimitive("Jungle canopy", PrimitiveType.Sphere,
                position + Vector3.up * (4.1f * scale), new Vector3(3.5f, 3.4f, 3.2f) * scale,
                foliageMat, Quaternion.identity);
            var crownB = CreatePrimitive("Jungle canopy light", PrimitiveType.Sphere,
                position + Vector3.up * (5.0f * scale) + Vector3.right * (0.7f * scale),
                new Vector3(2.4f, 2.2f, 2.4f) * scale, foliageLightMat, Quaternion.identity);
            trunk.isStatic = true; crownA.isStatic = true; crownB.isStatic = true;
        }

        private void CreateRock(Vector3 position, float scale)
        {
            var rock = CreatePrimitive("Mossy boulder", PrimitiveType.Sphere, position + Vector3.up * (0.55f * scale),
                new Vector3(1.9f, 1.25f, 1.6f) * scale, stoneMat, Quaternion.Euler(Random.Range(0f, 30f), Random.Range(0f, 360f), Random.Range(0f, 30f)));
            rock.isStatic = true;
        }

        private void CreateJungleCamp(Vector3 position, string label)
        {
            CreatePrimitive(label + " | rune circle", PrimitiveType.Cylinder, position,
                new Vector3(8.0f, 0.18f, 8.0f), laneMat, Quaternion.identity);
            CreatePrimitive(label + " | arcane sigil", PrimitiveType.Cylinder, position + Vector3.up * 0.15f,
                new Vector3(5.5f, 0.08f, 5.5f), arcaneMat, Quaternion.identity);
            for (int i = 0; i < 4; i++)
            {
                float angle = Mathf.PI * 0.5f * i;
                Vector3 p = position + new Vector3(Mathf.Cos(angle) * 4.2f, 1.2f, Mathf.Sin(angle) * 4.2f);
                CreatePrimitive(label + " | crystal pillar", PrimitiveType.Cube, p,
                    new Vector3(0.42f, 2.0f, 0.42f), crystalMat, Quaternion.Euler(0f, i * 90f, 45f));
            }
        }

        private void BuildNeutralObjective()
        {
            Vector3 center = new Vector3(0f, 0.25f, 0f);
            CreatePrimitive("World Event | circular sanctum", PrimitiveType.Cylinder, center,
                new Vector3(14f, 0.48f, 14f), stoneMat, Quaternion.identity);
            CreatePrimitive("World Event | arcane ring", PrimitiveType.Cylinder, center + Vector3.up * 0.28f,
                new Vector3(10f, 0.12f, 10f), arcaneMat, Quaternion.identity);
            CreatePrimitive("World Event | heart crystal", PrimitiveType.Sphere, center + Vector3.up * 3.0f,
                new Vector3(2.1f, 4.6f, 2.1f), crystalMat, Quaternion.Euler(0f, 0f, 45f));
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI * 2f / 6f;
                Vector3 p = center + new Vector3(Mathf.Cos(a) * 7f, 1.4f, Mathf.Sin(a) * 7f);
                CreatePrimitive("World Event | standing stone", PrimitiveType.Cube, p,
                    new Vector3(0.8f, 2.8f, 0.8f), stoneLightMat, Quaternion.Euler(0f, i * 60f, 8f));
            }
        }

        private void BuildSpawnShowcases()
        {
            // Ten clearly-marked 3D placeholders make the 5v5 layout visible in the first scene.
            for (int i = 0; i < AetherGameConfig.TeamSize; i++)
            {
                float z = (i - 2) * 4.0f;
                AetherHeroPlaceholder.Create(generatedRoot, "Azure Hero " + (i + 1),
                    new Vector3(-44f + (i % 2) * 3f, 0.55f, z - 7f), azureMat, crystalMat, true);
                AetherHeroPlaceholder.Create(generatedRoot, "Crimson Hero " + (i + 1),
                    new Vector3(44f - (i % 2) * 3f, 0.55f, z + 7f), crimsonMat, arcaneMat, false);
            }
        }

        private void BuildAtmosphere()
        {
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.44f, 0.55f, 0.68f);
            RenderSettings.ambientEquatorColor = new Color(0.24f, 0.31f, 0.32f);
            RenderSettings.ambientGroundColor = new Color(0.09f, 0.12f, 0.11f);
            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(0.35f, 0.43f, 0.47f);
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.0045f;
            RenderSettings.reflectionIntensity = 0.35f;
        }

        private GameObject CreatePrimitive(string label, PrimitiveType type, Vector3 position, Vector3 scale, Material material, Quaternion rotation)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = label;
            go.transform.SetParent(generatedRoot, false);
            go.transform.localPosition = position;
            go.transform.localRotation = rotation;
            go.transform.localScale = scale;
            var renderer = go.GetComponent<Renderer>();
            renderer.sharedMaterial = material;
            return go;
        }

        private Mesh SaveMesh(Mesh mesh, string assetName)
        {
#if UNITY_EDITOR
            if (!Application.isPlaying)
            {
                EnsureFolder("Assets/AetherRift/Generated");
                EnsureFolder("Assets/AetherRift/Generated/Meshes");
                string safeName = assetName.Replace('/', '_').Replace('\\', '_');
                string path = "Assets/AetherRift/Generated/Meshes/" + safeName + ".asset";
                Mesh old = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if (old != null)
                {
                    EditorUtility.CopySerialized(mesh, old);
                    DestroyImmediate(mesh);
                    EditorUtility.SetDirty(old);
                    return old;
                }
                AssetDatabase.CreateAsset(mesh, path);
            }
#endif
            return mesh;
        }

#if UNITY_EDITOR
        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
            string folder = System.IO.Path.GetFileName(path);
            if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, folder);
        }
#endif
    }
}
