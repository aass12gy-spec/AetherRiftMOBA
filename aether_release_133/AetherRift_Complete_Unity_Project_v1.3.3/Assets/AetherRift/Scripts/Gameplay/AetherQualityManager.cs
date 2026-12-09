using UnityEngine;

namespace AetherRift
{
    public enum AetherGraphicsPreset { Performance, High, Ultra }

    /// <summary>Mobile-safe quality presets; the scene keeps full 3D geometry while render cost scales by device.</summary>
    public sealed class AetherQualityManager : MonoBehaviour
    {
        [SerializeField] private AetherGraphicsPreset startupPreset = AetherGraphicsPreset.High;
        public AetherGraphicsPreset CurrentPreset { get; private set; }

        private void Awake()
        {
            // 6 GB class phones start at High rather than forcing Ultra before a real-device benchmark.
            if (SystemInfo.systemMemorySize <= 6144 && startupPreset == AetherGraphicsPreset.Ultra)
                startupPreset = AetherGraphicsPreset.High;
            Apply(startupPreset);
        }

        public void Apply(AetherGraphicsPreset preset)
        {
            CurrentPreset = preset;
            switch (preset)
            {
                case AetherGraphicsPreset.Performance:
                    QualitySettings.lodBias = 1.0f;
                    QualitySettings.shadowDistance = 22f;
                    QualitySettings.shadowResolution = ShadowResolution.Low;
                    QualitySettings.antiAliasing = 0;
                    QualitySettings.pixelLightCount = 1;
                    Application.targetFrameRate = 30;
                    break;
                case AetherGraphicsPreset.High:
                    QualitySettings.lodBias = 1.45f;
                    QualitySettings.shadowDistance = 38f;
                    QualitySettings.shadowResolution = ShadowResolution.Medium;
                    QualitySettings.antiAliasing = 2;
                    QualitySettings.pixelLightCount = 2;
                    Application.targetFrameRate = 45;
                    break;
                case AetherGraphicsPreset.Ultra:
                    QualitySettings.lodBias = 2.0f;
                    QualitySettings.shadowDistance = 55f;
                    QualitySettings.shadowResolution = ShadowResolution.High;
                    QualitySettings.antiAliasing = 4;
                    QualitySettings.pixelLightCount = 4;
                    Application.targetFrameRate = 60;
                    break;
            }
        }
    }
}
