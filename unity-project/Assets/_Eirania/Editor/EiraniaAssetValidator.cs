using System;
using System.Collections.Generic;
using Eirania.Localization;
using UnityEditor;
using UnityEngine;

namespace Eirania.Editor
{
    public sealed class AssetValidationReport
    {
        public string AssetPath;
        public bool IsDummyMode;
        public bool Passed;
        public int TriangleCount;
        public int Lod1TriangleCount;
        public int Lod2TriangleCount;
        public bool HasLodGroup;
        public int LodLevelCount;
        public int MaterialCount;
        public int BoneCount;
        public int BlendShapeCount;
        public float BoundsHeightMeters;
        public Vector3 PivotOffset;
        public List<string> Errors = new List<string>();
        public List<string> Warnings = new List<string>();
    }

    /// <summary>
    /// Validates imported FBX/character prefabs against Resources/Contracts/shared_rig_contract.json.
    /// Callable from Editor menu, EditMode tests, and batchmode CI.
    /// </summary>
    public static class EiraniaAssetValidator
    {
        public sealed class SharedRigSpec
        {
            public float TargetHeight;
            public float HeightTolerance;
            public float PivotTolerance;
            public int MinTris;
            public int MaxTris;
            public int DummyMinTris;
            public int MaxMaterials;
            public int MinBones;
            public int MaxBones;
            public List<string> CoreBones = new List<string>();
            public List<string> RequiredBlendShapes = new List<string>();
        }

        public static SharedRigSpec LoadContract()
        {
            TextAsset asset = Resources.Load<TextAsset>("Contracts/shared_rig_contract");
            if (asset == null)
            {
                throw new InvalidOperationException("Missing Resources/Contracts/shared_rig_contract.json");
            }
            Dictionary<string, object> root = SimpleJson.Parse(asset.text) as Dictionary<string, object>;
            Dictionary<string, object> dim = root["dimensions"] as Dictionary<string, object>;
            Dictionary<string, object> geo = root["geometry_budget"] as Dictionary<string, object>;
            Dictionary<string, object> bone = root["bone_budget"] as Dictionary<string, object>;

            SharedRigSpec spec = new SharedRigSpec
            {
                TargetHeight = ToFloat(dim["target_height_m"]),
                HeightTolerance = ToFloat(dim["height_tolerance_m"]),
                PivotTolerance = ToFloat(dim["pivot_tolerance_m"]),
                MinTris = ToInt(geo["lod0_min_tris"]),
                MaxTris = ToInt(geo["lod0_max_tris"]),
                DummyMinTris = ToInt(geo["lod0_dummy_min_tris"]),
                MaxMaterials = ToInt(geo["max_materials"]),
                MinBones = ToInt(bone["min_total_bones"]),
                MaxBones = ToInt(bone["max_total_bones"])
            };

            List<object> core = bone["core_deform_bones"] as List<object>;
            for (int i = 0; i < core.Count; i++)
            {
                Dictionary<string, object> b = core[i] as Dictionary<string, object>;
                if (b != null) spec.CoreBones.Add(b["name"] as string);
            }

            List<object> shapes = root["required_blendshapes"] as List<object>;
            for (int i = 0; i < shapes.Count; i++)
            {
                string s = shapes[i] as string;
                if (!string.IsNullOrEmpty(s)) spec.RequiredBlendShapes.Add(s);
            }
            return spec;
        }

