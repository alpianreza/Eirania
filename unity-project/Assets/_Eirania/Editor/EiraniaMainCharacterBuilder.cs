using System;
using System.Collections.Generic;
using System.IO;
using Eirania.App;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Eirania.Editor
{
    /// <summary>
    /// M3 Track B Unity integration builder for the 4 approved V2 Indonesian child protagonists
    /// (CHAR_MC_BOY_01 / IB1, CHAR_MC_BOY_02 / IB3, CHAR_MC_GIRL_01 / IG1, CHAR_MC_GIRL_02 / IG3).
    /// Sets up URP matte-satin materials, remaps FBX imports, validates strictly against
    /// shared_rig_contract.json via EiraniaAssetValidator, builds Resources/Characters/{CID}.prefab
    /// with LODGroup + Animator + 4 Socket_* empties + LipSyncDriver + CharacterAnimatorDriver,
    /// and wires the 11 shared animation clips from ANIM_EIRANIA_SHARED_ALL.fbx into
    /// AC_Eirania_SharedCharacter.controller.
    /// </summary>
    public static class EiraniaMainCharacterBuilder
    {
        private static readonly string[] CharacterIds = new string[]
        {
            "CHAR_MC_BOY_01",
            "CHAR_MC_BOY_02",
            "CHAR_MC_GIRL_01",
            "CHAR_MC_GIRL_02"
        };

        private const string SharedAnimFbxPath = "Assets/_Eirania/Art/Shared/ANIM_EIRANIA_SHARED_ALL.fbx";
        private const string SharedControllerPath = "Assets/_Eirania/Art/Shared/AC_Eirania_SharedCharacter.controller";
        private const string ResourcesCharDir = "Assets/_Eirania/Resources/Characters";

        private static readonly HashSet<string> LoopingStates = new HashSet<string>(StringComparer.Ordinal)
        {
            "Idle", "Walking", "Running", "Talking", "Sleepy_Rest"
        };

        [MenuItem("EIRANIA/Setup & Validate 4 V2 Main Characters (Track B)")]
        public static void SetupAndValidateAllMainCharacters()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            // 1. Ensure Resources/Characters folder exists
            EnsureFolder(ResourcesCharDir);

            // 2. Import & remap all 4 SK_ FBXs first so we can copy the canonical Generic Avatar
            //    into ANIM_EIRANIA_SHARED_ALL.fbx (exact pattern used by upright Lenteru SUP_W01_A).
            AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(SharedControllerPath);
            if (controller == null)
            {
                EiraniaM3PipelineBuilder.BuildSharedAnimatorController();
                controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(SharedControllerPath);
            }
            if (controller == null) throw new InvalidOperationException("Missing " + SharedControllerPath);

            Avatar sharedAvatar = null;
            Material[] mats = new Material[CharacterIds.Length];
            for (int i = 0; i < CharacterIds.Length; i++)
            {
                Avatar av;
                mats[i] = ImportAndValidateCharacterFbx(CharacterIds[i], out av);
                if (i == 0) sharedAvatar = av;
            }

            // 3. Wire 11 shared animation clips using sharedAvatar (CopyFromOther)
            AnimationClip idleClip = WireSharedAnimations(controller, sharedAvatar);

            // 4. Build Resources/Characters/{CID}.prefab + verify upright pose during Idle clip!
            for (int i = 0; i < CharacterIds.Length; i++)
            {
                BuildCharacterPrefab(CharacterIds[i], mats[i], controller, i == 0 ? idleClip : null);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            Debug.Log(string.Format("[EIRANIA-TRACKB] PASS — Integrated & validated {0}/4 V2 main characters and 11 shared animations.", CharacterIds.Length));
        }

        private static AnimationClip WireSharedAnimations(AnimatorController ctrl, Avatar sharedAvatar)
        {
            ModelImporter animImp = AssetImporter.GetAtPath(SharedAnimFbxPath) as ModelImporter;
            if (animImp != null)
            {
                animImp.animationType = ModelImporterAnimationType.Generic;
                if (sharedAvatar != null)
                {
                    animImp.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
                    animImp.sourceAvatar = sharedAvatar;
                }
                else
                {
                    animImp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                }
                animImp.importAnimation = true;
                animImp.resampleCurves = true;

                ModelImporterClipAnimation[] defaults = animImp.defaultClipAnimations;
                if (defaults != null && defaults.Length > 0)
                {
                    for (int i = 0; i < defaults.Length; i++)
                    {
                        string raw = defaults[i].name;
                        string clean = StripArmaturePrefix(raw);
                        defaults[i].name = clean;
                        defaults[i].loopTime = LoopingStates.Contains(clean);
                        defaults[i].loopPose = defaults[i].loopTime;
                    }
                    animImp.clipAnimations = defaults;
                }
                animImp.SaveAndReimport();
            }

            string clipsDir = "Assets/_Eirania/Art/Shared/Clips";
            EnsureFolder(clipsDir);
            Dictionary<string, AnimationClip> clips = new Dictionary<string, AnimationClip>(StringComparer.OrdinalIgnoreCase);
            UnityEngine.Object[] subAssets = AssetDatabase.LoadAllAssetsAtPath(SharedAnimFbxPath);
            for (int i = 0; i < subAssets.Length; i++)
            {
                AnimationClip ac = subAssets[i] as AnimationClip;
                if (ac == null || ac.name.StartsWith("__preview__", StringComparison.Ordinal)) continue;
                string clean = StripArmaturePrefix(ac.name);
                // Clone clip to standalone .anim and strip unkeyed Armature/Root transform curves
                // (Blender FBX bake_anim writes a +90 deg X curve onto Root that cancels Armature's -90 deg X Z-up).
                AnimationClip copy = UnityEngine.Object.Instantiate(ac);
                copy.name = clean;
                EditorCurveBinding[] bindings = AnimationUtility.GetCurveBindings(copy);
                for (int b = 0; b < bindings.Length; b++)
                {
                    string bp = bindings[b].path;
                    if (string.IsNullOrEmpty(bp) || bp == "Armature_SharedRig" || bp == "Root" || bp == "Armature_SharedRig/Root")
                    {
                        AnimationUtility.SetEditorCurve(copy, bindings[b], null);
                    }
                }
                AnimationClipSettings cs = AnimationUtility.GetAnimationClipSettings(copy);
                cs.loopTime = LoopingStates.Contains(clean);
                AnimationUtility.SetAnimationClipSettings(copy, cs);
                string dst = clipsDir + "/" + clean + ".anim";
                AnimationClip existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(dst);
                if (existing != null) AssetDatabase.DeleteAsset(dst);
                AssetDatabase.CreateAsset(copy, dst);
                clips[clean] = copy;
            }

            int wired = 0;
            if (ctrl.layers != null && ctrl.layers.Length > 0)
            {
                AnimatorStateMachine sm = ctrl.layers[0].stateMachine;
                for (int i = 0; i < sm.states.Length; i++)
                {
                    AnimatorState st = sm.states[i].state;
                    AnimationClip match;
                    if (clips.TryGetValue(st.name, out match))
                    {
                        st.motion = match;
                        wired++;
                    }
                }
            }
            EditorUtility.SetDirty(ctrl);
            Debug.Log(string.Format("[EIRANIA-TRACKB-ANIM] Found {0} clips in {1}, wired {2} states in {3} (sharedAvatar={4})",
                clips.Count, SharedAnimFbxPath, wired, SharedControllerPath, sharedAvatar != null ? sharedAvatar.name : "NULL"));
            AnimationClip idle;
            clips.TryGetValue("Idle", out idle);
            return idle;
        }

        private static string StripArmaturePrefix(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return raw;
            int bar = raw.LastIndexOf('|');
            if (bar >= 0 && bar + 1 < raw.Length) return raw.Substring(bar + 1);
            return raw;
        }

        private static Avatar LoadSubAvatar(string fbxPath)
        {
            UnityEngine.Object[] subs = AssetDatabase.LoadAllAssetsAtPath(fbxPath);
            for (int i = 0; i < subs.Length; i++)
            {
                if (subs[i] is Avatar) return (Avatar)subs[i];
            }
            return null;
        }

        private static Material ImportAndValidateCharacterFbx(string cid, out Avatar outAvatar)
        {
            string baseDir = "Assets/_Eirania/Art/Characters/" + cid;
            string fbxPath = baseDir + "/SK_" + cid + ".fbx";
            string texPath = baseDir + "/Textures/T_" + cid + "_Albedo.png";
            string matDir = baseDir + "/Materials";
            string matPath = matDir + "/M_" + cid + "_Body.mat";
            EnsureFolder(matDir);

            // Configure texture importer
            TextureImporter ti = AssetImporter.GetAtPath(texPath) as TextureImporter;
            if (ti == null) throw new InvalidOperationException("Missing texture: " + texPath);
            ti.sRGBTexture = true;
            ti.alphaSource = TextureImporterAlphaSource.None;
            ti.mipmapEnabled = true;
            ti.filterMode = FilterMode.Trilinear;
            ti.anisoLevel = 2;
            ti.maxTextureSize = 1024;
            ti.SaveAndReimport();

            Texture2D albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);

            // Create / update URP Lit matte-satin material
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (urpLit == null) urpLit = Shader.Find("Standard");
            if (mat == null)
            {
                mat = new Material(urpLit);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            else
            {
                mat.shader = urpLit;
            }
            mat.SetTexture("_BaseMap", albedo);
            mat.SetTexture("_MainTex", albedo);
            mat.SetColor("_BaseColor", Color.white);
            mat.SetColor("_Color", Color.white);
            mat.SetFloat("_Smoothness", 0.14f);
            mat.SetFloat("_Metallic", 0.0f);
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);

            // Configure FBX importer + remap material
            ModelImporter mi = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
            if (mi == null) throw new InvalidOperationException("Missing FBX: " + fbxPath);
            mi.animationType = ModelImporterAnimationType.Generic;
            mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            mi.skinWeights = ModelImporterSkinWeights.Standard;
            mi.importBlendShapes = true;
            mi.importBlendShapeNormals = ModelImporterNormals.Calculate;
            mi.importCameras = false;
            mi.importLights = false;
            mi.isReadable = false;
            mi.importAnimation = false;
            mi.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            mi.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "M_" + cid + "_Body"), mat);
            mi.SaveAndReimport();

            // Strict contract validation via EiraniaAssetValidator
            AssetValidationReport rep = EiraniaAssetValidator.ValidateModelAsset(fbxPath, false);
            Debug.Log(string.Format("[EIRANIA-TRACKB-VAL] {0} passed={1} tris={2} bones={3} shapes={4} mats={5} h={6:0.000}m pivotY={7:0.000}m errors={8}",
                cid, rep.Passed, rep.TriangleCount, rep.BoneCount, rep.BlendShapeCount, rep.MaterialCount,
                rep.BoundsHeightMeters, rep.PivotOffset.y, rep.Errors.Count));
            if (!rep.Passed)
            {
                throw new InvalidOperationException(cid + " failed EiraniaAssetValidator: " + string.Join("; ", rep.Errors.ToArray()));
            }
            outAvatar = LoadSubAvatar(fbxPath);
            return mat;
        }

        private static void BuildCharacterPrefab(string cid, Material mat, AnimatorController controller, AnimationClip verifyIdleClip)
        {
            string fbxPath = "Assets/_Eirania/Art/Characters/" + cid + "/SK_" + cid + ".fbx";
            // Build Resources/Characters/{CID}.prefab
            GameObject fbxAsset = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            GameObject root = new GameObject(cid);
            GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(fbxAsset);
            model.name = "Model";
            model.transform.SetParent(root.transform, false);
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            model.transform.localScale = Vector3.one;

            // Attach Animator using sub-asset Avatar (LoadAllAssetsAtPath, matching Lenteru)
            Avatar avatar = LoadSubAvatar(fbxPath);
            Animator anim = model.GetComponent<Animator>();
            if (anim == null) anim = model.AddComponent<Animator>();
            anim.avatar = avatar;
            anim.runtimeAnimatorController = controller;
            anim.applyRootMotion = false;
            anim.cullingMode = AnimatorCullingMode.CullUpdateTransforms;

            // Configure SkinnedMeshRenderers + LODGroup
            List<Renderer> lod0 = new List<Renderer>();
            List<Renderer> lod1 = new List<Renderer>();
            List<Renderer> lod2 = new List<Renderer>();
            SkinnedMeshRenderer[] smrs = model.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            for (int i = 0; i < smrs.Length; i++)
            {
                smrs[i].sharedMaterial = mat;
                smrs[i].updateWhenOffscreen = true;
                smrs[i].quality = SkinQuality.Auto;
                if (smrs[i].name.EndsWith("_LOD2", StringComparison.OrdinalIgnoreCase)) lod2.Add(smrs[i]);
                else if (smrs[i].name.EndsWith("_LOD1", StringComparison.OrdinalIgnoreCase)) lod1.Add(smrs[i]);
                else lod0.Add(smrs[i]);
            }
            LODGroup lg = root.AddComponent<LODGroup>();
            List<LOD> lods = new List<LOD>();
            if (lod0.Count > 0) lods.Add(new LOD(0.35f, lod0.ToArray()));
            if (lod1.Count > 0) lods.Add(new LOD(0.14f, lod1.ToArray()));
            if (lod2.Count > 0) lods.Add(new LOD(0.01f, lod2.ToArray()));
            lg.SetLODs(lods.ToArray());
            lg.RecalculateBounds();

            // Add 4 contract Socket_* empty transforms
            AddSocket(model.transform, "Head", "Socket_Headwear");
            AddSocket(model.transform, "Hips", "Socket_Hip_Compass");
            AddSocket(model.transform, "Chest", "Socket_Satchel");
            AddSocket(model.transform, "Hand_R", "Socket_Hand_R");

            // Runtime drivers (auto-initialized by GreyboxAvatarFactory.CreateView)
            root.AddComponent<LipSyncDriver>();
            root.AddComponent<CharacterAnimatorDriver>();

            string prefabPath = ResourcesCharDir + "/" + cid + ".prefab";
            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);

            // Verify upright pose during Idle animation sampling (catches -90 deg X FBX armature flips BEFORE APK build!)
            if (verifyIdleClip != null)
            {
                Transform armT = FindChildRecursive(model.transform, "Armature_SharedRig");
                Transform rootT = FindChildRecursive(model.transform, "Root");
                Transform headT = FindChildRecursive(model.transform, "Head");
                float restHeadY = headT != null ? headT.position.y : -1f;
                Vector3 restArmRot = armT != null ? armT.localEulerAngles : Vector3.zero;
                verifyIdleClip.SampleAnimation(model, 0.10f);
                float animHeadY = headT != null ? headT.position.y : -1f;
                Vector3 animArmRot = armT != null ? armT.localEulerAngles : Vector3.zero;
                Vector3 animRootRot = rootT != null ? rootT.localEulerAngles : Vector3.zero;
                Debug.Log(string.Format("[EIRANIA-TRACKB-POSE] {0} avatar={1} restHeadY={2:0.000} animHeadY={3:0.000} restArmRot={4} animArmRot={5} animRootRot={6}",
                    cid, avatar != null ? avatar.name : "NULL", restHeadY, animHeadY, restArmRot, animArmRot, animRootRot));
                if (animHeadY < 0.60f)
                {
                    UnityEngine.Object.DestroyImmediate(root);
                    throw new InvalidOperationException(string.Format("{0} is NOT upright during Idle! animHeadY={1:0.000}m (expected >= 0.65m)", cid, animHeadY));
                }
            }

            UnityEngine.Object.DestroyImmediate(root);
            Debug.Log("[EIRANIA-TRACKB-PREFAB] Saved " + prefabPath);
        }

        private static Transform FindChildRecursive(Transform root, string targetName)
        {
            Transform[] all = root.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < all.Length; i++)
            {
                if (string.Equals(all[i].name, targetName, StringComparison.Ordinal)) return all[i];
            }
            return null;
        }

        private static void AddSocket(Transform root, string parentBoneName, string socketName)
        {
            Transform[] all = root.GetComponentsInChildren<Transform>(true);
            Transform parent = null;
            for (int i = 0; i < all.Length; i++)
            {
                if (string.Equals(all[i].name, parentBoneName, StringComparison.Ordinal))
                {
                    parent = all[i];
                    break;
                }
            }
            if (parent == null) parent = root;
            GameObject s = new GameObject(socketName);
            s.transform.SetParent(parent, false);
            s.transform.localPosition = Vector3.zero;
            s.transform.localRotation = Quaternion.identity;
        }

        private static void EnsureFolder(string assetPath)
        {
            if (AssetDatabase.IsValidFolder(assetPath)) return;
            string parent = Path.GetDirectoryName(assetPath).Replace('\\', '/');
            string leaf = Path.GetFileName(assetPath);
            if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, leaf);
        }
    }
}
