#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using AetherRift;

namespace AetherRiftEditor
{
    public static class AetherRiftProjectWizard
    {
        private const string ScenePath = "Assets/AetherRift/Scenes/Aether_Rift_Arena_Preview.unity";

        [MenuItem("Aether Rift/01 - Generate 3D Arena Preview", priority = 1)]
        public static void GenerateArenaPreview()
        {
            if (!EditorUtility.DisplayDialog("Aether Rift", "Create the first 3D arena preview scene? Any unsaved current scene should be saved first.", "Create Preview", "Cancel"))
                return;

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var root = new GameObject("AETHER RIFT | ARENA");
            var generator = root.AddComponent<AetherArenaGenerator>();
            generator.GeneratePreview();

            var focus = new GameObject("Camera Focus");
            focus.transform.position = Vector3.zero;
            var cameraObject = new GameObject("Main Camera");
            cameraObject.tag = "MainCamera";
            var camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.055f, 0.085f, 0.12f);
            camera.orthographic = true;
            camera.orthographicSize = 61f;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 250f;
            cameraObject.AddComponent<AudioListener>();
            var rig = cameraObject.AddComponent<MobaCameraRig>();
            rig.target = focus.transform;
            rig.height = 78f;
            cameraObject.transform.position = new Vector3(0f, 78f, -46f);
            cameraObject.transform.rotation = Quaternion.Euler(58f, 0f, 0f);

            var lightObject = new GameObject("Sun | soft directional key");
            var light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.05f;
            light.color = new Color(1f, 0.91f, 0.78f);
            light.shadows = LightShadows.Soft;
            light.shadowStrength = 0.68f;
            lightObject.transform.rotation = Quaternion.Euler(48f, -32f, 0f);

            var quality = root.AddComponent<AetherQualityManager>();
            // Keep one root object for later game systems and expose the camera focus as a child.
            focus.transform.SetParent(root.transform, true);

            EditorSceneManager.MarkSceneDirty(scene);
            EnsureFolder("Assets/AetherRift/Scenes");
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Selection.activeObject = root;
            EditorUtility.DisplayDialog("Preview scene created", "Saved: " + ScenePath + "\nOpen it and press Play to inspect the 3D arena blockout.", "OK");
        }

        [MenuItem("Aether Rift/02 - Validate Project Setup", priority = 2)]
        public static void ValidateProject()
        {
            string report = "Aether Rift source checks\n\n";
            report += "Unity version: " + Application.unityVersion + "\n";
            report += "Active render pipeline: " + (UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline != null
                ? UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline.GetType().Name : "Built-in (create a Universal 3D project first)") + "\n";
            report += "Android module: install Android Build Support, SDK & NDK Tools, and OpenJDK in Unity Hub.\n";
            report += "Scene present: " + (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null) + "\n";
            EditorUtility.DisplayDialog("Aether Rift validation", report, "Close");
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