        [MenuItem("EIRANIA/Validate Character Assets")]
        public static void ValidateAllInArtFolder()
        {
            string[] guids = AssetDatabase.FindAssets("t:Model", new string[] { "Assets/_Eirania/Art" });
            int total = 0;
            int failed = 0;
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                string fn = System.IO.Path.GetFileName(path);
                if (!fn.StartsWith("SK_", StringComparison.OrdinalIgnoreCase)) continue;
                bool isDummy = fn.IndexOf("DUMMY", StringComparison.OrdinalIgnoreCase) >= 0;
                AssetValidationReport rep = ValidateModelAsset(path, isDummy);
                total++;
                if (!rep.Passed)
                {
                    failed++;
                    Debug.LogError("[EIRANIA-VALIDATE] FAIL " + path + " => " + string.Join("; ", rep.Errors.ToArray()));
                }
                else
                {
                    Debug.Log(string.Format("[EIRANIA-VALIDATE] PASS {0} (tris={1}, bones={2}, shapes={3}, mats={4}, height={5:0.000}m)",
                        path, rep.TriangleCount, rep.BoneCount, rep.BlendShapeCount, rep.MaterialCount, rep.BoundsHeightMeters));
                }
            }
            Debug.Log(string.Format("[EIRANIA-VALIDATE] Summary: total={0}, passed={1}, failed={2}", total, total - failed, failed));
        }

