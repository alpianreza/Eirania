using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.Rendering;

namespace Eirania.Editor
{
    /// <summary>
    /// Applies EIRANIA Phase 3 M2 baseline PlayerSettings for Android-first URP Mobile.
    /// </summary>
    public static class EiraniaProjectConfigurator
    {
        [MenuItem("EIRANIA/Configure Android & Project Settings")]
        public static void ConfigureProject()
        {
            PlayerSettings.companyName = "Eirania Studio";
            PlayerSettings.productName = "EIRANIA";
            PlayerSettings.bundleVersion = "0.2.0";
            PlayerSettings.runInBackground = true;
            PlayerSettings.colorSpace = ColorSpace.Linear;

            // Landscape orientation across Android smartphones & tablets
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;

            NamedBuildTarget android = NamedBuildTarget.Android;
            PlayerSettings.SetApplicationIdentifier(android, "com.eirania.studio.app");
            PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.Android.bundleVersionCode = 2;
            PlayerSettings.Android.renderOutsideSafeArea = true;

            // Switch Graphics API on Android to OpenGLES3 + Vulkan (OpenGLES3 first for wider mid-range support)
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, true);

            // Switch active build target to Android if supported & not already Android
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android &&
                BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
            {
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
            }

            AssetDatabase.SaveAssets();
            Debug.Log("[EIRANIA-CONFIG] ProjectSettings configured. ActiveTarget=" + EditorUserBuildSettings.activeBuildTarget);
        }
    }
}
