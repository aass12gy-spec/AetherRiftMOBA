#if UNITY_EDITOR
using UnityEditor;

namespace AetherRiftEditor
{
    /// <summary>Safe defaults only for incoming hero models placed in the dedicated folder.</summary>
    public sealed class AetherHeroFbxImportPostprocessor : AssetPostprocessor
    {
        private const string IncomingFolder = "Assets/AetherRift/Characters/Incoming/";

        private void OnPreprocessModel()
        {
            if (!assetPath.StartsWith(IncomingFolder, System.StringComparison.OrdinalIgnoreCase)) return;
            ModelImporter importer = (ModelImporter)assetImporter;
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importAnimation = true;
            importer.importMaterials = true;
            importer.importCameras = false;
            importer.importLights = false;
            importer.meshCompression = ModelImporterMeshCompression.Medium;
            importer.animationCompression = ModelImporterAnimationCompression.Optimal;
            importer.optimizeGameObjects = true;
        }
    }
}
#endif
