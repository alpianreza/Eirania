using System;
using System.Collections.Generic;
using System.IO;
using Eirania.App;
using Eirania.Localization;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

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
