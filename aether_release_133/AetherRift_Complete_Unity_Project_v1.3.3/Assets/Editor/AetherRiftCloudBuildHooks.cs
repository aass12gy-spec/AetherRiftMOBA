#if UNITY_EDITOR && UNITY_CLOUD_BUILD
/// <summary>Creates the playable match scene before a Unity Build Automation export.</summary>
public static class AetherRiftCloudBuildHooks
{
    public static void PreExport()
    {
        AetherRiftEditor.AetherRiftBuildPipeline.PrepareProjectForCloudBuild();
        UnityEngine.Debug.Log("Aether Rift: generated the offline 5v5 scene and Android player settings.");
    }
}
#endif
