using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using VelocityX.Core;

namespace VelocityX.Editor
{
    /// <summary>
    /// Headless CI/CD and Unity menu automation for Android ARM64 IL2CPP builds (APK / AAB).
    /// Invoke in batchmode with:
    /// -executeMethod VelocityX.Editor.AndroidBuildAutomation.BuildDevelopmentApk
    /// or BuildReleaseAab.
    /// </summary>
    public static class AndroidBuildAutomation
    {
        private const string OutputRoot = "Builds/Android";

        [MenuItem("VELOCITY X/Build/Android Development APK (ARM64)", priority = 50)]
        public static void BuildDevelopmentApk()
        {
            BuildAndroid(isRelease: false, buildAppBundle: false);
        }

        [MenuItem("VELOCITY X/Build/Android Release AAB (Google Play)", priority = 51)]
        public static void BuildReleaseAab()
        {
            BuildAndroid(isRelease: true, buildAppBundle: true);
        }

        private static void BuildAndroid(bool isRelease, bool buildAppBundle)
        {
            if (!ProjectBootstrapValidator.ValidateProjectConfiguration())
            {
                throw new InvalidOperationException("Aborting Android build: Stage 0 validation failed.");
            }

            Directory.CreateDirectory(OutputRoot);
            EditorUserBuildSettings.buildAppBundle = buildAppBundle;
            EditorUserBuildSettings.androidCreateSymbols = isRelease
                ? AndroidCreateSymbols.Public
                : AndroidCreateSymbols.Disabled;

            string extension = buildAppBundle ? "aab" : "apk";
            string profile = isRelease ? "release" : "dev";
            string outputPath = Path.Combine(OutputRoot, $"velocityx-{GameConstants.BundleVersion}-{profile}.{extension}");

            string[] enabledScenes = EditorBuildSettings.scenes
                .Where(s => s.enabled)
                .Select(s => s.path)
                .ToArray();

            if (enabledScenes.Length == 0)
            {
                throw new InvalidOperationException("No enabled scenes found in EditorBuildSettings. Run SceneSetupUtility first.");
            }

            BuildOptions options = isRelease
                ? BuildOptions.None
                : BuildOptions.Development | BuildOptions.ConnectWithProfiler;

            var buildOptions = new BuildPlayerOptions
            {
                scenes = enabledScenes,
                locationPathName = outputPath,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = options
            };

            BuildReport report = BuildPipeline.BuildPlayer(buildOptions);
            BuildSummary summary = report.summary;

            if (summary.result == BuildResult.Succeeded)
            {
                double sizeMb = summary.totalSize / (1024.0 * 1024.0);
                Debug.Log($"[VELOCITY X] Android build SUCCEEDED: {outputPath} ({sizeMb:F2} MB, {summary.totalTime.TotalSeconds:F1}s)");
                return;
            }

            throw new InvalidOperationException(
                $"[VELOCITY X] Android build FAILED ({summary.result}): {summary.totalErrors} errors, {summary.totalWarnings} warnings.");
        }
    }
}
