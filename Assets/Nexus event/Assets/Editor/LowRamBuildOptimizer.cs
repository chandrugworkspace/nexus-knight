#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace NexusKnight.Editor
{
    /// <summary>
    /// Optimizes Textures, AudioClips, QualitySettings, and PlayerSettings
    /// for <2GB RAM devices and store publishing (Google Play / itch.io / Desktop).
    /// </summary>
    public static class LowRamBuildOptimizer
    {
        [MenuItem("Nexus Knight/Optimize for <2GB RAM & Publishing")]
        public static void OptimizeAll()
        {
            OptimizeTextures();
            OptimizeAudio();
            OptimizePlayerAndQualitySettings();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[NexusKnight] Optimized all sprites, streaming audio, quality, and publishing settings for <2GB RAM devices.");
        }

        private static void OptimizeTextures()
        {
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Sprites" });
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) continue;

                bool isBackground = path.Contains("/Environments/") || path.Contains("SpaceFinalBG") || path.Contains("EarthToSpaceBG");
                importer.textureType = TextureImporterType.Sprite;
                importer.mipmapEnabled = false; // Saves ~33% RAM on 2D sprites
                importer.maxTextureSize = isBackground ? 1024 : 512;
                importer.textureCompression = TextureImporterCompression.Compressed;
                importer.crunchedCompression = true;
                importer.compressionQuality = 75;
                importer.SaveAndReimport();
            }
        }

        private static void OptimizeAudio()
        {
            string[] guids = AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/Audio" });
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                AudioImporter importer = AssetImporter.GetAtPath(path) as AudioImporter;
                if (importer == null) continue;

                bool isMusic = path.Contains("gameplay-metal-music");
                importer.forceToMono = !isMusic; // Mono SFX halves audio memory
                importer.loadInBackground = true;

                AudioImporterSampleSettings settings = importer.defaultSampleSettings;
                settings.loadType = isMusic ? AudioClipLoadType.Streaming : AudioClipLoadType.CompressedInMemory;
                settings.compressionFormat = AudioCompressionFormat.Vorbis;
                settings.quality = isMusic ? 0.55f : 0.65f;
                importer.defaultSampleSettings = settings;
                importer.SaveAndReimport();
            }
        }

        private static void OptimizePlayerAndQualitySettings()
        {
            PlayerSettings.productName = "Nexus Knight: Alien Invasion";
            PlayerSettings.bundleVersion = "1.0.0";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.nexusknight.alieninvasion");
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, "com.nexusknight.alieninvasion");
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Android, ManagedStrippingLevel.High);
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Standalone, ManagedStrippingLevel.Medium);
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.WebGL, ManagedStrippingLevel.High);

            // Poki & CrazyGames WebGL publishing settings
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.runInBackground = false;

            QualitySettings.shadows = ShadowQuality.Disable;
            QualitySettings.vSyncCount = 0;
            QualitySettings.anisotropicFiltering = AnisotropicFiltering.Disable;
        }
    }
}
#endif
