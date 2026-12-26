using System;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace WebcamStream.EditorTools
{
    /// <summary>
    /// Build entry points, also usable headless:
    /// Unity -batchmode -quit -executeMethod WebcamStream.EditorTools.WebcamStreamBuilder.BuildQuestViewer
    /// </summary>
    public static class WebcamStreamBuilder
    {
        public const string SenderPath = "Builds/Sender/WebcamSender.exe";
        public const string PcvrPath = "Builds/PCVR/WebcamViewer.exe";
        public const string QuestPath = "Builds/Quest/WebcamViewer.apk";

        public static void ConfigureXr()
        {
            SettingsAsset.GetOrCreate();
            EnsureInputSystem();
            XrSetup.Configure(BuildTargetGroup.Standalone);
            XrSetup.Configure(BuildTargetGroup.Android);
            ConfigureAndroid();
            Debug.Log("[WebcamStream] XR configured for PCVR and Quest.");
        }

        /// <summary>Creates and opens a scene that measures latency when you press Play.</summary>
        public static void CreateLatencyTestScene()
        {
            SettingsAsset.GetOrCreate();
            Debug.Log("[WebcamStream] Created " + SceneFactory.CreateLatencyTest() + ". Press Play.");
        }

        public static void BuildSender()
        {
            SettingsAsset.GetOrCreate();
            // The sender is a desktop app and must not start the headset runtime.
            XrSetup.Disable(BuildTargetGroup.Standalone);
            PlayerSettings.runInBackground = true;
            var windowMode = PlayerSettings.fullScreenMode;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            try
            {
                Build(SceneFactory.CreateSender(), SenderPath, BuildTarget.StandaloneWindows64, BuildTargetGroup.Standalone);
            }
            finally
            {
                PlayerSettings.fullScreenMode = windowMode;
            }
        }

        public static void BuildPcvrViewer()
        {
            SettingsAsset.GetOrCreate();
            EnsureInputSystem();
            XrSetup.Configure(BuildTargetGroup.Standalone);
            // Direct3D 11: with Direct3D 12 the received video rendered black over Quest Link.
            const BuildTarget windows = BuildTarget.StandaloneWindows64;
            var useDefault = PlayerSettings.GetUseDefaultGraphicsAPIs(windows);
            var apis = PlayerSettings.GetGraphicsAPIs(windows);
            PlayerSettings.SetUseDefaultGraphicsAPIs(windows, false);
            PlayerSettings.SetGraphicsAPIs(windows, new[] { UnityEngine.Rendering.GraphicsDeviceType.Direct3D11 });
            try
            {
                Build(ViewerScene(), PcvrPath, windows, BuildTargetGroup.Standalone);
            }
            finally
            {
                PlayerSettings.SetGraphicsAPIs(windows, apis);
                PlayerSettings.SetUseDefaultGraphicsAPIs(windows, useDefault);
            }
        }

        public static void BuildQuestViewer()
        {
            SettingsAsset.GetOrCreate();
            EnsureInputSystem();
            XrSetup.Configure(BuildTargetGroup.Android);
            ConfigureAndroid();
            Build(ViewerScene(), QuestPath, BuildTarget.Android, BuildTargetGroup.Android);
        }

        static string ViewerScene()
        {
            var chosen = SettingsAsset.GetOrCreate().viewerScene;
            if (string.IsNullOrEmpty(chosen)) return SceneFactory.CreateViewer();
            if (!System.IO.File.Exists(chosen))
                throw new InvalidOperationException($"Viewer Scene '{chosen}' not found. Clear or reassign it in Tools > WebCam Stream.");
            return chosen;
        }

        static void ConfigureAndroid()
        {
            var android = NamedBuildTarget.Android;
            PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel32;
            PlayerSettings.Android.forceInternetPermission = true;
            // Vulkan only: OpenXR rejects OpenGLES in projects that use Gamma color space.
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { UnityEngine.Rendering.GraphicsDeviceType.Vulkan });

            var id = PlayerSettings.GetApplicationIdentifier(android);
            if (string.IsNullOrEmpty(id) || id.Contains("DefaultCompany") || id.Contains("Default-Company"))
                PlayerSettings.SetApplicationIdentifier(android, "org.webcamstream.viewer");
        }

        // OpenXR needs the Input System backend, which only takes effect after an editor restart.
        static void EnsureInputSystem()
        {
            var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            if (assets.Length == 0) return;
            var serialized = new SerializedObject(assets[0]);
            var handler = serialized.FindProperty("activeInputHandler");
            if (handler == null || handler.intValue != 0) return;

            handler.intValue = 2; // old and new
            serialized.ApplyModifiedProperties();
            AssetDatabase.SaveAssets();
            throw new InvalidOperationException(
                "Enabled the Input System, which OpenXR needs. Restart the Unity editor, then try again.");
        }

        static void Build(string scene, string output, BuildTarget target, BuildTargetGroup group)
        {
            if (!BuildPipeline.IsBuildTargetSupported(group, target))
                throw new InvalidOperationException($"Install the {target} build support module in Unity Hub.");

            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { scene },
                locationPathName = output,
                target = target,
                targetGroup = group
            });

            if (report.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException($"Build {report.summary.result}: {output}. See the Console.");
            Debug.Log("[WebcamStream] Built " + output);
        }
    }
}
