using System.Collections.Generic;
using System.IO;
using Eirania.App;
using Eirania.Core;
using Eirania.Editor;
using Eirania.Localization;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Eirania.Tests.UnityEditMode
{
    public sealed class EiraniaM3PipelineTests
    {
        [Test]
        public void M3_ContractsExistAndLoadCleanly()
        {
            TextAsset rig = Resources.Load<TextAsset>("Contracts/shared_rig_contract");
            TextAsset anim = Resources.Load<TextAsset>("Contracts/animation_states_contract");
            TextAsset vis = Resources.Load<TextAsset>("Contracts/viseme_metadata_contract");
            TextAsset vo = Resources.Load<TextAsset>("Contracts/w01_vo_manifest");

            Assert.IsNotNull(rig, "Missing shared_rig_contract.json");
            Assert.IsNotNull(anim, "Missing animation_states_contract.json");
            Assert.IsNotNull(vis, "Missing viseme_metadata_contract.json");
            Assert.IsNotNull(vo, "Missing w01_vo_manifest.json");

            EiraniaAssetValidator.SharedRigSpec spec = EiraniaAssetValidator.LoadContract();
            Assert.AreEqual(37, spec.CoreBones.Count, "Expected 37 core deform bones");
            Assert.AreEqual(18, spec.RequiredBlendShapes.Count, "Expected 18 required blendshapes");
            Assert.AreEqual(1.00f, spec.TargetHeight, 0.001f);
            Assert.AreEqual(10000, spec.MaxTris);
            Assert.AreEqual(2, spec.MaxMaterials);
        }

        [Test]
        public void M3_SharedAnimatorController_Has11StatesAnd11Parameters()
        {
            AnimatorController ac = AssetDatabase.LoadAssetAtPath<AnimatorController>(EiraniaM3PipelineBuilder.SharedControllerPath);
            Assert.IsNotNull(ac, "Missing AC_Eirania_SharedCharacter.controller");
            Assert.AreEqual(11, ac.parameters.Length, "Expected 11 Animator parameters");

            HashSet<string> states = new HashSet<string>();
            ChildAnimatorState[] childStates = ac.layers[0].stateMachine.states;
            for (int i = 0; i < childStates.Length; i++) states.Add(childStates[i].state.name);
            Assert.AreEqual(11, states.Count, "Expected 11 Animator states");

            string[] required = new string[]
            {
                "Idle", "Walking", "Running", "Jumping", "Talking",
                "Happy", "Sad", "Surprised", "Celebrating", "Interaction", "Sleepy_Rest"
            };
            for (int i = 0; i < required.Length; i++)
            {
                Assert.IsTrue(states.Contains(required[i]), "Missing Animator state: " + required[i]);
            }
            Assert.AreEqual("Idle", ac.layers[0].stateMachine.defaultState.name);
        }

        [Test]
        public void M3_ModelImportPostprocessor_MatchesManagedArtPaths()
        {
            Assert.IsTrue(EiraniaModelImportPostprocessor.IsManagedArtPath("Assets/_Eirania/Art/Characters/CHAR_MC_BOY_01/SK_BOY.fbx"));
            Assert.IsTrue(EiraniaModelImportPostprocessor.IsManagedArtPath("Assets/_Eirania/Art/Supporting/SUP_W01/SK_SUP.fbx"));
            Assert.IsTrue(EiraniaModelImportPostprocessor.IsManagedArtPath("Assets/_Eirania/Art/Environments/W01_Test/PROP_W01_MAGICAL_TREE_TEST.fbx"));
            Assert.IsTrue(EiraniaModelImportPostprocessor.IsManagedArtPath("Assets/_Eirania/Art/_PipelineTest/SK_DUMMY_RIG_TEST.fbx"));
            Assert.IsFalse(EiraniaModelImportPostprocessor.IsManagedArtPath("Assets/Settings/Mobile_RPAsset.asset"));
        }

        [Test]
        public void M3_MagicalTreeProp_ValidatesWhenPresent()
        {
            string fullPath = Path.Combine(Application.dataPath, "..", EiraniaM3PipelineBuilder.MagicalTreeFbxAssetPath);
            if (!File.Exists(fullPath))
            {
                Assert.Pass("Experimental tree prop not staged; skipped.");
            }
            AssetValidationReport rep = EiraniaAssetValidator.ValidatePropAsset(
                EiraniaM3PipelineBuilder.MagicalTreeFbxAssetPath, 4000, 2, 3.20f, 4.80f, true);
            Assert.IsTrue(rep.Passed, string.Join(" | ", rep.Errors.ToArray()));
            Assert.LessOrEqual(rep.TriangleCount, 4000);
            Assert.LessOrEqual(rep.MaterialCount, 2);
            Assert.IsTrue(rep.HasLodGroup, "Expected Unity LODGroup auto-created from _LOD0/_LOD1/_LOD2");
            Assert.GreaterOrEqual(rep.LodLevelCount, 3);
            Assert.Greater(rep.Lod1TriangleCount, 0);
            Assert.Less(rep.Lod1TriangleCount, rep.TriangleCount);
            Assert.Greater(rep.Lod2TriangleCount, 0);
            Assert.Less(rep.Lod2TriangleCount, rep.Lod1TriangleCount);
            Assert.AreEqual(0f, rep.PivotOffset.y, 0.05f);
        }

        [Test]
        public void M3_SupW01A_ContractPrefabAndAnimator_Valid()
        {
            TextAsset c = Resources.Load<TextAsset>("Contracts/sup_w01_a_contract");
            Assert.IsNotNull(c, "Missing sup_w01_a_contract.json");
            Dictionary<string, object> root = SimpleJson.Parse(c.text) as Dictionary<string, object>;
            Assert.AreEqual("SUP_W01_A", root["character_id"] as string);

            AssetValidationReport rep = EiraniaAssetValidator.ValidateSupportingCharacterAsset(EiraniaM3PipelineBuilder.SupW01ASkFbxPath);
            Assert.IsTrue(rep.Passed, string.Join(" | ", rep.Errors.ToArray()));
            Assert.AreEqual(14, rep.BoneCount);
            Assert.AreEqual(9, rep.BlendShapeCount);
            Assert.LessOrEqual(rep.TriangleCount, 2400);
            Assert.LessOrEqual(rep.MaterialCount, 2);
            Assert.AreEqual(0.50f, rep.BoundsHeightMeters, 0.02f);
            Assert.AreEqual(0f, rep.PivotOffset.y, 0.02f);
            Assert.IsTrue(rep.HasLodGroup && rep.LodLevelCount >= 3);

            AnimatorController ac = AssetDatabase.LoadAssetAtPath<AnimatorController>(EiraniaM3PipelineBuilder.SupW01AControllerPath);
            Assert.IsNotNull(ac, "Missing AC_SUP_W01_A.controller");
            ChildAnimatorState[] states = ac.layers[0].stateMachine.states;
            Dictionary<string, Motion> stateMap = new Dictionary<string, Motion>();
            for (int i = 0; i < states.Length; i++) stateMap[states[i].state.name] = states[i].state.motion;
            string[] expected = new string[] { "Idle", "Blink", "Fly", "Land", "Walk", "Talk", "Happy", "Sad", "Explain" };
            Assert.AreEqual(9, stateMap.Count, "Expected exactly 9 states in AC_SUP_W01_A");
            for (int i = 0; i < expected.Length; i++)
            {
                Assert.IsTrue(stateMap.ContainsKey(expected[i]), "Missing state: " + expected[i]);
                Assert.IsNotNull(stateMap[expected[i]], "Missing AnimationClip motion on state: " + expected[i]);
            }

            GameObject pf = AssetDatabase.LoadAssetAtPath<GameObject>(EiraniaM3PipelineBuilder.SupW01APrefabPath);
            Assert.IsNotNull(pf, "Missing PF_SUP_W01_A.prefab");
            CompanionAvatarDriver drv = pf.GetComponent<CompanionAvatarDriver>();
            LipSyncDriver lip = pf.GetComponent<LipSyncDriver>();
            Animator anim = pf.GetComponentInChildren<Animator>();
            Assert.IsNotNull(drv);
            Assert.IsNotNull(lip);
            Assert.IsNotNull(anim);
            Assert.IsNotNull(anim.runtimeAnimatorController);
            Assert.IsNotNull(anim.avatar);
            Assert.AreEqual("SUP_W01_A", drv.CharacterId);
        }

        [Test]
        public void M3_CharacterAnimatorDriver_And_LipSyncDriver_WorkOnGreyboxAndTimeline()
        {
            GameObject go = GreyboxAvatarFactory.Create(CharacterRoster.Girl02, null, Vector3.zero);
            try
            {
                CharacterAnimatorDriver drv = go.GetComponent<CharacterAnimatorDriver>();
                LipSyncDriver lip = go.GetComponent<LipSyncDriver>();
                Assert.IsNotNull(drv);
                Assert.IsNotNull(lip);
                Assert.AreEqual(CharacterRoster.Girl02, drv.CharacterId);
                Assert.AreEqual(CharacterAnimationState.Idle, drv.CurrentState);

                drv.SetMoveSpeed(1.2f);
                Assert.AreEqual(CharacterAnimationState.Walking, drv.CurrentState);
                drv.SetMoveSpeed(2.4f);
                Assert.AreEqual(CharacterAnimationState.Running, drv.CurrentState);
                drv.SetMoveSpeed(0f);
                drv.SetTalking(true);
                Assert.IsTrue(drv.IsTalking);
                Assert.AreEqual(CharacterAnimationState.Talking, drv.CurrentState);
                drv.SetTalking(false);

                drv.PlayHappy();
                Assert.AreEqual(CharacterAnimationState.Happy, drv.CurrentState);
                Assert.AreEqual(CharacterExpression.Happy, drv.CurrentExpression);
                drv.PlaySadSoft();
                Assert.AreEqual(CharacterAnimationState.Sad, drv.CurrentState);
                drv.PlayInteraction(2);
                Assert.AreEqual(CharacterAnimationState.Interaction, drv.CurrentState);
                Assert.AreEqual(2, drv.LastHintLevel);
                drv.PlayCelebrating();
                Assert.AreEqual(CharacterAnimationState.Celebrating, drv.CurrentState);
                drv.SetResting(true);
                Assert.AreEqual(CharacterAnimationState.Sleepy_Rest, drv.CurrentState);

                // Verify LipSyncDriver parses sample_payload from viseme_metadata_contract.json
                TextAsset vis = Resources.Load<TextAsset>("Contracts/viseme_metadata_contract");
                Dictionary<string, object> root = SimpleJson.Parse(vis.text) as Dictionary<string, object>;
                string sampleJson = SimpleJson.Serialize(root["sample_payload"]);
                Assert.IsTrue(lip.LoadVisemeTimelineJson(sampleJson));
                lip.BeginSpeech("id-ID/girl/lf_alpha_a.ogg", 0.4f);
                Assert.IsTrue(lip.IsActive);
                lip.ApplyVisemeFrame(0.85f, 0f, 0.05f, 0f, 0f, 0f);
                Assert.AreEqual(0.85f, lip.GetChannelWeight(0), 0.001f);
                lip.EndSpeech();
                Assert.IsFalse(lip.IsActive);
                Assert.AreEqual(0f, lip.GetChannelWeight(0), 0.001f);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void M3_VoManifest_BalancedProfilesAndNoHardcodedNames()
        {
            TextAsset vo = Resources.Load<TextAsset>("Contracts/w01_vo_manifest");
            Dictionary<string, object> root = SimpleJson.Parse(vo.text) as Dictionary<string, object>;
            List<object> clips = root["clips"] as List<object>;
            Assert.GreaterOrEqual(clips.Count, 100);
            int boy = 0;
            int girl = 0;
            for (int i = 0; i < clips.Count; i++)
            {
                Dictionary<string, object> c = clips[i] as Dictionary<string, object>;
                string vp = c["voice_profile"] as string;
                if (vp == "VOICE_HERO_BOY") boy++;
                else if (vp == "VOICE_HERO_GIRL") girl++;
                string spoken = (c["spoken_text"] as string ?? string.Empty).ToLowerInvariant();
                Assert.IsFalse(spoken.Contains("daru") || spoken.Contains("danis") || spoken.Contains("kinasih") || spoken.Contains("shafia"));
            }
            Assert.AreEqual(boy, girl, "Boy and girl universal VO profiles must have equal clip count");
        }
    }
}
