#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.UIElements;

namespace Tactiqon.Editor
{
    /// <summary>Project-specific Android player defaults and a repeatable development APK build entry point.</summary>
    internal static class TactiqonAndroidBuildSetup
    {
        private const string BootScenePath = "Assets/Tactiqon/Scenes/TactiqonBoot.unity";
        private const string ApplicationId = "com.tactiqon.game";

        [MenuItem("Tactiqon/Validate Build Configuration")]
        private static void ValidateBuildConfiguration()
        {
            ValidateBuildConfigurationInternal();
        }

        private static bool ValidateBuildConfigurationInternal()
        {
            bool valid = true;
            EditorBuildSettingsScene bootScene = EditorBuildSettings.scenes
                .FirstOrDefault(scene => scene != null && scene.path == BootScenePath && scene.enabled);
            if (bootScene == null)
            {
                Debug.LogError("[Tactiqon] Boot scene is missing or disabled in File > Build Profiles > Scene List: " + BootScenePath);
                valid = false;
            }

            ThemeStyleSheet theme = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(
                "Assets/Resources/TactiqonRuntimeTheme.tss");
            if (theme == null)
            {
                Debug.LogError("[Tactiqon] Runtime UI theme is missing at Assets/Resources/TactiqonRuntimeTheme.tss.");
                valid = false;
            }

            if (System.Type.GetType("UnityEngine.InputSystem.InputSystem, Unity.InputSystem") == null)
            {
                Debug.LogError("[Tactiqon] Unity Input System package is not resolved. Wait for Package Manager to finish.");
                valid = false;
            }

            if (valid)
                Debug.Log("[Tactiqon] Build configuration check passed: boot scene, runtime UI theme and Input System package are present. Android SDK/NDK/JDK still need to be installed in Unity Hub.");
            return valid;
        }

        [MenuItem("Tactiqon/Prepare Android Build Settings")]
        private static void PrepareAndroidBuildSettings()
        {
            EnsureBootSceneIncluded();

            PlayerSettings.companyName = "Tactiqon";
            PlayerSettings.productName = "Tactiqon";
            PlayerSettings.bundleVersion = "0.1.1";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, ApplicationId);
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            EditorUserBuildSettings.buildAppBundle = false;
            AssetDatabase.SaveAssets();

            Debug.Log("[Tactiqon] Android player settings prepared: " + ApplicationId +
                ", portrait orientation, ARM64, IL2CPP, APK output. Verify Android Build Support (SDK, NDK and OpenJDK) in Unity Hub.");
        }

        [MenuItem("Tactiqon/Build Android Development APK...")]
        private static void BuildAndroidDevelopmentApk()
        {
            BuildAndroidApk(true);
        }

        [MenuItem("Tactiqon/Build Android Playtest APK (without Development Build)...")]
        private static void BuildAndroidPlaytestApk()
        {
            BuildAndroidApk(false);
        }

        private static void BuildAndroidApk(bool developmentBuild)
        {
            PrepareAndroidBuildSettings();
            if (!ValidateBuildConfigurationInternal())
            {
                Debug.LogError("[Tactiqon] APK build stopped because the project build configuration is incomplete.");
                return;
            }

            string projectRoot = Directory.GetParent(UnityEngine.Application.dataPath)?.FullName ?? UnityEngine.Application.dataPath;
            string outputPath = EditorUtility.SaveFilePanel(
                "Save Tactiqon Android APK",
                projectRoot,
                developmentBuild ? "Tactiqon-0.1.1-development" : "Tactiqon-0.1.1-playtest",
                "apk");
            if (string.IsNullOrWhiteSpace(outputPath))
                return;

            if (!outputPath.EndsWith(".apk", System.StringComparison.OrdinalIgnoreCase))
                outputPath += ".apk";

            if (!EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android))
            {
                Debug.LogError("[Tactiqon] Could not switch to Android. Install Android Build Support, Android SDK & NDK Tools, and OpenJDK through Unity Hub.");
                return;
            }

            string[] scenes = EditorBuildSettings.scenes
                .Where(scene => scene != null && scene.enabled)
                .Select(scene => scene.path)
                .ToArray();
            if (scenes.Length == 0 || !scenes.Contains(BootScenePath))
            {
                Debug.LogError("[Tactiqon] No enabled boot scene is registered. Check ProjectSettings/EditorBuildSettings.asset.");
                return;
            }

            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = outputPath,
                target = BuildTarget.Android,
                options = developmentBuild ? BuildOptions.Development : BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result == BuildResult.Succeeded)
            {
                Debug.Log("[Tactiqon] Android " + (developmentBuild ? "development" : "playtest") +
                    " APK built successfully: " + outputPath + " (" + report.summary.totalSize + " bytes).");
                EditorUtility.RevealInFinder(outputPath);
            }
            else
            {
                Debug.LogError("[Tactiqon] Android APK build failed: " + report.summary.result +
                    ". Check the preceding Unity Console errors and Editor.log.");
            }
        }

        private static void EnsureBootSceneIncluded()
        {
            EditorBuildSettingsScene[] scenes = EditorBuildSettings.scenes ?? new EditorBuildSettingsScene[0];
            int existingIndex = Array.FindIndex(scenes,
                scene => scene != null && scene.path == BootScenePath);
            if (existingIndex >= 0)
            {
                if (!scenes[existingIndex].enabled)
                {
                    scenes[existingIndex].enabled = true;
                    EditorBuildSettings.scenes = scenes;
                }
                return;
            }

            var updated = scenes.ToList();
            updated.Insert(0, new EditorBuildSettingsScene(BootScenePath, true));
            EditorBuildSettings.scenes = updated.ToArray();
        }
    }
}
#endif
