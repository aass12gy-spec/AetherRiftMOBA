#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using AetherRift;

namespace AetherRiftEditor
{
    public static class AetherMatchSceneFactory
    {
        private const string ScenePath = "Assets/AetherRift/Scenes/Aether_Rift_Playable_Match.unity";
        private const string HeroFolder = "Assets/AetherRift/Data/Heroes";

        [MenuItem("Aether Rift/04 - Build Offline 5v5 Match Scene", priority = 4)]
        public static void BuildOfflineMatch()
        {
            BuildOfflineMatchInternal(true);
        }

        /// <summary>Generates the match scene without modal dialogs for command-line/CI builds.</summary>
        public static bool BuildOfflineMatchForBatch()
        {
            return BuildOfflineMatchInternal(false);
        }

        private static bool BuildOfflineMatchInternal(bool showDialogs)
        {
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            string[] guids = AssetDatabase.FindAssets("t:AetherHeroDefinition", new[] { HeroFolder });
            var roster = new List<AetherHeroDefinition>();
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                AetherHeroDefinition hero = AssetDatabase.LoadAssetAtPath<AetherHeroDefinition>(path);
                if (hero != null) roster.Add(hero);
            }
            roster.Sort((a, b) => string.CompareOrdinal(a.heroId, b.heroId));
            if (roster.Count < AetherGameConfig.TeamSize * 2)
            {
                if (showDialogs)
                    EditorUtility.DisplayDialog("Aether Rift", "Create the original hero catalog first. The match scene expects 10 hero definitions.", "OK");
                return false;
            }

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            GameObject root = new GameObject("AETHER RIFT | OFFLINE 5v5");
            AetherArenaGenerator arena = root.AddComponent<AetherArenaGenerator>();
            arena.includeSpawnShowcases = false;
            arena.GeneratePreview();
            root.AddComponent<AetherMatchManager>();
            root.AddComponent<AetherQualityManager>();
            AetherMatchBootstrap bootstrap = root.AddComponent<AetherMatchBootstrap>();
            bootstrap.ConfigureRoster(roster.ToArray());

            GameObject focus = new GameObject("Player Camera Focus");
            focus.transform.SetParent(root.transform, false);
            GameObject cameraObject = new GameObject("Main Camera");
            cameraObject.tag = "MainCamera";
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 36f;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 260f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.045f, 0.07f, 0.105f);
            cameraObject.AddComponent<AudioListener>();
            MobaCameraRig rig = cameraObject.AddComponent<MobaCameraRig>();
            rig.target = focus.transform;
            rig.height = 48f;
            rig.pitch = 58f;
            rig.arenaBounds = new Vector2(56f, 40f);

            GameObject sunObject = new GameObject("Sun | mobile key light");
            Light sun = sunObject.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.12f;
            sun.color = new Color(1f, 0.92f, 0.81f);
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.62f;
            sunObject.transform.rotation = Quaternion.Euler(48f, -32f, 0f);

            EnsureFolder("Assets/AetherRift/Scenes");
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Selection.activeGameObject = root;
            if (showDialogs)
            {
                EditorUtility.DisplayDialog("Playable scene created",
                    "Saved: " + ScenePath + "\nPress Play in Unity to run the offline match.\nFirst hero is player-controlled; four allies and five opponents are bots.\nCanvas-based mobile HUD is generated at runtime.", "OK");
            }
            return true;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
            string name = System.IO.Path.GetFileName(path);
            if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, name);
        }
    }
}
#endif
