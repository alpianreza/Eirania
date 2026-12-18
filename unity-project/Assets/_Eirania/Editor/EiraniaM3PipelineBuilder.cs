using System;
using System.Collections.Generic;
using System.IO;
using Eirania.App;
using Eirania.Localization;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Eirania.Editor
{
    /// <summary>
    /// Builds the M3 shared AnimatorController from animation_states_contract.json (11 states, 11 params)
    /// and exposes a batchmode command to validate a temporary dummy FBX export from Blender.
    /// </summary>
    public static class EiraniaM3PipelineBuilder
    {
        public const string SharedControllerPath = "Assets/_Eirania/Art/Shared/AC_Eirania_SharedCharacter.controller";
        public const string DummyFbxAssetPath = "Assets/_Eirania/Art/_PipelineTest/SK_DUMMY_RIG_TEST.fbx";
        public const string MagicalTreeFbxAssetPath = "Assets/_Eirania/Art/Environments/W01_Test/PROP_W01_MAGICAL_TREE_TEST.fbx";
        public const string MagicalTreeTexDir = "Assets/_Eirania/Art/Environments/W01_Test/Textures";
        public const string MagicalTreeMatDir = "Assets/_Eirania/Art/Environments/W01_Test/Materials";
        public const string SupW01ADir = "Assets/_Eirania/Art/Supporting/SUP_W01_A";
        public const string SupW01ASkFbxPath = SupW01ADir + "/SK_SUP_W01_A.fbx";
        public const string SupW01AControllerPath = SupW01ADir + "/AC_SUP_W01_A.controller";
        public const string SupW01APrefabPath = SupW01ADir + "/PF_SUP_W01_A.prefab";
        public const string W01PropsDir = "Assets/_Eirania/Art/Environments/W01_Props";
        public const string W01PropsTexDir = W01PropsDir + "/Textures";
        public const string W01PropsMatDir = W01PropsDir + "/Materials";

        [MenuItem("EIRANIA/Build M3 Shared Animator Controller")]
        public static void BuildSharedAnimatorController()
        {
            TextAsset contract = Resources.Load<TextAsset>("Contracts/animation_states_contract");
            if (contract == null)
            {
                throw new InvalidOperationException("Missing Resources/Contracts/animation_states_contract.json");
            }
            Dictionary<string, object> root = SimpleJson.Parse(contract.text) as Dictionary<string, object>;
            List<object> parameters = root["parameters"] as List<object>;
            List<object> states = root["states"] as List<object>;

            string fullDir = Path.GetDirectoryName(Path.Combine(Application.dataPath, "..", SharedControllerPath));
            Directory.CreateDirectory(fullDir);

            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(SharedControllerPath) != null)
            {
                AssetDatabase.DeleteAsset(SharedControllerPath);
            }

            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(SharedControllerPath);
            for (int i = 0; i < parameters.Count; i++)
            {
                Dictionary<string, object> p = parameters[i] as Dictionary<string, object>;
                string name = p["name"] as string;
                string typeStr = p["type"] as string;
                AnimatorControllerParameterType pType = AnimatorControllerParameterType.Float;
                if (typeStr == "Bool") pType = AnimatorControllerParameterType.Bool;
                else if (typeStr == "Int") pType = AnimatorControllerParameterType.Int;
                else if (typeStr == "Trigger") pType = AnimatorControllerParameterType.Trigger;
                controller.AddParameter(name, pType);
            }

            AnimatorStateMachine sm = controller.layers[0].stateMachine;
            Dictionary<string, AnimatorState> created = new Dictionary<string, AnimatorState>(StringComparer.Ordinal);
            for (int i = 0; i < states.Count; i++)
            {
                Dictionary<string, object> st = states[i] as Dictionary<string, object>;
                string name = st["name"] as string;
                bool isDefault = st.ContainsKey("is_default") && st["is_default"] is bool && (bool)st["is_default"];
                AnimatorState aState = sm.AddState(name, new Vector3(260f + (i % 4) * 230f, (i / 4) * 90f, 0f));
                created[name] = aState;
                if (isDefault) sm.defaultState = aState;
            }

            // Core locomotion transitions
            AddCondTransition(created["Idle"], created["Walking"], 0.15f, AnimatorConditionMode.Greater, CharacterAnimatorDriver.ParamSpeed, 0.05f);
            AddCondTransition(created["Walking"], created["Idle"], 0.15f, AnimatorConditionMode.Less, CharacterAnimatorDriver.ParamSpeed, 0.05f);
            AddCondTransition(created["Walking"], created["Running"], 0.12f, AnimatorConditionMode.Greater, CharacterAnimatorDriver.ParamSpeed, 1.8f);
            AddCondTransition(created["Running"], created["Walking"], 0.12f, AnimatorConditionMode.Less, CharacterAnimatorDriver.ParamSpeed, 1.8f);

            // Talking & Resting bool states
            AddBoolTransition(created["Idle"], created["Talking"], 0.15f, CharacterAnimatorDriver.ParamIsTalking, true);
            AddBoolTransition(created["Talking"], created["Idle"], 0.15f, CharacterAnimatorDriver.ParamIsTalking, false);
            AddBoolTransition(created["Idle"], created["Sleepy_Rest"], 0.30f, CharacterAnimatorDriver.ParamIsResting, true);
            AddBoolTransition(created["Sleepy_Rest"], created["Idle"], 0.25f, CharacterAnimatorDriver.ParamIsResting, false);

            // Triggered one-shots returning to Idle
            string[][] oneShots = new string[][]
            {
                new string[] { "Jumping", CharacterAnimatorDriver.ParamTriggerJump, "0.08" },
                new string[] { "Happy", CharacterAnimatorDriver.ParamTriggerHappy, "0.10" },
                new string[] { "Sad", CharacterAnimatorDriver.ParamTriggerSad, "0.15" },
                new string[] { "Surprised", CharacterAnimatorDriver.ParamTriggerSurprised, "0.08" },
                new string[] { "Celebrating", CharacterAnimatorDriver.ParamTriggerCelebrate, "0.12" },
                new string[] { "Interaction", CharacterAnimatorDriver.ParamTriggerInteract, "0.12" }
            };
            for (int i = 0; i < oneShots.Length; i++)
            {
                AnimatorState target = created[oneShots[i][0]];
                float blend = float.Parse(oneShots[i][2], System.Globalization.CultureInfo.InvariantCulture);
                AnimatorStateTransition any = sm.AddAnyStateTransition(target);
                any.duration = blend;
                any.hasExitTime = false;
                any.canTransitionToSelf = false;
                any.AddCondition(AnimatorConditionMode.If, 0f, oneShots[i][1]);

                AnimatorStateTransition back = target.AddTransition(created["Idle"]);
                back.hasExitTime = true;
                back.exitTime = 0.95f;
                back.duration = 0.15f;
            }

            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log(string.Format("[EIRANIA-M3] Built {0} with {1} states and {2} parameters.", SharedControllerPath, created.Count, controller.parameters.Length));
        }

        /// <summary>
        /// Batchmode entry point: builds AC_Eirania_SharedCharacter and validates SK_DUMMY_RIG_TEST.fbx if staged.
        /// Throws on any validation failure so batchmode exits non-zero.
        /// </summary>
        public static void BuildAndValidateDummyPipeline()
        {
            BuildSharedAnimatorController();
            if (File.Exists(Path.Combine(Application.dataPath, "..", DummyFbxAssetPath)))
            {
                AssetDatabase.ImportAsset(DummyFbxAssetPath, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
                AssetValidationReport rep = EiraniaAssetValidator.ValidateModelAsset(DummyFbxAssetPath, true);
                if (!rep.Passed)
                {
                    throw new InvalidOperationException("Dummy FBX validation FAILED: " + string.Join(" | ", rep.Errors.ToArray()));
                }
                Debug.Log(string.Format("[EIRANIA-M3-DUMMY] PASS path={0} tris={1} bones={2} shapes={3} mats={4} height={5:0.000}m",
                    rep.AssetPath, rep.TriangleCount, rep.BoneCount, rep.BlendShapeCount, rep.MaterialCount, rep.BoundsHeightMeters));
            }
            else
            {
                Debug.LogWarning("[EIRANIA-M3-DUMMY] No dummy FBX staged at " + DummyFbxAssetPath);
            }
        }

        /// <summary>
        /// Creates/updates the 2 URP Lit materials for PROP_W01_MAGICAL_TREE_TEST v3 and remaps
        /// the FBX external objects so Unity uses the 512x512 baked albedo &amp; AO textures.
        /// </summary>
        public static void SetupMagicalTreeMaterials()
        {
            string albPath = MagicalTreeTexDir + "/T_PROP_W01_Tree_Albedo.png";
            string aoPath = MagicalTreeTexDir + "/T_PROP_W01_Tree_AO.png";
            if (!File.Exists(Path.Combine(Application.dataPath, "..", albPath)))
            {
                return;
            }
            AssetDatabase.ImportAsset(albPath, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
            if (File.Exists(Path.Combine(Application.dataPath, "..", aoPath)))
            {
                AssetDatabase.ImportAsset(aoPath, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
                TextureImporter aoImp = AssetImporter.GetAtPath(aoPath) as TextureImporter;
                if (aoImp != null && aoImp.sRGBTexture)
                {
                    aoImp.sRGBTexture = false;
                    aoImp.maxTextureSize = 512;
                    aoImp.SaveAndReimport();
                }
            }
            TextureImporter albImp = AssetImporter.GetAtPath(albPath) as TextureImporter;
            if (albImp != null && (!albImp.sRGBTexture || albImp.maxTextureSize != 512))
            {
                albImp.sRGBTexture = true;
                albImp.maxTextureSize = 512;
                albImp.SaveAndReimport();
            }

            Texture2D texAlb = AssetDatabase.LoadAssetAtPath<Texture2D>(albPath);
            Texture2D texAo = AssetDatabase.LoadAssetAtPath<Texture2D>(aoPath);
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (urpLit == null)
            {
                throw new InvalidOperationException("Shader 'Universal Render Pipeline/Lit' not found.");
            }

            Directory.CreateDirectory(Path.Combine(Application.dataPath, "..", MagicalTreeMatDir));
            string matAtlasPath = MagicalTreeMatDir + "/M_W01_Tree_Atlas.mat";
            string matGlowPath = MagicalTreeMatDir + "/M_W01_Tree_Glow.mat";

            Material mAtlas = AssetDatabase.LoadAssetAtPath<Material>(matAtlasPath);
            if (mAtlas == null)
            {
                mAtlas = new Material(urpLit);
                AssetDatabase.CreateAsset(mAtlas, matAtlasPath);
            }
            else mAtlas.shader = urpLit;
            mAtlas.SetColor("_BaseColor", Color.white);
            if (texAlb != null) mAtlas.SetTexture("_BaseMap", texAlb);
            if (texAo != null)
            {
                mAtlas.SetTexture("_OcclusionMap", texAo);
                // Tinted AO is already baked into Albedo at 0.55; keep indirect URP occlusion gentle (0.30)
                mAtlas.SetFloat("_OcclusionStrength", 0.30f);
            }
            mAtlas.SetFloat("_Metallic", 0.0f);
            mAtlas.SetFloat("_Smoothness", 0.28f);
            EditorUtility.SetDirty(mAtlas);

            Material mGlow = AssetDatabase.LoadAssetAtPath<Material>(matGlowPath);
            if (mGlow == null)
            {
                mGlow = new Material(urpLit);
                AssetDatabase.CreateAsset(mGlow, matGlowPath);
            }
            else mGlow.shader = urpLit;
            Color gold = new Color(1.0f, 0.718f, 0.012f, 1.0f);
            mGlow.SetColor("_BaseColor", gold);
            mGlow.SetFloat("_Metallic", 0.0f);
            mGlow.SetFloat("_Smoothness", 0.72f);
            mGlow.EnableKeyword("_EMISSION");
            mGlow.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            mGlow.SetColor("_EmissionColor", gold * 1.8f);
            EditorUtility.SetDirty(mGlow);

            ModelImporter imp = AssetImporter.GetAtPath(MagicalTreeFbxAssetPath) as ModelImporter;
            if (imp != null)
            {
                imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "M_W01_Tree_Atlas"), mAtlas);
                imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "M_W01_Tree_Glow"), mGlow);
                imp.SaveAndReimport();
            }
            AssetDatabase.SaveAssets();
        }

        /// <summary>
        /// Batchmode entry point: imports, wires materials, and validates the experimental W01 Magical Tree prop FBX
        /// against ENVIRONMENT_BIBLE.md budgets (&lt;= 4000 tris LOD0, &lt;= 2 materials, LOD0/LOD1/LOD2, height 3.20-4.80m, pivot y=0).
        /// </summary>
        public static void ValidateMagicalTreeProp()
        {
            string fullPath = Path.Combine(Application.dataPath, "..", MagicalTreeFbxAssetPath);
            if (!File.Exists(fullPath))
            {
                throw new FileNotFoundException("Missing Magical Tree FBX at " + fullPath);
            }
            AssetDatabase.ImportAsset(MagicalTreeFbxAssetPath, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
            SetupMagicalTreeMaterials();
            AssetValidationReport rep = EiraniaAssetValidator.ValidatePropAsset(MagicalTreeFbxAssetPath, 4000, 2, 3.20f, 4.80f, true);
            ModelImporter imp = AssetImporter.GetAtPath(MagicalTreeFbxAssetPath) as ModelImporter;
            string animType = imp != null ? imp.animationType.ToString() : "null";
            bool readable = imp != null && imp.isReadable;
            if (!rep.Passed)
            {
                throw new InvalidOperationException("Magical Tree FBX validation FAILED: " + string.Join(" | ", rep.Errors.ToArray()));
            }
            string warnStr = rep.Warnings.Count > 0 ? string.Join("; ", rep.Warnings.ToArray()) : "none";
            Debug.Log(string.Format(
                "[EIRANIA-M3-PROP] PASS path={0} lod0={1} lod1={2} lod2={3} lodGroup={4}({5}) mats={6} height={7:0.000}m pivot=({8:0.000},{9:0.000},{10:0.000}) animType={11} readable={12} warnings={13}",
                rep.AssetPath, rep.TriangleCount, rep.Lod1TriangleCount, rep.Lod2TriangleCount,
                rep.HasLodGroup, rep.LodLevelCount, rep.MaterialCount, rep.BoundsHeightMeters,
                rep.PivotOffset.x, rep.PivotOffset.y, rep.PivotOffset.z, animType, readable, warnStr));
        }

        /// <summary>
        /// Renders an offscreen 640x640 Unity URP preview of PROP_W01_MAGICAL_TREE_TEST in a temporary
        /// unsaved scene (requires a graphics device; invoke without -nographics, e.g. -force-d3d11).
        /// </summary>
        public static void CaptureMagicalTreePreview()
        {
            ValidateMagicalTreeProp();
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(MagicalTreeFbxAssetPath);
            Scene temp = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SceneManager.SetActiveScene(temp);
            RenderTexture rt = null;
            Texture2D tex = null;
            bool prevSrpBatching = GraphicsSettings.useScriptableRenderPipelineBatching;
            try
            {
                // Workaround for legacy host GPU drivers (e.g. NVIDIA GT 610 Fermi 388.13) that lack
                // reliable D3D11.1 constant-buffer offsetting during offscreen preview; restored in finally.
                GraphicsSettings.useScriptableRenderPipelineBatching = false;
                GameObject inst = UnityEngine.Object.Instantiate(prefab, Vector3.zero, Quaternion.identity);
                MeshRenderer[] mrs = inst.GetComponentsInChildren<MeshRenderer>(true);
                for (int r = 0; r < mrs.Length; r++)
                {
                    if (!mrs[r].name.EndsWith("_LOD0", StringComparison.OrdinalIgnoreCase) && mrs.Length > 1) continue;
                    Material[] sm = mrs[r].sharedMaterials;
                    for (int i = 0; i < sm.Length; i++)
                    {
                        if (sm[i] == null) continue;
                        Color bc = sm[i].HasProperty("_BaseColor") ? sm[i].GetColor("_BaseColor") : sm[i].color;
                        Texture bm = sm[i].HasProperty("_BaseMap") ? sm[i].GetTexture("_BaseMap") : null;
                        Debug.Log(string.Format("[EIRANIA-M3-PROP-MAT] slot={0} name={1} shader={2} baseColor=({3:0.000},{4:0.000},{5:0.000}) baseMap={6}",
                            i, sm[i].name, sm[i].shader != null ? sm[i].shader.name : "null", bc.r, bc.g, bc.b, bm != null ? bm.name : "none"));
                    }
                    break;
                }
                GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
                ground.transform.position = Vector3.zero;
                ground.transform.localScale = new Vector3(4f, 1f, 4f);
                Renderer gr = ground.GetComponent<Renderer>();
                if (gr != null)
                {
                    // Use URP/Unlit for preview floor so M_W01_Tree_Atlas is the sole non-emissive URP/Lit draw
                    // (avoids GT 610 Fermi 388.13 CBuffer sharing artifact on legacy host GPU).
                    Shader unlit = Shader.Find("Universal Render Pipeline/Unlit");
                    Material gm = new Material(unlit != null ? unlit : gr.sharedMaterial.shader);
                    gm.SetColor("_BaseColor", new Color(0.91f, 0.87f, 0.78f, 1f));
                    gr.sharedMaterial = gm;
                }

                GameObject lightGo = new GameObject("KeyLight");
                Light light = lightGo.AddComponent<Light>();
                light.type = LightType.Directional;
                light.intensity = 1.15f;
                light.color = new Color(1.0f, 0.97f, 0.90f, 1f);
                lightGo.transform.rotation = Quaternion.Euler(40f, -34f, 0f);
                RenderSettings.ambientMode = AmbientMode.Trilight;
                RenderSettings.ambientSkyColor = new Color(0.76f, 0.86f, 0.88f, 1f);
                RenderSettings.ambientEquatorColor = new Color(0.72f, 0.74f, 0.68f, 1f);
                RenderSettings.ambientGroundColor = new Color(0.54f, 0.48f, 0.40f, 1f);

                GameObject camGo = new GameObject("PreviewCam");
                Camera cam = camGo.AddComponent<Camera>();
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.86f, 0.93f, 0.96f, 1f);
                cam.fieldOfView = 38f;
                cam.nearClipPlane = 0.1f;
                cam.farClipPlane = 60f;
                camGo.transform.position = new Vector3(3.1f, 2.35f, -5.2f);
                camGo.transform.LookAt(new Vector3(0f, 1.75f, 0f));

                rt = new RenderTexture(640, 640, 24, RenderTextureFormat.ARGB32);
                cam.targetTexture = rt;
                cam.Render();

                RenderTexture prevActive = RenderTexture.active;
                RenderTexture.active = rt;
                tex = new Texture2D(640, 640, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, 640, 640), 0, 0);
                tex.Apply();
                RenderTexture.active = prevActive;

                string outPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "art-source", "environments", "w01_test", "prop_w01_tree_unity_preview.png"));
                Directory.CreateDirectory(Path.GetDirectoryName(outPath));
                byte[] png = tex.EncodeToPNG();
                File.WriteAllBytes(outPath, png);
                Debug.Log(string.Format("[EIRANIA-M3-PROP-PREVIEW] PASS out={0} bytes={1} gpu={2}", outPath, png.Length, SystemInfo.graphicsDeviceName));
                UnityEngine.Object.DestroyImmediate(inst);
            }
            finally
            {
                GraphicsSettings.useScriptableRenderPipelineBatching = prevSrpBatching;
                if (rt != null) { rt.Release(); UnityEngine.Object.DestroyImmediate(rt); }
                if (tex != null) UnityEngine.Object.DestroyImmediate(tex);
            }
        }

        /// <summary>
        /// Imports SK_SUP_W01_A + 3 baked textures + 9 ANIM_ FBX clips, builds M_SUP_W01_A_Body.mat,
        /// M_SUP_W01_A_Lantern.mat, AC_SUP_W01_A.controller (9 states), and PF_SUP_W01_A.prefab wired
        /// to CompanionAvatarDriver + LipSyncDriver, then validates against sup_w01_a_contract.json.
        /// </summary>
        [MenuItem("EIRANIA/Build & Validate SUP_W01_A Prefab")]
        public static void SetupAndValidateSupW01A()
        {
            string fullSk = Path.Combine(Application.dataPath, "..", SupW01ASkFbxPath);
            if (!File.Exists(fullSk)) throw new FileNotFoundException("Missing " + fullSk);

            // 1. Import SK FBX & textures
            AssetDatabase.ImportAsset(SupW01ASkFbxPath, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
            string texDir = SupW01ADir + "/Textures";
            string albPath = texDir + "/T_SUP_W01_A_Albedo.png";
            string aoPath = texDir + "/T_SUP_W01_A_AO.png";
            string lanPath = texDir + "/T_SUP_W01_A_Lantern.png";
            AssetDatabase.ImportAsset(albPath, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
            AssetDatabase.ImportAsset(aoPath, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
            AssetDatabase.ImportAsset(lanPath, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);

            TextureImporter aoImp = AssetImporter.GetAtPath(aoPath) as TextureImporter;
            if (aoImp != null && aoImp.sRGBTexture) { aoImp.sRGBTexture = false; aoImp.maxTextureSize = 512; aoImp.SaveAndReimport(); }
            TextureImporter lanImp = AssetImporter.GetAtPath(lanPath) as TextureImporter;
            if (lanImp != null && lanImp.maxTextureSize != 256) { lanImp.sRGBTexture = true; lanImp.maxTextureSize = 256; lanImp.SaveAndReimport(); }

            Texture2D texAlb = AssetDatabase.LoadAssetAtPath<Texture2D>(albPath);
            Texture2D texAo = AssetDatabase.LoadAssetAtPath<Texture2D>(aoPath);
            Texture2D texLan = AssetDatabase.LoadAssetAtPath<Texture2D>(lanPath);
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (urpLit == null) throw new InvalidOperationException("Missing Universal Render Pipeline/Lit shader");

            // 2. Build 2 URP Mobile materials & remap SK FBX
            string matDir = SupW01ADir + "/Materials";
            Directory.CreateDirectory(Path.Combine(Application.dataPath, "..", matDir));
            string mBodyPath = matDir + "/M_SUP_W01_A_Body.mat";
            string mLanPath = matDir + "/M_SUP_W01_A_Lantern.mat";

            Material mBody = AssetDatabase.LoadAssetAtPath<Material>(mBodyPath);
            if (mBody == null) { mBody = new Material(urpLit); AssetDatabase.CreateAsset(mBody, mBodyPath); }
            else mBody.shader = urpLit;
            mBody.SetColor("_BaseColor", Color.white);
            if (texAlb != null) mBody.SetTexture("_BaseMap", texAlb);
            if (texAo != null) { mBody.SetTexture("_OcclusionMap", texAo); mBody.SetFloat("_OcclusionStrength", 0.30f); }
            mBody.SetFloat("_Metallic", 0.0f);
            mBody.SetFloat("_Smoothness", 0.32f);
            EditorUtility.SetDirty(mBody);

            Material mLan = AssetDatabase.LoadAssetAtPath<Material>(mLanPath);
            if (mLan == null) { mLan = new Material(urpLit); AssetDatabase.CreateAsset(mLan, mLanPath); }
            else mLan.shader = urpLit;
            Color gold = new Color(1.0f, 0.718f, 0.012f, 1.0f);
            mLan.SetColor("_BaseColor", Color.white);
            if (texLan != null) { mLan.SetTexture("_BaseMap", texLan); mLan.SetTexture("_EmissionMap", texLan); }
            mLan.SetFloat("_Metallic", 0.0f);
            mLan.SetFloat("_Smoothness", 0.72f);
            mLan.EnableKeyword("_EMISSION");
            mLan.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            mLan.SetColor("_EmissionColor", gold * 1.15f);
            EditorUtility.SetDirty(mLan);

            ModelImporter skImp = AssetImporter.GetAtPath(SupW01ASkFbxPath) as ModelImporter;
            if (skImp != null)
            {
                skImp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                skImp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "M_SUP_W01_A_Body"), mBody);
                skImp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "M_SUP_W01_A_Lantern"), mLan);
                skImp.SaveAndReimport();
            }

            // Load generated Generic Avatar from SK FBX
            Avatar skAvatar = null;
            UnityEngine.Object[] skSubs = AssetDatabase.LoadAllAssetsAtPath(SupW01ASkFbxPath);
            for (int i = 0; i < skSubs.Length; i++) if (skSubs[i] is Avatar) { skAvatar = (Avatar)skSubs[i]; break; }

            // 3. Configure & load all 9 ANIM_ clips sharing skAvatar
            string[] animNames = new string[] { "Idle", "Blink", "Fly", "Land", "Walk", "Talk", "Happy", "Sad", "Explain" };
            bool[] animLoops = new bool[] { true, false, true, false, true, true, false, false, true };
            Dictionary<string, AnimationClip> clips = new Dictionary<string, AnimationClip>(StringComparer.Ordinal);
            string animDir = SupW01ADir + "/Animations";
            for (int i = 0; i < animNames.Length; i++)
            {
                string nm = animNames[i];
                string ap = animDir + "/ANIM_SUP_W01_A_" + nm + ".fbx";
                AssetDatabase.ImportAsset(ap, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
                ModelImporter aImp = AssetImporter.GetAtPath(ap) as ModelImporter;
                if (aImp != null)
                {
                    if (skAvatar != null)
                    {
                        aImp.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
                        aImp.sourceAvatar = skAvatar;
                    }
                    ModelImporterClipAnimation[] defClips = aImp.defaultClipAnimations;
                    if (defClips != null && defClips.Length > 0)
                    {
                        defClips[0].name = nm;
                        defClips[0].loopTime = animLoops[i];
                        aImp.clipAnimations = new ModelImporterClipAnimation[] { defClips[0] };
                    }
                    aImp.SaveAndReimport();
                }
                UnityEngine.Object[] subs = AssetDatabase.LoadAllAssetsAtPath(ap);
                for (int k = 0; k < subs.Length; k++)
                {
                    AnimationClip cl = subs[k] as AnimationClip;
                    if (cl != null && !cl.name.StartsWith("__preview__", StringComparison.Ordinal)) { clips[nm] = cl; break; }
                }
            }

            // 4. Build AC_SUP_W01_A.controller with all 9 states + transitions
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(SupW01AControllerPath) != null)
            {
                AssetDatabase.DeleteAsset(SupW01AControllerPath);
            }
            AnimatorController ac = AnimatorController.CreateAnimatorControllerAtPath(SupW01AControllerPath);
            ac.AddParameter(CompanionAvatarDriver.ParamSpeed, AnimatorControllerParameterType.Float);
            ac.AddParameter(CompanionAvatarDriver.ParamIsFlying, AnimatorControllerParameterType.Bool);
            ac.AddParameter(CompanionAvatarDriver.ParamIsTalking, AnimatorControllerParameterType.Bool);
            ac.AddParameter(CompanionAvatarDriver.ParamIsExplaining, AnimatorControllerParameterType.Bool);
            ac.AddParameter(CompanionAvatarDriver.ParamTriggerBlink, AnimatorControllerParameterType.Trigger);
            ac.AddParameter(CompanionAvatarDriver.ParamTriggerLand, AnimatorControllerParameterType.Trigger);
            ac.AddParameter(CompanionAvatarDriver.ParamTriggerHappy, AnimatorControllerParameterType.Trigger);
            ac.AddParameter(CompanionAvatarDriver.ParamTriggerSad, AnimatorControllerParameterType.Trigger);

            AnimatorStateMachine sm = ac.layers[0].stateMachine;
            Dictionary<string, AnimatorState> st = new Dictionary<string, AnimatorState>(StringComparer.Ordinal);
            for (int i = 0; i < animNames.Length; i++)
            {
                string nm = animNames[i];
                AnimatorState s = sm.AddState(nm, new Vector3(260f + (i % 3) * 240f, (i / 3) * 90f, 0f));
                if (clips.ContainsKey(nm)) s.motion = clips[nm];
                st[nm] = s;
                if (nm == "Idle") sm.defaultState = s;
            }
            AddCondTransition(st["Idle"], st["Walk"], 0.12f, AnimatorConditionMode.Greater, CompanionAvatarDriver.ParamSpeed, 0.05f);
            AddCondTransition(st["Walk"], st["Idle"], 0.12f, AnimatorConditionMode.Less, CompanionAvatarDriver.ParamSpeed, 0.05f);
            AddBoolTransition(st["Idle"], st["Fly"], 0.10f, CompanionAvatarDriver.ParamIsFlying, true);
            AddBoolTransition(st["Walk"], st["Fly"], 0.10f, CompanionAvatarDriver.ParamIsFlying, true);
            AddBoolTransition(st["Fly"], st["Land"], 0.08f, CompanionAvatarDriver.ParamIsFlying, false);
            AddBoolTransition(st["Idle"], st["Talk"], 0.10f, CompanionAvatarDriver.ParamIsTalking, true);
            AddBoolTransition(st["Talk"], st["Idle"], 0.10f, CompanionAvatarDriver.ParamIsTalking, false);
            AddBoolTransition(st["Idle"], st["Explain"], 0.12f, CompanionAvatarDriver.ParamIsExplaining, true);
            AddBoolTransition(st["Explain"], st["Idle"], 0.12f, CompanionAvatarDriver.ParamIsExplaining, false);
            string[][] trigStates = new string[][]
            {
                new string[] { "Blink", CompanionAvatarDriver.ParamTriggerBlink, "0.04" },
                new string[] { "Land", CompanionAvatarDriver.ParamTriggerLand, "0.08" },
                new string[] { "Happy", CompanionAvatarDriver.ParamTriggerHappy, "0.10" },
                new string[] { "Sad", CompanionAvatarDriver.ParamTriggerSad, "0.14" },
            };
            for (int i = 0; i < trigStates.Length; i++)
            {
                AnimatorState target = st[trigStates[i][0]];
                float blend = float.Parse(trigStates[i][2], System.Globalization.CultureInfo.InvariantCulture);
                AnimatorStateTransition any = sm.AddAnyStateTransition(target);
                any.duration = blend; any.hasExitTime = false; any.canTransitionToSelf = false;
                any.AddCondition(AnimatorConditionMode.If, 0f, trigStates[i][1]);
                AnimatorStateTransition back = target.AddTransition(st["Idle"]);
                back.hasExitTime = true; back.exitTime = 0.92f; back.duration = 0.12f;
            }
            EditorUtility.SetDirty(ac);

            // 5. Assemble PF_SUP_W01_A.prefab
            GameObject skPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(SupW01ASkFbxPath);
            GameObject rootGo = new GameObject("PF_SUP_W01_A");
            try
            {
                GameObject modelInst = (GameObject)PrefabUtility.InstantiatePrefab(skPrefab);
                modelInst.transform.SetParent(rootGo.transform, false);
                Animator anim = modelInst.GetComponent<Animator>();
                if (anim == null) anim = modelInst.AddComponent<Animator>();
                anim.runtimeAnimatorController = ac;
                if (skAvatar != null) anim.avatar = skAvatar;
                anim.applyRootMotion = false;

                SkinnedMeshRenderer lod0Smr = null;
                SkinnedMeshRenderer[] smrs = modelInst.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                for (int i = 0; i < smrs.Length; i++)
                {
                    if (smrs[i].name.EndsWith("_LOD0", StringComparison.OrdinalIgnoreCase)) { lod0Smr = smrs[i]; break; }
                }
                LipSyncDriver lip = rootGo.AddComponent<LipSyncDriver>();
                CompanionAvatarDriver drv = rootGo.AddComponent<CompanionAvatarDriver>();
                drv.ConfigureReferences("SUP_W01_A", anim, lod0Smr, lip, 1);

                PrefabUtility.SaveAsPrefabAsset(rootGo, SupW01APrefabPath);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(rootGo);
            }
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            // 6. Validate against sup_w01_a_contract.json
            AssetValidationReport rep = EiraniaAssetValidator.ValidateSupportingCharacterAsset(SupW01ASkFbxPath);
            if (!rep.Passed)
            {
                throw new InvalidOperationException("SUP_W01_A validation FAILED: " + string.Join(" | ", rep.Errors.ToArray()));
            }
            string warnStr = rep.Warnings.Count > 0 ? string.Join("; ", rep.Warnings.ToArray()) : "none";
            Debug.Log(string.Format(
                "[EIRANIA-SUP-W01-A] PASS lod0={0} lod1={1} lod2={2} lodGroup={3}({4}) bones={5} shapes={6} mats={7} clips={8} height={9:0.000}m pivot=({10:0.000},{11:0.000},{12:0.000}) warnings={13}",
                rep.TriangleCount, rep.Lod1TriangleCount, rep.Lod2TriangleCount,
                rep.HasLodGroup, rep.LodLevelCount, rep.BoneCount, rep.BlendShapeCount,
                rep.MaterialCount, clips.Count, rep.BoundsHeightMeters,
                rep.PivotOffset.x, rep.PivotOffset.y, rep.PivotOffset.z, warnStr));
        }

        /// <summary>
        /// Builds/validates SUP_W01_A and captures an offscreen 640x640 Unity 6.3 URP preview of PF_SUP_W01_A.
        /// </summary>
        public static void CaptureSupW01AUnityPreview()
        {
            SetupAndValidateSupW01A();
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(SupW01APrefabPath);
            Scene temp = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SceneManager.SetActiveScene(temp);
            RenderTexture rt = null;
            Texture2D tex = null;
            bool prevSrp = GraphicsSettings.useScriptableRenderPipelineBatching;
            try
            {
                GraphicsSettings.useScriptableRenderPipelineBatching = false;
                GameObject inst = UnityEngine.Object.Instantiate(prefab, Vector3.zero, Quaternion.identity);
                // Ensure only LOD0 renders cleanly for close-up preview
                GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
                ground.transform.position = Vector3.zero;
                ground.transform.localScale = new Vector3(2f, 1f, 2f);
                Renderer gr = ground.GetComponent<Renderer>();
                if (gr != null)
                {
                    Shader unlit = Shader.Find("Universal Render Pipeline/Unlit");
                    Material gm = new Material(unlit != null ? unlit : gr.sharedMaterial.shader);
                    gm.SetColor("_BaseColor", new Color(0.95f, 0.91f, 0.83f, 1f));
                    gr.sharedMaterial = gm;
                }
                GameObject lightGo = new GameObject("KeyLight");
                Light light = lightGo.AddComponent<Light>();
                light.type = LightType.Directional;
                light.intensity = 1.25f;
                light.color = new Color(1.0f, 0.97f, 0.90f, 1f);
                lightGo.transform.rotation = Quaternion.Euler(35f, 150f, 0f);
                RenderSettings.ambientMode = AmbientMode.Trilight;
                RenderSettings.ambientSkyColor = new Color(0.86f, 0.90f, 0.92f, 1f);
                RenderSettings.ambientEquatorColor = new Color(0.78f, 0.76f, 0.72f, 1f);
                RenderSettings.ambientGroundColor = new Color(0.58f, 0.52f, 0.44f, 1f);

                GameObject camGo = new GameObject("PreviewCam");
                Camera cam = camGo.AddComponent<Camera>();
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.98f, 0.95f, 0.89f, 1f);
                cam.fieldOfView = 34f;
                cam.nearClipPlane = 0.05f;
                cam.farClipPlane = 30f;
                // Model faces +Z in Unity (Blender -Y exported with axis_forward=-Z -> Unity +Z)
                camGo.transform.position = new Vector3(0.32f, 0.34f, 1.02f);
                camGo.transform.LookAt(new Vector3(0f, 0.24f, 0f));

                rt = new RenderTexture(640, 640, 24, RenderTextureFormat.ARGB32);
                cam.targetTexture = rt;
                cam.Render();

                RenderTexture prevActive = RenderTexture.active;
                RenderTexture.active = rt;
                tex = new Texture2D(640, 640, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, 640, 640), 0, 0);
                tex.Apply();
                RenderTexture.active = prevActive;

                string outPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "art-source", "supporting", "sup_w01", "renders_3d", "sup_w01_a_unity_preview.png"));
                Directory.CreateDirectory(Path.GetDirectoryName(outPath));
                byte[] png = tex.EncodeToPNG();
                File.WriteAllBytes(outPath, png);
                Debug.Log(string.Format("[EIRANIA-SUP-W01-A-PREVIEW] PASS out={0} bytes={1} gpu={2}", outPath, png.Length, SystemInfo.graphicsDeviceName));
                UnityEngine.Object.DestroyImmediate(inst);
            }
            finally
            {
                GraphicsSettings.useScriptableRenderPipelineBatching = prevSrp;
                if (rt != null) { rt.Release(); UnityEngine.Object.DestroyImmediate(rt); }
                if (tex != null) UnityEngine.Object.DestroyImmediate(tex);
            }
        }

        /// <summary>
        /// Configures shared URP Mobile materials for the 4 M3 W01 ground props
        /// (PROP_W01_LETTER_STUMP, GRASS_TUFT, LOW_ROCK_A, LOW_ROCK_B) and painterly clearing floor,
        /// remaps FBX embedded materials, and validates each prop against mobile budgets.
        /// </summary>
        public static void SetupAndValidateW01Props()
        {
            string albPath = W01PropsTexDir + "/T_PROP_W01_Props_Albedo.png";
            string aoPath = W01PropsTexDir + "/T_PROP_W01_Props_AO.png";
            string gndPath = W01PropsTexDir + "/T_W01_Clearing_Ground.png";
            foreach (string tp in new string[] { albPath, aoPath, gndPath })
            {
                AssetDatabase.ImportAsset(tp, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
                TextureImporter ti = AssetImporter.GetAtPath(tp) as TextureImporter;
                if (ti != null)
                {
                    bool wantSrgb = !tp.EndsWith("_AO.png", StringComparison.OrdinalIgnoreCase);
                    if (ti.sRGBTexture != wantSrgb || ti.maxTextureSize != 512)
                    {
                        ti.sRGBTexture = wantSrgb;
                        ti.maxTextureSize = 512;
                        ti.SaveAndReimport();
                    }
                }
            }

            // Reimport M4-polished Lenteru & Tree albedo textures so Unity picks up updates immediately
            AssetDatabase.ImportAsset(SupW01ADir + "/Textures/T_SUP_W01_A_Albedo.png", ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
            AssetDatabase.ImportAsset(MagicalTreeTexDir + "/T_PROP_W01_Tree_Albedo.png", ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);

            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (urpLit == null) throw new InvalidOperationException("URP/Lit shader not found");
            Directory.CreateDirectory(Path.Combine(Application.dataPath, "..", W01PropsMatDir));

            string matAtlasPath = W01PropsMatDir + "/M_W01_Props_Atlas.mat";
            Material mAtlas = AssetDatabase.LoadAssetAtPath<Material>(matAtlasPath) ?? new Material(urpLit);
            if (string.IsNullOrEmpty(AssetDatabase.GetAssetPath(mAtlas))) AssetDatabase.CreateAsset(mAtlas, matAtlasPath);
            mAtlas.shader = urpLit;
            mAtlas.SetColor("_BaseColor", Color.white);
            mAtlas.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(albPath));
            Texture2D texAo = AssetDatabase.LoadAssetAtPath<Texture2D>(aoPath);
            if (texAo != null) { mAtlas.SetTexture("_OcclusionMap", texAo); mAtlas.SetFloat("_OcclusionStrength", 0.30f); }
            mAtlas.SetFloat("_Metallic", 0f);
            mAtlas.SetFloat("_Smoothness", 0.22f);
            EditorUtility.SetDirty(mAtlas);

            string matGlowPath = W01PropsMatDir + "/M_W01_Props_Glow.mat";
            Material mGlow = AssetDatabase.LoadAssetAtPath<Material>(matGlowPath) ?? new Material(urpLit);
            if (string.IsNullOrEmpty(AssetDatabase.GetAssetPath(mGlow))) AssetDatabase.CreateAsset(mGlow, matGlowPath);
            mGlow.shader = urpLit;
            Color gold = new Color(1.0f, 0.82f, 0.28f, 1f);
            mGlow.SetColor("_BaseColor", gold);
            mGlow.EnableKeyword("_EMISSION");
            mGlow.SetColor("_EmissionColor", gold * 1.45f);
            mGlow.SetFloat("_Smoothness", 0.45f);
            EditorUtility.SetDirty(mGlow);

            string matGndPath = W01PropsMatDir + "/M_W01_Clearing_Ground.mat";
            Material mGnd = AssetDatabase.LoadAssetAtPath<Material>(matGndPath) ?? new Material(urpLit);
            if (string.IsNullOrEmpty(AssetDatabase.GetAssetPath(mGnd))) AssetDatabase.CreateAsset(mGnd, matGndPath);
            mGnd.shader = urpLit;
            mGnd.SetColor("_BaseColor", Color.white);
            mGnd.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(gndPath));
            mGnd.SetFloat("_Metallic", 0f);
            mGnd.SetFloat("_Smoothness", 0.14f);
            EditorUtility.SetDirty(mGnd);
            AssetDatabase.SaveAssets();

            var propSpecs = new (string name, int maxTris, int maxMats, float minH, float maxH)[]
            {
                ("PROP_W01_LETTER_STUMP", 1800, 2, 0.45f, 0.56f),
                ("PROP_W01_GRASS_TUFT",   300,  1, 0.15f, 0.40f),
                ("PROP_W01_LOW_ROCK_A",   400,  1, 0.15f, 0.45f),
                ("PROP_W01_LOW_ROCK_B",   420,  1, 0.12f, 0.40f),
            };
            foreach (var sp in propSpecs)
            {
                string fbxPath = W01PropsDir + "/" + sp.name + ".fbx";
                AssetDatabase.ImportAsset(fbxPath, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
                ModelImporter imp = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
                if (imp == null) throw new InvalidOperationException("Missing prop FBX: " + fbxPath);
                imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "M_W01_Props_Atlas"), mAtlas);
                if (sp.maxMats >= 2) imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "M_W01_Props_Glow"), mGlow);
                imp.SaveAndReimport();

                AssetValidationReport rep = EiraniaAssetValidator.ValidatePropAsset(fbxPath, sp.maxTris, sp.maxMats, sp.minH, sp.maxH, true);
                if (!rep.Passed) throw new InvalidOperationException(sp.name + " validation FAILED: " + string.Join(" | ", rep.Errors.ToArray()));
                Debug.Log(string.Format("[EIRANIA-W01-PROP] PASS {0} lod0={1} lod1={2} lod2={3} mats={4} h={5:0.000}m",
                    sp.name, rep.TriangleCount, rep.Lod1TriangleCount, rep.Lod2TriangleCount, rep.MaterialCount, rep.BoundsHeightMeters));
            }
            AssetDatabase.SaveAssets();
        }

        /// <summary>
        /// Sets up M3 props + M4 polished textures, wires all approved W01 assets into
        /// W01_LetterForest.unity via serialized references, and optionally captures a DX11 preview
        /// when EIRANIA_W01_PREVIEW_OUT is set.
        /// </summary>
        [MenuItem("EIRANIA/Wire W01_LetterForest Approved 3D Assets")]
        public static void WireW01LetterForestAssets()
        {
            SetupAndValidateW01Props();
            const string scenePath = "Assets/_Eirania/Scenes/W01_LetterForest.unity";
            GameObject compPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(SupW01APrefabPath);
            GameObject treePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(MagicalTreeFbxAssetPath);
            GameObject stumpPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(W01PropsDir + "/PROP_W01_LETTER_STUMP.fbx");
            GameObject grassPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(W01PropsDir + "/PROP_W01_GRASS_TUFT.fbx");
            GameObject rockAPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(W01PropsDir + "/PROP_W01_LOW_ROCK_A.fbx");
            GameObject rockBPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(W01PropsDir + "/PROP_W01_LOW_ROCK_B.fbx");
            Material groundMat = AssetDatabase.LoadAssetAtPath<Material>(W01PropsMatDir + "/M_W01_Clearing_Ground.mat");
            if (compPrefab == null || treePrefab == null || stumpPrefab == null || grassPrefab == null || rockAPrefab == null || rockBPrefab == null || groundMat == null)
                throw new InvalidOperationException("One or more W01_LetterForest assets failed to load.");

            Scene sc = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            LetterForestSceneController ctrl = UnityEngine.Object.FindFirstObjectByType<LetterForestSceneController>();
            if (ctrl == null) throw new InvalidOperationException("LetterForestSceneController not found in " + scenePath);

            SerializedObject so = new SerializedObject(ctrl);
            so.FindProperty("_companionPrefab").objectReferenceValue = compPrefab;
            so.FindProperty("_magicalTreePrefab").objectReferenceValue = treePrefab;
            so.FindProperty("_stumpPrefab").objectReferenceValue = stumpPrefab;
            so.FindProperty("_grassTuftPrefab").objectReferenceValue = grassPrefab;
            so.FindProperty("_lowRockAPrefab").objectReferenceValue = rockAPrefab;
            so.FindProperty("_lowRockBPrefab").objectReferenceValue = rockBPrefab;
            so.FindProperty("_groundMaterial").objectReferenceValue = groundMat;
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(sc);
            if (!EditorSceneManager.SaveScene(sc)) throw new InvalidOperationException("Failed to save " + scenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("[EIRANIA-W01-WIRE] PASS scene=" + scenePath + " wired=7 assets (companion, tree, stump, grass, rockA, rockB, groundMat)");

            string previewOut = Environment.GetEnvironmentVariable("EIRANIA_W01_PREVIEW_OUT");
            if (string.IsNullOrEmpty(previewOut)) return;

            Scene temp = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SceneManager.SetActiveScene(temp);
            RenderTexture rt = null;
            Texture2D tex = null;
            bool prevSrp = GraphicsSettings.useScriptableRenderPipelineBatching;
            try
            {
                GraphicsSettings.useScriptableRenderPipelineBatching = false;
                Shader unlit = Shader.Find("Universal Render Pipeline/Unlit");
                GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                ground.transform.position = new Vector3(0f, -0.15f, 0f);
                ground.transform.localScale = new Vector3(14f, 0.15f, 14f);
                Renderer gr = ground.GetComponent<Renderer>();
                // Textured URP/Unlit preview floor avoids GT 610 CBuffer collapse while showing painted meadow
                if (gr != null && unlit != null) { Material gm = new Material(unlit); gm.SetTexture("_BaseMap", groundMat.GetTexture("_BaseMap")); gm.SetColor("_BaseColor", Color.white); gr.sharedMaterial = gm; }

                Vector3[] treePos = new Vector3[] { new Vector3(-4.2f, 0f, 2.2f), new Vector3(-2.6f, 0f, 3.8f), new Vector3(0f, 0f, 4.4f), new Vector3(2.8f, 0f, 3.6f), new Vector3(4.3f, 0f, 2.0f) };
                float[] treeYaw = new float[] { 18f, 102f, 210f, 295f, 56f };
                float[] treeScale = new float[] { 0.96f, 1.08f, 1.12f, 1.02f, 0.92f };
                for (int i = 0; i < treePos.Length; i++)
                {
                    GameObject t = UnityEngine.Object.Instantiate(treePrefab, treePos[i], Quaternion.Euler(0f, treeYaw[i], 0f));
                    t.transform.localScale = Vector3.one * treeScale[i];
                }
                Vector3[] grassPos = new Vector3[]
                {
                    new Vector3(-3.3f, 0f, 1.4f), new Vector3(-3.8f, 0f, 2.9f), new Vector3(-1.8f, 0f, 2.9f),
                    new Vector3(-0.9f, 0f, 3.6f), new Vector3(0.8f, 0f, 3.4f),  new Vector3(2.1f, 0f, 2.7f),
                    new Vector3(3.5f, 0f, 2.5f),  new Vector3(3.9f, 0f, 1.1f),  new Vector3(2.2f, 0f, 0.4f),
                    new Vector3(0.6f, 0f, 1.3f),  new Vector3(-1.3f, 0f, 1.4f), new Vector3(-3.1f, 0f, -0.3f)
                };
                for (int i = 0; i < grassPos.Length; i++)
                {
                    GameObject g = UnityEngine.Object.Instantiate(grassPrefab, grassPos[i], Quaternion.Euler(0f, (i * 67f) % 360f, 0f));
                    g.transform.localScale = Vector3.one * (0.85f + (i % 4) * 0.14f);
                }
                Vector3[] rockPos = new Vector3[]
                {
                    new Vector3(-3.5f, 0f, 1.9f), new Vector3(-1.5f, 0f, 3.4f), new Vector3(1.2f, 0f, 3.8f),
                    new Vector3(3.4f, 0f, 2.1f),  new Vector3(2.4f, 0f, 1.0f),  new Vector3(-3.4f, 0f, 0.4f)
                };
                for (int i = 0; i < rockPos.Length; i++)
                {
                    GameObject rk = UnityEngine.Object.Instantiate(i % 2 == 0 ? rockAPrefab : rockBPrefab, rockPos[i], Quaternion.Euler(0f, (i * 83f) % 360f, 0f));
                    rk.transform.localScale = Vector3.one * (0.85f + (i % 3) * 0.16f);
                }

                UnityEngine.Object.Instantiate(stumpPrefab, new Vector3(1.4f, 0f, 0.8f), Quaternion.Euler(0f, 22f, 0f));
                UnityEngine.Object.Instantiate(compPrefab, new Vector3(1.4f, 0.50f, 0.8f), Quaternion.Euler(0f, 195f, 0f));

                GameObject lightGo = new GameObject("KeyLight");
                Light l = lightGo.AddComponent<Light>();
                l.type = LightType.Directional;
                l.intensity = 1.25f;
                l.color = new Color(1.0f, 0.97f, 0.90f, 1f);
                lightGo.transform.rotation = Quaternion.Euler(38f, 30f, 0f);
                RenderSettings.ambientMode = AmbientMode.Trilight;
                RenderSettings.ambientSkyColor = new Color(0.84f, 0.92f, 0.98f, 1f);
                RenderSettings.ambientEquatorColor = new Color(0.80f, 0.82f, 0.76f, 1f);
                RenderSettings.ambientGroundColor = new Color(0.52f, 0.58f, 0.42f, 1f);

                GameObject camGo = new GameObject("PreviewCam");
                Camera cam = camGo.AddComponent<Camera>();
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.74f, 0.89f, 0.98f, 1f);
                cam.fieldOfView = 42f;
                cam.nearClipPlane = 0.1f;
                cam.farClipPlane = 50f;
                camGo.transform.position = new Vector3(0.9f, 1.9f, -3.6f);
                camGo.transform.LookAt(new Vector3(0.3f, 1.10f, 1.6f));

                rt = new RenderTexture(960, 540, 24, RenderTextureFormat.ARGB32);
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture prev = RenderTexture.active;
                RenderTexture.active = rt;
                tex = new Texture2D(960, 540, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, 960, 540), 0, 0);
                tex.Apply();
                RenderTexture.active = prev;

                string fullOut = Path.GetFullPath(previewOut);
                Directory.CreateDirectory(Path.GetDirectoryName(fullOut));
                byte[] png = tex.EncodeToPNG();
                File.WriteAllBytes(fullOut, png);
                Debug.Log("[EIRANIA-W01-PREVIEW] PASS out=" + fullOut + " bytes=" + png.Length + " gpu=" + SystemInfo.graphicsDeviceName);
            }
            finally
            {
                GraphicsSettings.useScriptableRenderPipelineBatching = prevSrp;
                if (rt != null) { rt.Release(); UnityEngine.Object.DestroyImmediate(rt); }
                if (tex != null) UnityEngine.Object.DestroyImmediate(tex);
            }
        }

        /// <summary>
        /// M5: Builds an Android ARM64 IL2CPP APK containing all enabled BuildSettings scenes.
        /// Output path defaults to ../Builds/Eirania_M5_ARM64.apk or EIRANIA_APK_OUT env var.
        /// </summary>
        [MenuItem("EIRANIA/Build Android ARM64 APK (M5)")]
        public static void BuildAndroidArm64Apk()
        {
            string outPath = Environment.GetEnvironmentVariable("EIRANIA_APK_OUT");
            if (string.IsNullOrEmpty(outPath))
                outPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Builds", "Eirania_M5_ARM64.apk"));
            Directory.CreateDirectory(Path.GetDirectoryName(outPath));

            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            {
                if (!EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android))
                    throw new InvalidOperationException("Failed to switch build target to Android.");
            }
            EditorUserBuildSettings.buildAppBundle = false;
            PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;

            var scenes = new List<string>();
            foreach (EditorBuildSettingsScene s in EditorBuildSettings.scenes)
            {
                if (s.enabled && !string.IsNullOrEmpty(s.path)) scenes.Add(s.path);
            }
            if (scenes.Count == 0) throw new InvalidOperationException("No enabled scenes in BuildSettings.");

            var opts = new BuildPlayerOptions
            {
                scenes = scenes.ToArray(),
                locationPathName = outPath,
                target = BuildTarget.Android,
                options = BuildOptions.CompressWithLz4HC,
            };
            BuildReport report = BuildPipeline.BuildPlayer(opts);
            BuildSummary sum = report.summary;
            if (sum.result != BuildResult.Succeeded)
            {
                throw new InvalidOperationException(string.Format("Android APK build FAILED: result={0} errors={1} warnings={2}", sum.result, sum.totalErrors, sum.totalWarnings));
            }
            Debug.Log(string.Format("[EIRANIA-M5-APK] PASS out={0} bytes={1} time={2:0.0}s errors={3} warnings={4} scenes={5}",
                sum.outputPath, sum.totalSize, sum.totalTime.TotalSeconds, sum.totalErrors, sum.totalWarnings, scenes.Count));
        }

        private static void AddCondTransition(AnimatorState from, AnimatorState to, float duration, AnimatorConditionMode mode, string param, float threshold)
        {
            AnimatorStateTransition t = from.AddTransition(to);
            t.hasExitTime = false;
            t.duration = duration;
            t.AddCondition(mode, threshold, param);
        }

        private static void AddBoolTransition(AnimatorState from, AnimatorState to, float duration, string param, bool value)
        {
            AnimatorStateTransition t = from.AddTransition(to);
            t.hasExitTime = false;
            t.duration = duration;
            t.AddCondition(value ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot, 0f, param);
        }
    }
}
