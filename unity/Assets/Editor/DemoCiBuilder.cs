using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace SealUnity.Editor
{
    // One entry point for licensed CI or a locally activated editor.
    // No signing keys, credentials, network permissions or services added.
    public static class DemoCiBuilder
    {
        public static void Build()
        {
            try
            {
                BuildPlayer();
                if (Application.isBatchMode) EditorApplication.Exit(0);
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                if (Application.isBatchMode) EditorApplication.Exit(1);
                else throw;
            }
        }

        static void BuildPlayer()
        {
            string projectRoot = Directory.GetParent(Application.dataPath).FullName;
            Directory.SetCurrentDirectory(projectRoot);
            DemoProjectBuilder.GenerateDemo();
            BuildTarget target = EditorUserBuildSettings.activeBuildTarget;
            if (target != BuildTarget.Android && target != BuildTarget.WebGL)
                throw new InvalidOperationException("CI demo only supports Android or WebGL.");
            if (!BuildPipeline.IsBuildTargetSupported(BuildPipeline.GetBuildTargetGroup(target), target))
                throw new InvalidOperationException("Unity build support not installed: " + target);

            string output;
            BuildOptions options = BuildOptions.None;
            PlayerSettings.bundleVersion = "0.1.0";
            if (target == BuildTarget.Android)
            {
                // Unique demo app ID: installing this must not overwrite
                // the user's original Godot game. Debug signature for sideload only.
                PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.sealofdepths.unitydemo");
                PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
                PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
                PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
                PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
                PlayerSettings.Android.bundleVersionCode = 1;
                PlayerSettings.Android.useCustomKeystore = false;
                EditorUserBuildSettings.buildAppBundle = false;
                PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
                PlayerSettings.Android.buildApkPerCpuArchitecture = false;
                PlayerSettings.Android.splitApplicationBinary = false;
                output = Path.Combine(projectRoot, "Builds", "SealOfDepths-Unity-demo.apk");
                options = BuildOptions.Development;
            }
            else
            {
                // Keep standard WebGL files directly servable by any ordinary
                // static HTTPS host without custom gzip/Brotli response headers.
                PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
                PlayerSettings.WebGL.decompressionFallback = false;
                output = Path.Combine(projectRoot, "Builds", "Web");
            }
            AssetDatabase.SaveAssets();
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { DemoProjectBuilder.ScenePath },
                locationPathName = output,
                target = target,
                options = options
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException("Player build failed: " + report.summary.result);
            Debug.Log("Unity demo player successfully built: " + output + " (" + report.summary.totalSize + " bytes)");
        }
    }
}
