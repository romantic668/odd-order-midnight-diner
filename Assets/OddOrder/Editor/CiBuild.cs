using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace OddOrder.EditorTools
{
    /// <summary>
    /// Command-line builds for a build machine (see /codemagic.yaml). Nothing secret is stored here: the Apple team ID and
    /// the build number come from environment variables that the build service provides.
    ///
    ///   Unity -batchmode -quit -projectPath . -executeMethod OddOrder.EditorTools.CiBuild.BuildIos
    ///
    /// This only exports the Xcode project; signing and uploading to App Store Connect happen afterwards in Xcode on a Mac.
    /// </summary>
    public static class CiBuild
    {
        public static void BuildIos()
        {
            // The generated content and scene are already in the repository; only the player settings and the icon are applied.
            ProjectConfigurator.ApplyPlayerSettings();
            ProjectConfigurator.AddSceneToBuild(ArtAssets.ScenePath);

            string team = Environment.GetEnvironmentVariable("APPLE_TEAM_ID");
            if (!string.IsNullOrWhiteSpace(team)) PlayerSettings.iOS.appleDeveloperTeamID = team.Trim();
            PlayerSettings.iOS.appleEnableAutomaticSigning = false;

            string build = Environment.GetEnvironmentVariable("BUILD_NUMBER");
            if (!string.IsNullOrWhiteSpace(build)) PlayerSettings.iOS.buildNumber = build.Trim();

            string output = Environment.GetEnvironmentVariable("IOS_EXPORT_PATH");
            if (string.IsNullOrWhiteSpace(output)) output = "Builds/iOS";
            Directory.CreateDirectory(output);

            var options = new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                locationPathName = output,
                target = BuildTarget.iOS,
                options = BuildOptions.None // a release build: no development mock store or mock ads
            };

            var report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
            {
                Debug.LogError($"[OddOrder] iOS export failed: {report.summary.result}, {report.summary.totalErrors} errors.");
                EditorApplication.Exit(1);
                return;
            }
            Debug.Log("[OddOrder] iOS Xcode project exported to " + output);
            EditorApplication.Exit(0);
        }
    }
}