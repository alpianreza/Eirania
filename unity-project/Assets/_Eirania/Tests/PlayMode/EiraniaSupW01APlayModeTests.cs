using System.Collections;
using Eirania.App;
using Eirania.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Eirania.Tests.PlayMode
{
    public sealed class EiraniaSupW01APlayModeTests
    {
        [UnityTest]
        public IEnumerator SupW01A_Prefab_InstantiatesAndDrivesAll9StatesAndLipSync()
        {
#if UNITY_EDITOR
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Eirania/Art/Supporting/SUP_W01_A/PF_SUP_W01_A.prefab");
            Assert.IsNotNull(prefab, "PF_SUP_W01_A.prefab must exist");

            GameObject inst = Object.Instantiate(prefab, Vector3.zero, Quaternion.identity);
            try
            {
                yield return null;
                CompanionAvatarDriver drv = inst.GetComponent<CompanionAvatarDriver>();
                ICharacterAvatarView view = drv;
                Assert.IsNotNull(drv);
                Assert.IsNotNull(view);
                Assert.IsTrue(drv.HasBoundAnimator);
                Assert.AreEqual("SUP_W01_A", view.CharacterId);
                Assert.AreEqual(3, drv.LipSync.BoundChannelCount, "Expected jawOpen, mouthEE, mouthO bound natively");

                // Exercise all 9 companion states cleanly without exceptions
                drv.PlayIdle();
                yield return null;
                Assert.AreEqual(CompanionAnimationState.Idle, drv.CurrentCompanionState);

                drv.PlayBlink();
                yield return null;

                view.SetMoveSpeed(0.6f); // Walk
                yield return null;
                Assert.AreEqual(CompanionAnimationState.Walk, drv.CurrentCompanionState);

                drv.SetFlying(true); // Fly
                yield return null;
                Assert.AreEqual(CompanionAnimationState.Fly, drv.CurrentCompanionState);
                Assert.Greater(drv.TargetLanternIntensity, 1.2f);

                drv.PlayLand(); // Land
                yield return null;

                view.SetTalking(true); // Talk + LipSync
                int jawIdx = drv.BodyMesh.sharedMesh.GetBlendShapeIndex("jawOpen");
                Assert.GreaterOrEqual(jawIdx, 0);
                // 1) Direct manual viseme frame drives blendshape immediately
                drv.LipSync.ApplyVisemeFrame(0.8f, 0.2f, 0.1f, 0f, 0f, 0f);
                Assert.AreEqual(0.8f, drv.LipSync.GetChannelWeight(0), 0.001f);
                Assert.AreEqual(80f, drv.BodyMesh.GetBlendShapeWeight(jawIdx), 0.1f);
                // 2) JSON viseme timeline drives active speech across Update() frames
                bool loaded = drv.LipSync.LoadVisemeTimelineJson("{\"fps\":30,\"frames\":[[0.75,0.2,0.1,0,0,0],[0.75,0.2,0.1,0,0,0]]}");
                Assert.IsTrue(loaded, "Expected valid viseme timeline JSON to load");
                drv.LipSync.BeginSpeech("id-ID/girl/lf_alpha_a.ogg", 0.5f);
                yield return null;
                Assert.AreEqual(CompanionAnimationState.Talk, drv.CurrentCompanionState);
                Assert.IsTrue(drv.LipSync.IsActive);
                Assert.Greater(drv.LipSync.GetChannelWeight(0), 0.7f);
                drv.LipSync.EndSpeech();
                view.SetTalking(false);

                view.PlayHappy(); // Happy
                yield return null;
                Assert.AreEqual(CompanionAnimationState.Happy, drv.CurrentCompanionState);
                Assert.Greater(drv.TargetLanternIntensity, 1.5f);

                view.PlaySadSoft(); // Sad
                yield return null;
                Assert.AreEqual(CompanionAnimationState.Sad, drv.CurrentCompanionState);
                Assert.Less(drv.TargetLanternIntensity, 0.9f);

                view.PlayInteraction(1); // Explain
                yield return null;
                Assert.AreEqual(CompanionAnimationState.Explain, drv.CurrentCompanionState);
                drv.SetExplaining(false);
            }
            finally
            {
                Object.DestroyImmediate(inst);
            }
#else
            Assert.Pass("Editor prefab load test skipped on standalone player.");
            yield break;
#endif
        }
    }
}
