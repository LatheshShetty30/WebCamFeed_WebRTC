using System;
using System.IO;
using UnityEditor;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEditor.XR.OpenXR.Features;
using UnityEngine;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features;
using UnityEngine.XR.OpenXR.Features.Interactions;
using UnityEngine.XR.OpenXR.Features.MetaQuestSupport;

namespace WebcamStream.EditorTools
{
    static class XrSetup
    {
        const string LoaderType = "UnityEngine.XR.OpenXR.OpenXRLoader";

        /// <summary>Takes OpenXR out of builds for this platform (used for the desktop sender).</summary>
        public static void Disable(BuildTargetGroup group)
        {
            var perTarget = PerTargetSettings();
            if (!perTarget.HasManagerSettingsForBuildTarget(group)) return;
            var manager = perTarget.ManagerSettingsForBuildTarget(group);
            XRPackageMetadataStore.RemoveLoader(manager, LoaderType, group);
            EditorUtility.SetDirty(manager);
            AssetDatabase.SaveAssets();
        }

        public static void Configure(BuildTargetGroup group)
        {
            var perTarget = PerTargetSettings();
            if (!perTarget.HasSettingsForBuildTarget(group))
                perTarget.CreateDefaultSettingsForBuildTarget(group);
            if (!perTarget.HasManagerSettingsForBuildTarget(group))
                perTarget.CreateDefaultManagerSettingsForBuildTarget(group);

            var general = perTarget.SettingsForBuildTarget(group);
            general.InitManagerOnStart = true;
            EditorUtility.SetDirty(general);
            EditorUtility.SetDirty(perTarget);

            if (!XRPackageMetadataStore.AssignLoader(general.Manager, LoaderType, group))
                throw new InvalidOperationException("Could not enable OpenXR for " + group);

            FeatureHelpers.RefreshFeatures(group);
            var openXr = OpenXRSettings.GetSettingsForBuildTargetGroup(group);
            Enable(openXr.GetFeature<OculusTouchControllerProfile>());
            if (group == BuildTargetGroup.Android)
                Enable(openXr.GetFeature<MetaQuestFeature>());

            AssetDatabase.SaveAssets();
        }

        static void Enable(OpenXRFeature feature)
        {
            if (feature == null) throw new InvalidOperationException("An OpenXR feature is missing.");
            feature.enabled = true;
            EditorUtility.SetDirty(feature);
        }

        static XRGeneralSettingsPerBuildTarget PerTargetSettings()
        {
            if (EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.k_SettingsKey,
                    out XRGeneralSettingsPerBuildTarget settings) && settings != null)
                return settings;

            Directory.CreateDirectory("Assets/XR");
            AssetDatabase.Refresh();
            settings = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
            AssetDatabase.CreateAsset(settings, "Assets/XR/XRGeneralSettingsPerBuildTarget.asset");
            EditorBuildSettings.AddConfigObject(XRGeneralSettings.k_SettingsKey, settings, true);
            return settings;
        }
    }
}
