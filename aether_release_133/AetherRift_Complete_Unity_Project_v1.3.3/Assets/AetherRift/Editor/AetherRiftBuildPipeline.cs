#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace AetherRiftEditor
{
    /// <summary>
    /// Project preparation and Android APK build entry points.
    /// This script intentionally reports missing Unity Android modules instead of
    /// pretending a build succeeded when the required toolchain is unavailable.
    /// </summary>
    public static class AetherRiftBuildPipeline
    {
        private const string MatchScenePath = "Assets/AetherRift/Scenes/Aether_Rift_Playable_Match.unity";
        private const string SettingsFolder = "Assets/AetherRift/Settings";
        // Resolve outputs from the Unity project root, not the runner's current working directory.
        private static string BuildFolder => Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Build", "Android");
        private static string ApkPath => Path.Combine(BuildFolder, "AetherRift-MOBA.apk");
        private const string PackageId = "com.aetherrift.moba";

        // Called by Unity Build Automation immediately before player export.
        public static void PrepareProjectForCloudBuild()
        {
            PrepareCompleteProjectCore();
        }

        [MenuItem("Aether Rift/00 - PREPARE COMPLETE PROJECT", priority = 0)]
        public static void PrepareCompleteProject()
        {
            PrepareCompleteProjectCore();

            EditorUtility.DisplayDialog(
                "Aether Rift | Project prepared",
                "The hero catalog and offline 5v5 scene have been generated.\n\n" +
                "Scene: " + MatchScenePath + "\n" +
                "Android ID: " + PackageId + "\n" +
                "Next: install Android Build Support (SDK/NDK + OpenJDK), then use " +
                "Aether Rift > 06 - BUILD ANDROID APK.",
                "OK");
        }

        /// <summary>Non-interactive project generation used by both local batch builds and CI.</summary>
        private static void PrepareCompleteProjectCore()
        {
            // Create data first because the match scene factory consumes these ScriptableObjects.
            AetherHeroCatalogFactory.CreateCatalogForBatch();
            EnsureFolder(SettingsFolder);
            ConfigureUrpIfAvailable();
            if (!AetherMatchSceneFactory.BuildOfflineMatchForBatch())
                throw new InvalidOperationException("Could not generate the offline match scene. The ten-hero catalog is incomplete.");
            RegisterMatchScene();
            ConfigureAndroidPlayerSettings();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        [MenuItem("Aether Rift/06 - BUILD ANDROID APK", priority = 6)]
        public static void BuildAndroidApk()
        {
            if (!File.Exists(MatchScenePath))
            {
                EditorUtility.DisplayDialog(
                    "Aether Rift | Scene missing",
                    "The match scene does not exist yet. Run '00 - PREPARE COMPLETE PROJECT' first.",
                    "OK");
                return;
            }

            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
            {
                EditorUtility.DisplayDialog(
                    "Aether Rift | Android module missing",
                    "Unity Android Build Support is not installed for this Editor.\n\n" +
                    "Install Android Build Support, Android SDK & NDK Tools, and OpenJDK using Unity Hub, " +
                    "then reopen the project and run this command again.",
                    "OK");
                return;
            }

            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            {
                bool switched = EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
                if (!switched)
                {
                    EditorUtility.DisplayDialog("Aether Rift | Build target error",
                        "Unity could not switch the active build target to Android. Check the Android modules in Unity Hub.", "OK");
                    return;
                }
            }

            ConfigureAndroidPlayerSettings();
            BuildReport report = BuildApkInternal();
            if (report != null && report.summary.result == BuildResult.Succeeded)
            {
                EditorUtility.DisplayDialog("Aether Rift | APK ready",
                    "Android APK build succeeded.\n\n" + Path.GetFullPath(ApkPath) +
                    "\n\nSize: " + (report.summary.totalSize / (1024f * 1024f)).ToString("0.0") + " MB",
                    "OK");
            }
            else
            {
                EditorUtility.DisplayDialog("Aether Rift | Build failed",
                    "Unity did not complete the APK build. Review the Console and " + BuildFolder + "/BuildReport.txt.", "OK");
            }
        }

        /// <summary>
        /// For Unity command-line builds. Requires the project to be prepared and Android modules installed.
        /// Example: -batchmode -quit -projectPath . -executeMethod AetherRiftEditor.AetherRiftBuildPipeline.BuildAndroidApkBatch
        /// </summary>
        public static void BuildAndroidApkBatch()
        {
            // CI checkouts do not contain Unity-generated .asset/.unity files. Generate them headlessly.
            if (!File.Exists(MatchScenePath))
                PrepareCompleteProjectCore();
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
                throw new InvalidOperationException("Android Build Support (SDK/NDK and OpenJDK) is not installed in this Unity Editor.");

            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android &&
                !EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android))
                throw new InvalidOperationException("Could not switch Unity to the Android build target.");

            ConfigureAndroidPlayerSettings();
            BuildReport report = BuildApkInternal();
            if (report == null || report.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException("Android APK build failed. See Build/Android/BuildReport.txt and the Unity Editor log.");
        }

        private static BuildReport BuildApkInternal()
        {
            Directory.CreateDirectory(BuildFolder);
            EditorUserBuildSettings.buildAppBundle = false;

            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = new[] { MatchScenePath },
                locationPathName = ApkPath,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            string reportText =
                "Aether Rift Android Build Report\n" +
                "Result: " + report.summary.result + "\n" +
                "Errors: " + report.summary.totalErrors + "\n" +
                "Warnings: " + report.summary.totalWarnings + "\n" +
                "Output: " + Path.GetFullPath(ApkPath) + "\n" +
                "Size bytes: " + report.summary.totalSize + "\n";
            File.WriteAllText(Path.Combine(BuildFolder, "BuildReport.txt"), reportText);
            Debug.Log(reportText);
            return report;
        }

        private static void RegisterMatchScene()
        {
            var current = EditorBuildSettings.scenes.Where(s => s != null && s.path != MatchScenePath).ToList();
            current.Insert(0, new EditorBuildSettingsScene(MatchScenePath, true));
            EditorBuildSettings.scenes = current.ToArray();
        }

        private static void ConfigureAndroidPlayerSettings()
        {
            PlayerSettings.companyName = "Aether Rift Studio";
            PlayerSettings.productName = "Aether Rift MOBA";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, PackageId);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
        }

        private static void ConfigureUrpIfAvailable()
        {
            UniversalRenderPipelineAsset pipeline = FindUrpAsset();
            if (pipeline == null)
            {
                // Unity 6 menu path documented for the Universal Renderer asset.
                Selection.activeObject = AssetDatabase.LoadAssetAtPath<DefaultAsset>(SettingsFolder);
                bool menuRan = EditorApplication.ExecuteMenuItem(
                    "Assets/Create/Rendering/URP Asset (with Universal Renderer)");
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                pipeline = FindUrpAsset();
                if (!menuRan || pipeline == null)
                {
                    Debug.LogWarning("Aether Rift: URP asset was not auto-created. Create 'URP Asset (with Universal Renderer)' in Assets/AetherRift/Settings, then assign it in Project Settings > Graphics.");
                    return;
                }
            }

            GraphicsSettings.defaultRenderPipeline = pipeline;
            QualitySettings.renderPipeline = pipeline;
            Debug.Log("Aether Rift: URP is assigned: " + AssetDatabase.GetAssetPath(pipeline));
        }

        private static UniversalRenderPipelineAsset FindUrpAsset()
        {
            string[] guids = AssetDatabase.FindAssets("t:UniversalRenderPipelineAsset");
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                UniversalRenderPipelineAsset asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path);
                if (asset != null) return asset;
            }
            return null;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            string name = Path.GetFileName(path);
            if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, name);
        }
    }
}
#endif
