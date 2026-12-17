using System;
using UnityEditor;
using UnityEngine;

namespace Eirania.Editor
{
    /// <summary>
    /// Enforces EIRANIA M3 import settings automatically on models and textures inside
    /// Assets/_Eirania/Art/Characters/, Supporting/, and _PipelineTest/.
    /// Matches shared_rig_contract.json (Generic shared rig, 4 skin weights, ASTC 6x6 Android).
    /// </summary>
    public sealed class EiraniaModelImportPostprocessor : AssetPostprocessor
    {
        public static bool IsManagedArtPath(string path)
        {
            if (string.IsNullOrEmpty(path)) return false;
            string norm = path.Replace('\\', '/');
            return norm.StartsWith("Assets/_Eirania/Art/Characters/", StringComparison.OrdinalIgnoreCase) ||
                   norm.StartsWith("Assets/_Eirania/Art/Supporting/", StringComparison.OrdinalIgnoreCase) ||
                   norm.StartsWith("Assets/_Eirania/Art/Environments/", StringComparison.OrdinalIgnoreCase) ||
                   norm.StartsWith("Assets/_Eirania/Art/_PipelineTest/", StringComparison.OrdinalIgnoreCase) ||
                   norm.StartsWith("Assets/_Eirania/Art/Shared/", StringComparison.OrdinalIgnoreCase);
        }

        private void OnPreprocessModel()
        {
            if (!IsManagedArtPath(assetPath)) return;
            ModelImporter importer = assetImporter as ModelImporter;
            if (importer == null) return;

            string norm = assetPath.Replace('\\', '/');
            bool isAnimClip = System.IO.Path.GetFileName(norm).StartsWith("ANIM_", StringComparison.OrdinalIgnoreCase);
            bool isEnvironmentProp = norm.StartsWith("Assets/_Eirania/Art/Environments/", StringComparison.OrdinalIgnoreCase);

            importer.globalScale = 1.0f;
            importer.useFileUnits = true;
            importer.useFileScale = true;
            importer.bakeAxisConversion = false;
            importer.importBlendShapes = true;
            importer.importBlendShapeNormals = ModelImporterNormals.Calculate;
            importer.importVisibility = false;
            importer.importCameras = false;
            importer.importLights = false;
            importer.preserveHierarchy = false;
            importer.isReadable = false;
            importer.meshCompression = ModelImporterMeshCompression.Medium;
            importer.optimizeMeshPolygons = true;
            importer.optimizeMeshVertices = true;
            importer.importTangents = ModelImporterTangents.None;

            importer.animationType = isEnvironmentProp ? ModelImporterAnimationType.None : ModelImporterAnimationType.Generic;
            importer.skinWeights = ModelImporterSkinWeights.Standard; // 4 bones/vertex max
            importer.importAnimation = !isEnvironmentProp && (isAnimClip || norm.Contains("_PipelineTest"));
            if (importer.importAnimation)
            {
                importer.resampleCurves = true;
                importer.animationCompression = ModelImporterAnimationCompression.Optimal;
            }

            Debug.Log("[EIRANIA-IMPORT] Applied M3 ModelImporter preset to " + norm);
        }

        private void OnPreprocessTexture()
        {
            if (!IsManagedArtPath(assetPath)) return;
            TextureImporter importer = assetImporter as TextureImporter;
            if (importer == null) return;

            string norm = assetPath.Replace('\\', '/');
            bool isSupporting = norm.Contains("/Supporting/");
            int maxSize = isSupporting ? 512 : 1024;

            importer.isReadable = false;
            importer.mipmapEnabled = true;
            importer.npotScale = TextureImporterNPOTScale.ToNearest;
            importer.maxTextureSize = maxSize;

            TextureImporterPlatformSettings android = importer.GetPlatformTextureSettings("Android");
            android.overridden = true;
            android.maxTextureSize = maxSize;
            android.format = TextureImporterFormat.ASTC_6x6;
            android.compressionQuality = 50;
            importer.SetPlatformTextureSettings(android);

            Debug.Log("[EIRANIA-IMPORT] Applied M3 TextureImporter preset (Android ASTC_6x6, max=" + maxSize + ") to " + norm);
        }
    }
}
