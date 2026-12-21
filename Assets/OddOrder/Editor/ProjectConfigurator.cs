using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace OddOrder.EditorTools
{
    /// <summary>One-time project setup the generators rely on: TextMeshPro resources, build scene list and mobile player settings.</summary>
    public static class ProjectConfigurator
    {
        private const string TmpSettingsPath = "Assets/TextMesh Pro/Resources/TMP Settings.asset";

        public static bool TextMeshProReady => File.Exists(TmpSettingsPath);

        /// <summary>
        /// Starts importing the TextMeshPro "Essential Resources" (default font + settings) that
        /// ship inside the Unity UI package. Returns false if the package file was not found.
        /// </summary>
        public static bool ImportTextMeshProEssentials()
        {
            string package = Path.GetFullPath("Packages/com.unity.ugui/Package Resources/TMP Essential Resources.unitypackage");
            if (!File.Exists(package))
            {
                Debug.LogError("[OddOrder] Could not find the TMP Essential Resources package. Import it via Window > TextMeshPro > Import TMP Essential Resources.");
                return false;
            }
            AssetDatabase.ImportPackage(package, false);
            return true;
        }

        public static void ApplyPlayerSettings()
        {
            PlayerSettings.companyName = "Odd Order Games";
            PlayerSettings.productName = "Odd Order: Midnight Diner";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;
            PlayerSettings.colorSpace = ColorSpace.Linear;

            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.oddordergames.midnightdiner");
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, "com.oddordergames.midnightdiner");
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, "com.oddordergames.midnightdiner");

            // Google Play requires 64-bit; IL2CPP + ARM64 also runs on every current phone.
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel25;

            // iPhone: IL2CPP is the only backend iOS allows. 15.0 covers current Unity 6 and Google Mobile Ads requirements.
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.iOS, ScriptingImplementation.IL2CPP);
            PlayerSettings.iOS.targetOSVersionString = "15.0";
            PlayerSettings.iOS.sdkVersion = iOSSdkVersion.DeviceSDK;
            // Set your Apple Team ID in Player Settings > iOS > Signing (or in Xcode); it is personal and not stored here.
            ApplyAppIcon();
        }

        public const string AppIconPath = "Assets/OddOrder/Art/AppIcon.png";

        /// <summary>Uses the original 1024px icon for every platform. The PNG has no alpha channel, which the App Store requires.</summary>
        public static void ApplyAppIcon()
        {
            var importer = AssetImporter.GetAtPath(AppIconPath) as TextureImporter;
            if (importer == null) { Debug.LogWarning("[OddOrder] App icon not found at " + AppIconPath); return; }
            if (importer.textureType != TextureImporterType.Default || importer.mipmapEnabled || importer.alphaIsTransparency
                || importer.textureCompression != TextureImporterCompression.Uncompressed || importer.npotScale != TextureImporterNPOTScale.None)
            {
                importer.textureType = TextureImporterType.Default;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = false;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.maxTextureSize = 1024;
                importer.SaveAndReimport();
            }
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(AppIconPath);
            if (icon == null) return;
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
        }

        /// <summary>Applies the icon and writes it into ProjectSettings so build services that only check out the repository (Unity Build Automation) get it too.</summary>
        public static void ApplyAppIconAndSave()
        {
            ApplyAppIcon();
            AssetDatabase.SaveAssets();
        }

        public static void AddSceneToBuild(string scenePath)
        {
            var scenes = EditorBuildSettings.scenes.Where(s => !string.IsNullOrEmpty(s.path) && File.Exists(s.path) && s.path != scenePath).ToList();
            scenes.Insert(0, new EditorBuildSettingsScene(scenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
