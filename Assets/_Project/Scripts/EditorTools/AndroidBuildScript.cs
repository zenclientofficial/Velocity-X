#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using VelocityX.Core;

namespace VelocityX.EditorTools
{
    /// <summary>
    /// Automated Android ARM64 / IL2CPP / Vulkan+GLES3 build for GitHub Actions (GameCI) and local release.
    /// Usage:
    ///   Unity -batchmode -quit -projectPath . -executeMethod VelocityX.EditorTools.AndroidBuildScript.Build
    /// Command-line args (work inside Docker CI where arbitrary env vars are not forwarded):
    ///   -vxBuildName VELOCITY_X -vxBuildOutput Builds [-vxAab] [-vxStrict]
    /// Env vars (for local builds): VX_BUILD_NAME, VX_BUILD_AAB, VX_BUILD_OUTPUT, VX_STRICT
    /// Default output: Builds/VELOCITY_X.apk (ARM64 debug-signed; ready to install on Android).
    /// </summary>
    public static class AndroidBuildScript
    {
        public static void Build()
        {
            // Bootstrap first: fresh CI checkouts do not contain generated URP pipeline assets,
            // ScriptableObjects or tag/layer settings, so validation must run AFTER bootstrap.
            ProjectBootstrap.RunFullBootstrap(true);
            ConfigAssetBuilder.BuildAll();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            if (!ValidateBuildEnvironment())
            {
                Debug.LogError("[VelocityX.Build] Environment validation failed; aborting build.");
                EditorApplication.Exit(1);
                return;
            }

            string[] args = Environment.GetCommandLineArgs();
            bool aab = HasFlag(args, "-vxAab") || Environment.GetEnvironmentVariable("VX_BUILD_AAB") == "1";
            bool strict = HasFlag(args, "-vxStrict") || Environment.GetEnvironmentVariable("VX_STRICT") == "1";

            string name = GetArgValue(args, "-vxBuildName");
            if (string.IsNullOrEmpty(name)) name = Environment.GetEnvironmentVariable("VX_BUILD_NAME");
            if (string.IsNullOrEmpty(name)) name = "VELOCITY_X";

            string outDir = GetArgValue(args, "-vxBuildOutput");
            if (string.IsNullOrEmpty(outDir)) outDir = Environment.GetEnvironmentVariable("VX_BUILD_OUTPUT");
            if (string.IsNullOrEmpty(outDir)) outDir = "Builds";
            outDir = Path.GetFullPath(outDir);
            Directory.CreateDirectory(outDir);

            string fileName = name + (aab ? ".aab" : ".apk");
            string output = Path.Combine(outDir, fileName);

            EditorUserBuildSettings.buildAppBundle = aab;
            var options = new BuildPlayerOptions
            {
                scenes = GetEnabledScenes(),
                locationPathName = output,
                target = BuildTarget.Android,
                options = strict
                    ? (BuildOptions.CompressWithLz4HC | BuildOptions.StrictMode)
                    : BuildOptions.CompressWithLz4HC
            };

            Debug.Log($"[VelocityX.Build] Building {fileName} -> {output} (ARM64/IL2CPP, scenes: {options.scenes.Length})");
            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;
            long mb = summary.totalSize / (1024 * 1024);
            Debug.Log($"[VelocityX.Build] {summary.result} — {fileName} ({mb} MB), {summary.totalTime:0.0}s, {summary.totalErrors} errors, {summary.totalWarnings} warnings");

            if (summary.result != BuildResult.Succeeded)
            {
                EditorApplication.Exit(1);
                return;
            }

            // Explicit success exit code for batchmode CI (GameCI treats Unity exit 0 as build success).
            if (Application.isBatchMode)
                EditorApplication.Exit(0);
        }

        public static bool ValidateBuildEnvironment()
        {
            bool ok = true;
            ok &= LayerMatrixValidator.Validate();
            ok &= ValidationSuite.RunAll();
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            {
                Debug.LogWarning("[VelocityX.Build] Switching active build target to Android.");
                EditorUserBuildSettings.SwitchActiveBuildTarget(NamedBuildTarget.Android, BuildTarget.Android);
            }
            if (PlayerSettings.Android.targetArchitectures != AndroidArchitecture.ARM64)
            {
                Debug.LogError("[VelocityX.Build] ARM64 target architecture required.");
                ok = false;
            }
            if (PlayerSettings.GetScriptingBackend(NamedBuildTarget.Android) != ScriptingImplementation.IL2CPP)
            {
                Debug.LogError("[VelocityX.Build] IL2CPP scripting backend required.");
                ok = false;
            }
            return ok;
        }

        private static bool HasFlag(string[] args, string flag)
        {
            for (int i = 0; i < args.Length; i++)
                if (string.Equals(args[i], flag, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        private static string GetArgValue(string[] args, string flag)
        {
            for (int i = 0; i < args.Length - 1; i++)
                if (string.Equals(args[i], flag, StringComparison.OrdinalIgnoreCase)) return args[i + 1];
            return null;
        }

        private static string[] GetEnabledScenes()
        {
            var scenes = EditorBuildSettings.scenes;
            var paths = new string[scenes.Length];
            int count = 0;
            for (int i = 0; i < scenes.Length; i++)
                if (scenes[i].enabled) paths[count++] = scenes[i].path;
            Array.Resize(ref paths, count);
            return paths;
        }
    }
}
#endif
