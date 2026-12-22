using UnityEngine;

namespace NexusKnight.Core
{
    /// <summary>
    /// Configures low-RAM, battery-friendly graphics and frame-rate defaults
    /// automatically before the first scene loads (ideal for <2GB RAM devices).
    /// </summary>
    public static class PerformanceOptimizer
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void ApplyLowRamDefaults()
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 60;
            QualitySettings.shadows = ShadowQuality.Disable;
            QualitySettings.anisotropicFiltering = AnisotropicFiltering.Disable;
            QualitySettings.softParticles = false;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
        }
    }
}
