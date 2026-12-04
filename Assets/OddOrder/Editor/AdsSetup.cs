using System;
using System.Reflection;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace OddOrder.EditorTools
{
    /// <summary>
    /// Keeps the ad setup honest: makes sure the Ads Settings asset exists (in Test mode), gives the Google Mobile Ads
    /// plugin Google's official sample app IDs while you develop (so Android and iOS builds do not fail on an empty ID),
    /// and refuses to make a release build that would ship broken or fake live ad configuration.
    /// </summary>
    [InitializeOnLoad]
    public static class AdsSetup
    {
        public const string AssetPath = "Assets/OddOrder/Resources/" + AdsSettings.ResourceName + ".asset";
        private const string GmaSettingsType = "GoogleMobileAds.Editor.GoogleMobileAdsSettings, GoogleMobileAds.Editor";

        static AdsSetup()
        {
            // After the editor finishes loading, so asset creation never races a domain reload.
            EditorApplication.delayCall += () =>
            {
                EnsureSettingsAsset();
                ApplyTestAppIdsIfEmpty();
            };
        }

        public static AdsSettings EnsureSettingsAsset()
        {
            var existing = AssetDatabase.LoadAssetAtPath<AdsSettings>(AssetPath);
            if (existing != null) return existing;

            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(AssetPath));
            var created = ScriptableObject.CreateInstance<AdsSettings>();
            created.mode = AdsMode.Test;
            AssetDatabase.CreateAsset(created, AssetPath);
            AssetDatabase.SaveAssets();
            Debug.Log("[OddOrder][Ads] Created " + AssetPath + " in Test mode.");
            return created;
        }

        /// <summary>Writes Google's sample AdMob app IDs into the plugin's settings, but only where they are still empty.</summary>
        public static bool ApplyTestAppIdsIfEmpty()
        {
            var settings = LoadGmaSettings();
            if (settings == null) return false;

            var so = new SerializedObject(settings);
            var android = so.FindProperty("adMobAndroidAppId");
            var ios = so.FindProperty("adMobIOSAppId");
            if (android == null || ios == null) return false;

            bool changed = false;
            if (string.IsNullOrWhiteSpace(android.stringValue)) { android.stringValue = AdsTestIds.AndroidAppId; changed = true; }
            if (string.IsNullOrWhiteSpace(ios.stringValue)) { ios.stringValue = AdsTestIds.IosAppId; changed = true; }
            if (!changed) return false;

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();
            Debug.Log("[OddOrder][Ads] Google Mobile Ads app IDs were empty: set Google's official TEST app IDs. Replace them with your own before release (Assets > Google Mobile Ads > Settings).");
            return true;
        }

        internal static UnityEngine.Object LoadGmaSettings()
        {
            var type = Type.GetType(GmaSettingsType);
            var load = type?.GetMethod("LoadInstance", BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static);
            return load?.Invoke(null, null) as UnityEngine.Object;
        }

        internal static string ReadGmaAppId(bool android)
        {
            var settings = LoadGmaSettings();
            if (settings == null) return null;
            var property = new SerializedObject(settings).FindProperty(android ? "adMobAndroidAppId" : "adMobIOSAppId");
            return property?.stringValue;
        }

        [MenuItem("Odd Order/Ads/Select Ads Settings Asset")]
        private static void SelectAsset()
        {
            var asset = EnsureSettingsAsset();
            Selection.activeObject = asset;
            EditorGUIUtility.PingObject(asset);
        }

        [MenuItem("Odd Order/Ads/Apply Google Test App IDs (only if empty)")]
        private static void ApplyTestIdsMenu()
        {
            if (!ApplyTestAppIdsIfEmpty()) Debug.Log("[OddOrder][Ads] Nothing to do: the app IDs are already set (or the Google Mobile Ads package is not installed).");
        }

        [MenuItem("Odd Order/Ads/Check Release Readiness")]
        private static void CheckMenu()
        {
            var problems = Validate(BuildTarget.Android, releaseBuild: true);
            problems.AddRange(Validate(BuildTarget.iOS, releaseBuild: true));
            if (problems.Count == 0) Debug.Log("[OddOrder][Ads] Ad configuration looks ready for a release build.");
            else foreach (string problem in problems) Debug.LogWarning("[OddOrder][Ads] " + problem);
        }

        /// <summary>Returns what would be wrong with a release build for the target. Empty = fine.</summary>
        internal static System.Collections.Generic.List<string> Validate(BuildTarget target, bool releaseBuild)
        {
            var problems = new System.Collections.Generic.List<string>();
            var settings = AssetDatabase.LoadAssetAtPath<AdsSettings>(AssetPath);
            if (settings == null) { problems.Add("The Ads Settings asset is missing (" + AssetPath + ")."); return problems; }
            if (target != BuildTarget.Android && target != BuildTarget.iOS) return problems;
            bool android = target == BuildTarget.Android;

            if (settings.mode == AdsMode.Test)
                problems.Add($"{target}: Ads are in TEST mode. That is right for development; for release set Mode to Live (or Disabled to ship without ads).");

            if (settings.mode == AdsMode.Live)
            {
                string unit = android ? settings.androidRewardedAdUnitId : settings.iosRewardedAdUnitId;
                if (!AdsSettings.IsValidUnitId(unit))
                    problems.Add($"{target}: Mode is Live but the rewarded ad unit ID is empty or not in the form ca-app-pub-XXXXXXXXXXXXXXXX/NNNNNNNNNN.");
                else if (unit.Trim() == AdsTestIds.AndroidRewarded || unit.Trim() == AdsTestIds.IosRewarded)
                    problems.Add($"{target}: Mode is Live but the ad unit ID is Google's sample test ID.");

                string appId = ReadGmaAppId(android);
                string testApp = android ? AdsTestIds.AndroidAppId : AdsTestIds.IosAppId;
                if (string.IsNullOrWhiteSpace(appId))
                    problems.Add($"{target}: the Google Mobile Ads app ID is empty (Assets > Google Mobile Ads > Settings).");
                else if (appId.Trim() == testApp)
                    problems.Add($"{target}: Mode is Live but the Google Mobile Ads app ID is still Google's sample test app ID.");

                if (!settings.requestConsent)
                    problems.Add($"{target}: Request Consent is off. Players in the EEA, UK and some US states must be asked for consent before personalised ads.");
            }

            return problems;
        }
    }

    /// <summary>Stops a release build from shipping with Live ads that are misconfigured or still using Google's sample IDs.</summary>
    public class AdsBuildCheck : IPreprocessBuildWithReport
    {
        public int callbackOrder => -100;

        public void OnPreprocessBuild(BuildReport report)
        {
            var target = report.summary.platform;
            bool development = (report.summary.options & BuildOptions.Development) != 0;
            var settings = AssetDatabase.LoadAssetAtPath<AdsSettings>(AdsSetup.AssetPath);
            if (settings == null)
            {
                Debug.LogWarning("[OddOrder][Ads] No Ads Settings asset: the build will contain no ads.");
                return;
            }

            if (development)
            {
                Debug.Log("[OddOrder][Ads] Development build: ads mode is " + settings.mode + ". The mock ad network is available in the pause/settings screen.");
                return;
            }

            var problems = AdsSetup.Validate(target, releaseBuild: true);
            bool liveBroken = settings.mode == AdsMode.Live && problems.Count > 0;
            foreach (string problem in problems) Debug.LogWarning("[OddOrder][Ads] " + problem);
            if (liveBroken)
                throw new BuildFailedException("Ad configuration is not release-ready. See the [OddOrder][Ads] warnings above, or set the Ads Settings Mode to Test/Disabled.");
        }
    }
}
