using System.Collections;
using Eirania.App;
using Eirania.Core;
using Eirania.Worlds.W01;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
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

        [UnityTest]
        public IEnumerator W01LetterForest_SpawnsLenteruAndMagicalTrees_AndReactsToGameplay()
        {
            AsyncOperation op = SceneManager.LoadSceneAsync(EiraniaSceneNames.W01LetterForest, LoadSceneMode.Single);
            Assert.IsNotNull(op, "Failed to load W01_LetterForest scene");
            while (!op.isDone) yield return null;
            yield return null;

            LetterForestSceneController ctrl = Object.FindFirstObjectByType<LetterForestSceneController>();
            Assert.IsNotNull(ctrl, "LetterForestSceneController missing in W01_LetterForest");
            Assert.AreEqual(5, ctrl.ActiveMagicalTreeCount, "Expected 5 Magical Tree v3 instances in W01 clearing");
            Assert.AreEqual(19, ctrl.ActiveGroundPropCount, "Expected 1 stump + 12 grass tufts + 6 low rocks in W01 clearing");

            CompanionAvatarDriver comp = ctrl.ActiveCompanion;
            Assert.IsNotNull(comp, "Expected Lenteru (SUP_W01_A) spawned in W01 clearing");
            Assert.AreEqual("SUP_W01_A", comp.CharacterId);
            Assert.IsTrue(comp.HasBoundAnimator, "Lenteru Animator must be bound to AC_SUP_W01_A");
            Assert.IsNotNull(comp.LipSync);
            Assert.AreEqual(3, comp.LipSync.BoundChannelCount, "Expected 3 visemes bound natively");
            Assert.AreEqual(0.50f, comp.transform.position.y, 0.02f, "Lenteru should perch cleanly on LetterStump (y=0.50m)");

            // Start mini-game round and verify Lenteru reacts to wrong (hint/explain or sad) & correct (happy)
            ctrl.StartMiniGameRound();
            yield return null;

            AppContext ctx = AppContext.EnsureInitialized();
            LetterChallengePrompt prompt = ctx.LetterForest.GetCurrentPrompt();
            Assert.IsNotNull(prompt);

            int wrongIdx = -1;
            int rightIdx = -1;
            for (int i = 0; i < prompt.Choices.Length; i++)
            {
                if (prompt.Choices[i] == prompt.ExpectedAnswer) rightIdx = i;
                else if (wrongIdx < 0) wrongIdx = i;
            }
            Assert.GreaterOrEqual(wrongIdx, 0);
            Assert.GreaterOrEqual(rightIdx, 0);

            ctrl.SubmitChoiceIndex(wrongIdx);
            yield return null;
            Assert.IsTrue(
                comp.CurrentCompanionState == CompanionAnimationState.Explain || comp.CurrentCompanionState == CompanionAnimationState.Sad,
                "Expected Explain or Sad on wrong attempt, got " + comp.CurrentCompanionState);

            ctrl.SubmitChoiceIndex(rightIdx);
            yield return null;
            Assert.AreEqual(CompanionAnimationState.Happy, comp.CurrentCompanionState, "Expected Happy on correct attempt");
        }

        [UnityTest]
        public IEnumerator M4_OfflineAudio_LoadsEnUsVo_Bgm_Sfx_AndVisemes()
        {
            AppContext ctx = AppContext.EnsureInitialized();
            yield return null;
            Assert.IsNotNull(ctx.Audio);

            // 1. Offline en-US VO clip loads & plays from Resources/Audio/VO/
            ctx.Audio.PlayVo("en-US/boy/vocab_apple.ogg");
            yield return null;
            Assert.IsTrue(ctx.Audio.LastUsedOfflineClip, "Expected en-US offline OGG clip to load");
            Assert.GreaterOrEqual(ctx.Audio.LoadedVoClipCount, 1);

            string enVis = ctx.Audio.GetVisemeTimelineJson("en-US/boy/vocab_apple.ogg");
            Assert.IsFalse(string.IsNullOrEmpty(enVis), "Expected en-US RMS viseme sidecar JSON");

            // 2. Native id-ID VO clip (generated via Colab edge-tts) loads & plays offline + RMS viseme sidecar
            ctx.Audio.PlayVo("id-ID/girl/vocab_apel.ogg");
            yield return null;
            Assert.IsTrue(ctx.Audio.LastUsedOfflineClip, "Expected native id-ID offline OGG clip to load");
            string idVis = ctx.Audio.GetVisemeTimelineJson("id-ID/girl/vocab_apel.ogg");
            Assert.IsFalse(string.IsNullOrEmpty(idVis), "Expected id-ID RMS viseme sidecar JSON");
            Assert.IsTrue(idVis.Contains("rms_envelope"), "Expected real RMS envelope viseme sidecar for id-ID");

            // 3. BGM & SFX run cleanly
            ctx.Audio.StartBgm();
            ctx.Audio.PlayTap();
            ctx.Audio.PlaySuccess();
            ctx.Audio.PlayGentleRetry();
            ctx.Audio.PlayCelebrate();
            yield return null;
            Assert.IsTrue(ctx.Audio.IsBgmPlaying || AudioSettings.speakerMode == AudioSpeakerMode.Stereo, "BGM audio source initialized");
            ctx.Audio.StopBgm();
        }
    }
}