        public static AssetValidationReport ValidateModelAsset(string assetPath, bool dummyMode = false)
        {
            AssetValidationReport rep = new AssetValidationReport
            {
                AssetPath = assetPath,
                IsDummyMode = dummyMode
            };

            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (prefab == null)
            {
                rep.Errors.Add("Failed to load GameObject at " + assetPath);
                rep.Passed = false;
                return rep;
            }

            SharedRigSpec spec = LoadContract();

            // Importer settings check
            ModelImporter imp = AssetImporter.GetAtPath(assetPath) as ModelImporter;
            if (imp != null)
            {
                if (imp.animationType != ModelImporterAnimationType.Generic) rep.Errors.Add("AnimationType must be Generic, got " + imp.animationType);
                if (imp.isReadable) rep.Errors.Add("Read/Write Enabled must be OFF");
                if (imp.importCameras || imp.importLights) rep.Errors.Add("importCameras and importLights must be OFF");
                if (imp.skinWeights != ModelImporterSkinWeights.Standard) rep.Errors.Add("skinWeights must be Standard (4 bones)");
            }

            // Instantiate temporarily to inspect accurate world-space bounds
            GameObject inst = UnityEngine.Object.Instantiate(prefab);
            inst.transform.position = Vector3.zero;
            inst.transform.rotation = Quaternion.identity;
            inst.transform.localScale = Vector3.one;
            try
            {
                HashSet<string> boneNames = new HashSet<string>(StringComparer.Ordinal);
                Transform[] allTransforms = inst.GetComponentsInChildren<Transform>(true);
                for (int i = 0; i < allTransforms.Length; i++)
                {
                    boneNames.Add(allTransforms[i].name);
                }

                HashSet<Material> mats = new HashSet<Material>();
                HashSet<string> shapes = new HashSet<string>(StringComparer.Ordinal);
                HashSet<Transform> skinnedBones = new HashSet<Transform>();
                Bounds combined = new Bounds();
                bool hasBounds = false;

                SkinnedMeshRenderer[] smrs = inst.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                for (int i = 0; i < smrs.Length; i++)
                {
                    Mesh m = smrs[i].sharedMesh;
                    if (m == null) continue;
                    string mn = smrs[i].name;
                    if (mn.EndsWith("_LOD1", StringComparison.OrdinalIgnoreCase) || mn.EndsWith("_LOD2", StringComparison.OrdinalIgnoreCase)) continue;
                    rep.TriangleCount += m.triangles.Length / 3;
                    for (int s = 0; s < m.blendShapeCount; s++) shapes.Add(m.GetBlendShapeName(s));
                    Transform[] bs = smrs[i].bones;
                    if (bs != null)
                    {
                        for (int b = 0; b < bs.Length; b++) if (bs[b] != null) skinnedBones.Add(bs[b]);
                    }
                    Material[] sm = smrs[i].sharedMaterials;
                    if (sm != null) for (int k = 0; k < sm.Length; k++) if (sm[k] != null) mats.Add(sm[k]);

                    // Use exact rest-pose sharedMesh.bounds transformed by localToWorld (avoids inflated
                    // SkinnedMeshRenderer per-bone culling AABB padding; matches ValidateSupportingCharacterAsset).
                    Bounds mb = m.bounds;
                    Vector3 bMin = mb.min;
                    Vector3 bMax = mb.max;
                    Matrix4x4 l2w = smrs[i].transform.localToWorldMatrix;
                    for (int cx = 0; cx < 2; cx++)
                    for (int cy = 0; cy < 2; cy++)
                    for (int cz = 0; cz < 2; cz++)
                    {
                        Vector3 wp = l2w.MultiplyPoint3x4(new Vector3(cx == 0 ? bMin.x : bMax.x, cy == 0 ? bMin.y : bMax.y, cz == 0 ? bMin.z : bMax.z));
                        if (!hasBounds) { combined = new Bounds(wp, Vector3.zero); hasBounds = true; } else combined.Encapsulate(wp);
                    }
                }

                MeshFilter[] mfs = inst.GetComponentsInChildren<MeshFilter>(true);
                for (int i = 0; i < mfs.Length; i++)
                {
                    Mesh m = mfs[i].sharedMesh;
                    if (m == null) continue;
                    rep.TriangleCount += m.triangles.Length / 3;
                    MeshRenderer mr = mfs[i].GetComponent<MeshRenderer>();
                    if (mr != null)
                    {
                        Material[] sm = mr.sharedMaterials;
                        if (sm != null) for (int k = 0; k < sm.Length; k++) if (sm[k] != null) mats.Add(sm[k]);
                        if (!hasBounds) { combined = mr.bounds; hasBounds = true; } else combined.Encapsulate(mr.bounds);
                    }
                }

                rep.MaterialCount = mats.Count;
                rep.BlendShapeCount = shapes.Count;
                rep.BoneCount = skinnedBones.Count;
                rep.BoundsHeightMeters = hasBounds ? combined.size.y : 0f;
                rep.PivotOffset = hasBounds ? new Vector3(combined.center.x, combined.min.y, combined.center.z) : Vector3.zero;

                int minTris = dummyMode ? spec.DummyMinTris : spec.MinTris;
                if (rep.TriangleCount < minTris || rep.TriangleCount > spec.MaxTris)
                {
                    rep.Errors.Add(string.Format("Triangle count {0} out of range [{1}..{2}]", rep.TriangleCount, minTris, spec.MaxTris));
                }
                if (rep.MaterialCount > spec.MaxMaterials)
                {
                    rep.Errors.Add(string.Format("Material count {0} exceeds max {1}", rep.MaterialCount, spec.MaxMaterials));
                }
                if (rep.BoneCount < spec.MinBones || rep.BoneCount > spec.MaxBones)
                {
                    rep.Errors.Add(string.Format("Skinned bone count {0} out of range [{1}..{2}]", rep.BoneCount, spec.MinBones, spec.MaxBones));
                }

                for (int i = 0; i < spec.CoreBones.Count; i++)
                {
                    if (!boneNames.Contains(spec.CoreBones[i]))
                    {
                        rep.Errors.Add("Missing core bone: " + spec.CoreBones[i]);
                    }
                }

                for (int i = 0; i < spec.RequiredBlendShapes.Count; i++)
                {
                    if (!shapes.Contains(spec.RequiredBlendShapes[i]))
                    {
                        rep.Errors.Add("Missing blendshape: " + spec.RequiredBlendShapes[i]);
                    }
                }

                if (Mathf.Abs(rep.BoundsHeightMeters - spec.TargetHeight) > spec.HeightTolerance)
                {
                    rep.Errors.Add(string.Format("Height {0:0.000}m out of {1:0.00}m +/- {2:0.00}m", rep.BoundsHeightMeters, spec.TargetHeight, spec.HeightTolerance));
                }
                if (Mathf.Abs(rep.PivotOffset.y) > spec.PivotTolerance)
                {
                    rep.Errors.Add(string.Format("Pivot Y offset {0:0.000}m exceeds +/- {1:0.00}m (feet must sit on y=0)", rep.PivotOffset.y, spec.PivotTolerance));
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(inst);
            }

            rep.Passed = (rep.Errors.Count == 0);
            return rep;
        }

        /// <summary>
        /// Validates static environment props and hero landmarks against ENVIRONMENT_BIBLE.md budgets
        /// (no skeleton/blendshapes required; enforces height band, pivot at y=0, polycount, materials, importer flags).
        /// </summary>
        public static AssetValidationReport ValidatePropAsset(
            string assetPath,
            int maxTris = 4000,
            int maxMaterials = 2,
            float minHeightMeters = 0.5f,
            float maxHeightMeters = 5.0f,
            bool requireLods = false)
        {
            AssetValidationReport rep = new AssetValidationReport { AssetPath = assetPath, IsDummyMode = false };
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (prefab == null)
            {
                rep.Errors.Add("Failed to load GameObject at " + assetPath);
                rep.Passed = false;
                return rep;
            }

            ModelImporter imp = AssetImporter.GetAtPath(assetPath) as ModelImporter;
            if (imp != null)
            {
                if (imp.animationType != ModelImporterAnimationType.None) rep.Errors.Add("Environment prop AnimationType must be None, got " + imp.animationType);
                if (imp.isReadable) rep.Errors.Add("Read/Write Enabled must be OFF");
                if (imp.importCameras || imp.importLights) rep.Errors.Add("importCameras and importLights must be OFF");
            }

            GameObject inst = UnityEngine.Object.Instantiate(prefab);
            inst.transform.position = Vector3.zero;
            inst.transform.rotation = Quaternion.identity;
            inst.transform.localScale = Vector3.one;
            try
            {
                LODGroup lg = inst.GetComponentInChildren<LODGroup>(true);
                rep.HasLodGroup = (lg != null);
                rep.LodLevelCount = lg != null ? lg.lodCount : 0;

                HashSet<Material> mats = new HashSet<Material>();
                Bounds combined = new Bounds();
                bool hasBounds = false;
                MeshFilter[] mfs = inst.GetComponentsInChildren<MeshFilter>(true);
                for (int i = 0; i < mfs.Length; i++)
                {
                    Mesh m = mfs[i].sharedMesh;
                    if (m == null) continue;
                    string mn = mfs[i].name;
                    int tri = m.triangles.Length / 3;
                    if (mn.EndsWith("_LOD1", StringComparison.OrdinalIgnoreCase))
                    {
                        rep.Lod1TriangleCount += tri;
                        if (m.uv == null || m.uv.Length == 0) rep.Warnings.Add("LOD1 missing UV0: " + mn);
                        continue;
                    }
                    if (mn.EndsWith("_LOD2", StringComparison.OrdinalIgnoreCase))
                    {
                        rep.Lod2TriangleCount += tri;
                        if (m.uv == null || m.uv.Length == 0) rep.Warnings.Add("LOD2 missing UV0: " + mn);
                        continue;
                    }
                    rep.TriangleCount += tri;
                    MeshRenderer mr = mfs[i].GetComponent<MeshRenderer>();
                    if (mr != null)
                    {
                        Material[] sm = mr.sharedMaterials;
                        if (sm != null) for (int k = 0; k < sm.Length; k++) if (sm[k] != null) mats.Add(sm[k]);
                        if (!hasBounds) { combined = mr.bounds; hasBounds = true; } else combined.Encapsulate(mr.bounds);
                    }
                    if (m.uv == null || m.uv.Length == 0) rep.Warnings.Add("Mesh missing UV0: " + mn);
                }
                rep.MaterialCount = mats.Count;
                rep.BoundsHeightMeters = hasBounds ? combined.size.y : 0f;
                rep.PivotOffset = hasBounds ? new Vector3(combined.center.x, combined.min.y, combined.center.z) : Vector3.zero;

                if (rep.TriangleCount <= 0 || rep.TriangleCount > maxTris)
                {
                    rep.Errors.Add(string.Format("Prop LOD0 triangle count {0} out of range [1..{1}]", rep.TriangleCount, maxTris));
                }
                if (rep.MaterialCount <= 0 || rep.MaterialCount > maxMaterials)
                {
                    rep.Errors.Add(string.Format("Prop material count {0} out of range [1..{1}]", rep.MaterialCount, maxMaterials));
                }
                if (rep.BoundsHeightMeters < minHeightMeters || rep.BoundsHeightMeters > maxHeightMeters)
                {
                    rep.Errors.Add(string.Format("Prop height {0:0.000}m outside [{1:0.00}..{2:0.00}]m", rep.BoundsHeightMeters, minHeightMeters, maxHeightMeters));
                }
                if (Mathf.Abs(rep.PivotOffset.y) > 0.05f)
                {
                    rep.Errors.Add(string.Format("Prop pivot Y offset {0:0.000}m exceeds +/- 0.05m", rep.PivotOffset.y));
                }
                if (requireLods)
                {
                    if (!rep.HasLodGroup || rep.LodLevelCount < 3)
                    {
                        rep.Errors.Add(string.Format("Expected LODGroup with >= 3 levels, got has={0} count={1}", rep.HasLodGroup, rep.LodLevelCount));
                    }
                    if (rep.Lod1TriangleCount <= 0 || rep.Lod1TriangleCount >= rep.TriangleCount)
                    {
                        rep.Errors.Add(string.Format("LOD1 tris {0} must be in (0, LOD0={1})", rep.Lod1TriangleCount, rep.TriangleCount));
                    }
                    if (rep.Lod2TriangleCount <= 0 || rep.Lod2TriangleCount >= rep.Lod1TriangleCount)
                    {
                        rep.Errors.Add(string.Format("LOD2 tris {0} must be in (0, LOD1={1})", rep.Lod2TriangleCount, rep.Lod1TriangleCount));
                    }
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(inst);
            }

            rep.Passed = (rep.Errors.Count == 0);
            return rep;
        }

        /// <summary>
        /// Validates a supporting character asset (e.g. SUP_W01_A) against its dedicated JSON contract
        /// without altering shared_rig_contract.json (4 main child protagonists remain HOLD).
        /// </summary>
        public static AssetValidationReport ValidateSupportingCharacterAsset(
            string skFbxPath,
            string contractResourcePath = "Contracts/sup_w01_a_contract",
            string animFolderAssetPath = "Assets/_Eirania/Art/Supporting/SUP_W01_A/Animations")
        {
            AssetValidationReport rep = new AssetValidationReport { AssetPath = skFbxPath, IsDummyMode = false };
            TextAsset ta = Resources.Load<TextAsset>(contractResourcePath);
            if (ta == null) { rep.Errors.Add("Missing contract: " + contractResourcePath); return rep; }
            Dictionary<string, object> root = SimpleJson.Parse(ta.text) as Dictionary<string, object>;
            Dictionary<string, object> dims = root["dimensions"] as Dictionary<string, object>;
            Dictionary<string, object> mb = root["mesh_budget"] as Dictionary<string, object>;
            Dictionary<string, object> bb = root["bone_budget"] as Dictionary<string, object>;
            List<object> reqBones = bb["deform_bones"] as List<object>;
            List<object> reqShapes = root["required_blendshapes"] as List<object>;
            List<object> reqAnims = root["required_animations"] as List<object>;

            float targetH = ToFloat(dims["target_height_m"]);
            float hTol = ToFloat(dims["height_tolerance_m"]);
            float pTol = ToFloat(dims["pivot_tolerance_m"]);
            int maxTris = ToInt(mb["max_lod0_tris"]);
            int maxMats = ToInt(mb["max_materials"]);

            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(skFbxPath);
            if (prefab == null) { rep.Errors.Add("Failed to load GameObject at " + skFbxPath); return rep; }

            ModelImporter imp = AssetImporter.GetAtPath(skFbxPath) as ModelImporter;
            if (imp != null)
            {
                if (imp.animationType != ModelImporterAnimationType.Generic) rep.Errors.Add("Supporting rig must be Generic, got " + imp.animationType);
                if (imp.skinWeights != ModelImporterSkinWeights.Standard) rep.Errors.Add("skinWeights must be Standard (max 4)");
                if (imp.isReadable) rep.Errors.Add("Read/Write must be OFF");
                if (imp.importCameras || imp.importLights) rep.Errors.Add("importCameras/importLights must be OFF");
                if (!imp.importBlendShapes) rep.Errors.Add("importBlendShapes must be ON");
            }

            GameObject inst = UnityEngine.Object.Instantiate(prefab, Vector3.zero, Quaternion.identity);
            try
            {
                LODGroup lg = inst.GetComponentInChildren<LODGroup>(true);
                rep.HasLodGroup = (lg != null);
                rep.LodLevelCount = lg != null ? lg.lodCount : 0;

                HashSet<string> boneNames = new HashSet<string>(StringComparer.Ordinal);
                HashSet<string> shapeNames = new HashSet<string>(StringComparer.Ordinal);
                HashSet<Material> mats = new HashSet<Material>();
                Bounds combined = new Bounds();
                bool hasBounds = false;

                SkinnedMeshRenderer[] smrs = inst.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                if (smrs.Length == 0) rep.Errors.Add("No SkinnedMeshRenderer found on " + skFbxPath);
                for (int i = 0; i < smrs.Length; i++)
                {
                    Mesh m = smrs[i].sharedMesh;
                    if (m == null) continue;
                    string mn = smrs[i].name;
                    int tri = m.triangles.Length / 3;
                    if (mn.EndsWith("_LOD1", StringComparison.OrdinalIgnoreCase)) { rep.Lod1TriangleCount += tri; continue; }
                    if (mn.EndsWith("_LOD2", StringComparison.OrdinalIgnoreCase)) { rep.Lod2TriangleCount += tri; continue; }
                    rep.TriangleCount += tri;
                    // Measure exact tight rest-pose world bounds from sharedMesh.bounds (8 corners transformed
                    // by localToWorldMatrix), immune to SkinnedMeshRenderer rotated-bone AABB inflation &
                    // compatible with Read/Write Enabled = OFF.
                    Bounds mbLocal = m.bounds;
                    Matrix4x4 l2w = smrs[i].transform.localToWorldMatrix;
                    Vector3 bMin = mbLocal.min;
                    Vector3 bMax = mbLocal.max;
                    for (int cx = 0; cx < 2; cx++)
                    for (int cy = 0; cy < 2; cy++)
                    for (int cz = 0; cz < 2; cz++)
                    {
                        Vector3 wp = l2w.MultiplyPoint3x4(new Vector3(cx == 0 ? bMin.x : bMax.x, cy == 0 ? bMin.y : bMax.y, cz == 0 ? bMin.z : bMax.z));
                        if (!hasBounds) { combined = new Bounds(wp, Vector3.zero); hasBounds = true; } else combined.Encapsulate(wp);
                    }
                    Transform[] bs = smrs[i].bones;
                    if (bs != null) for (int k = 0; k < bs.Length; k++) if (bs[k] != null) boneNames.Add(bs[k].name);
                    for (int k = 0; k < m.blendShapeCount; k++) shapeNames.Add(m.GetBlendShapeName(k));
                    Material[] sm = smrs[i].sharedMaterials;
                    if (sm != null) for (int k = 0; k < sm.Length; k++) if (sm[k] != null) mats.Add(sm[k]);
                    if (m.uv == null || m.uv.Length == 0) rep.Warnings.Add("LOD0 missing UV0");
                }
                // Also inspect transform hierarchy under Armature for unskinned root bone (e.g. `Root`)
                Transform[] allT = inst.GetComponentsInChildren<Transform>(true);
                HashSet<string> allNames = new HashSet<string>(StringComparer.Ordinal);
                for (int i = 0; i < allT.Length; i++) allNames.Add(allT[i].name);
                for (int i = 0; i < reqBones.Count; i++)
                {
                    string bn = reqBones[i] as string;
                    if (!allNames.Contains(bn)) rep.Errors.Add("Missing required bone: " + bn);
                    else boneNames.Add(bn);
                }

                rep.BoneCount = boneNames.Count;
                rep.BlendShapeCount = shapeNames.Count;
                rep.MaterialCount = mats.Count;
                rep.BoundsHeightMeters = hasBounds ? combined.size.y : 0f;
                rep.PivotOffset = hasBounds ? new Vector3(combined.center.x, combined.min.y, combined.center.z) : Vector3.zero;

                if (rep.BoneCount != reqBones.Count) rep.Errors.Add(string.Format("Expected {0} bones, found {1}", reqBones.Count, rep.BoneCount));
                if (rep.TriangleCount <= 0 || rep.TriangleCount > maxTris) rep.Errors.Add(string.Format("LOD0 tris {0} outside [1..{1}]", rep.TriangleCount, maxTris));
                if (rep.MaterialCount <= 0 || rep.MaterialCount > maxMats) rep.Errors.Add(string.Format("Material count {0} outside [1..{1}]", rep.MaterialCount, maxMats));
                if (Mathf.Abs(rep.BoundsHeightMeters - targetH) > hTol) rep.Errors.Add(string.Format("Height {0:0.000}m outside {1:0.00}+/-{2:0.00}m", rep.BoundsHeightMeters, targetH, hTol));
                if (Mathf.Abs(rep.PivotOffset.y) > pTol) rep.Errors.Add(string.Format("Pivot Y {0:0.000}m exceeds +/-{1:0.00}m", rep.PivotOffset.y, pTol));
                for (int i = 0; i < reqShapes.Count; i++)
                {
                    string sn = reqShapes[i] as string;
                    if (!shapeNames.Contains(sn)) rep.Errors.Add("Missing blendshape: " + sn);
                }
                if (!rep.HasLodGroup || rep.LodLevelCount < 3) rep.Errors.Add("Expected LODGroup with >= 3 levels");
                if (rep.Lod1TriangleCount <= 0 || rep.Lod1TriangleCount >= rep.TriangleCount) rep.Errors.Add("Invalid LOD1 tri count: " + rep.Lod1TriangleCount);
                if (rep.Lod2TriangleCount <= 0 || rep.Lod2TriangleCount >= rep.Lod1TriangleCount) rep.Errors.Add("Invalid LOD2 tri count: " + rep.Lod2TriangleCount);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(inst);
            }

            // Verify all 9 animation FBX clips
            for (int i = 0; i < reqAnims.Count; i++)
            {
                Dictionary<string, object> a = reqAnims[i] as Dictionary<string, object>;
                string aname = a["name"] as string;
                string apath = animFolderAssetPath + "/ANIM_SUP_W01_A_" + aname + ".fbx";
                UnityEngine.Object[] subs = AssetDatabase.LoadAllAssetsAtPath(apath);
                AnimationClip found = null;
                if (subs != null)
                {
                    for (int k = 0; k < subs.Length; k++)
                    {
                        AnimationClip cl = subs[k] as AnimationClip;
                        if (cl != null && !cl.name.StartsWith("__preview__", StringComparison.Ordinal)) { found = cl; break; }
                    }
                }
                if (found == null || found.length <= 0.01f) rep.Errors.Add("Missing/empty AnimationClip: " + apath);
            }

            rep.Passed = (rep.Errors.Count == 0);
            return rep;
        }

        private static float ToFloat(object o) { return (o is double) ? (float)(double)o : 0f; }
        private static int ToInt(object o) { return (o is double) ? (int)Math.Round((double)o) : 0; }
    }
}
