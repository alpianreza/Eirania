using System;
using System.Collections;
using System.IO;
using Eirania.App;
using Eirania.Core;
using Eirania.Storage;
using Eirania.Worlds.W01;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using AppContext = Eirania.App.AppContext;
using Object = UnityEngine.Object;

namespace Eirania.Tests.PlayMode
{
    public sealed class EiraniaM2PlayModeTests
    {
        private string _tempDir;

        [SetUp]
        public void SetUp()
        {
            if (AppContext.Instance != null)
            {
                Object.DestroyImmediate(AppContext.Instance.gameObject);
            }
            _tempDir = Path.Combine(Path.GetTempPath(), "EiraniaPlayMode_" + System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_tempDir);
            AppContext.EnsureInitialized(_tempDir);
        }

        [TearDown]
        public void TearDown()
        {
            if (AppContext.Instance != null)
            {
                Object.DestroyImmediate(AppContext.Instance.gameObject);
            }
            if (Directory.Exists(_tempDir))
            {
                try { Directory.Delete(_tempDir, true); } catch { }
            }
        }

        [UnityTest]
        public IEnumerator AllChildAndParentScenes_LoadAndTransitionCleanly()
        {
            SceneRouter.GoToMainMenu();
            yield return null;
            Assert.AreEqual(EiraniaSceneNames.MainMenu, SceneManager.GetActiveScene().name);

            SceneRouter.GoToCharacterSelection();
            yield return null;
            Assert.AreEqual(EiraniaSceneNames.CharacterSelection, SceneManager.GetActiveScene().name);
            CharacterSelectionController cs = Object.FindFirstObjectByType<CharacterSelectionController>();
            Assert.IsNotNull(cs);
            cs.SelectCharacter(CharacterRoster.Boy02);
            cs.ConfirmSelection();
            yield return null;
            Assert.AreEqual(EiraniaSceneNames.WorldMap, SceneManager.GetActiveScene().name);
            Assert.AreEqual(CharacterRoster.Boy02, AppContext.Instance.GetActiveProfile().ActiveAvatarKey);

            SceneRouter.GoToLetterForest();
            yield return null;
            Assert.AreEqual(EiraniaSceneNames.W01LetterForest, SceneManager.GetActiveScene().name);
            LetterForestSceneController lf = Object.FindFirstObjectByType<LetterForestSceneController>();
            Assert.IsNotNull(lf);
            lf.StartMiniGameRound();
            yield return null;
            Assert.IsTrue(AppContext.Instance.LetterForest.IsRoundActive);
        }

        [UnityTest]
        public IEnumerator SettingsScene_RedirectsToParentGate_WhenLocked()
        {
            AppContext.Instance.Flow.CloseOverlays();
            SceneManager.LoadScene(EiraniaSceneNames.Settings, LoadSceneMode.Single);
            yield return null;
            yield return null;
            Assert.AreEqual(EiraniaSceneNames.ParentGate, SceneManager.GetActiveScene().name);

            ParentGateController gate = Object.FindFirstObjectByType<ParentGateController>();
            Assert.IsNotNull(gate);
            int expected = gate.CurrentChallenge.ExpectedAnswer;
            Assert.IsFalse(gate.SubmitMathInput("99999"));
            Assert.AreEqual(EiraniaSceneNames.ParentGate, SceneManager.GetActiveScene().name);

            expected = gate.CurrentChallenge.ExpectedAnswer;
            Assert.IsTrue(gate.SubmitMathInput(expected.ToString()));
            yield return null;
            Assert.AreEqual(EiraniaSceneNames.Settings, SceneManager.GetActiveScene().name);
        }

        [UnityTest]
        public IEnumerator LanguageModeSwitch_UpdatesLocaleWithoutLosingStars()
        {
            AppContext ctx = AppContext.Instance;
            ctx.Repository.AddEffortStars(ctx.ActiveChildId, 6);
            ctx.SetLanguageMode(LanguageMode.EN_ONLY);
            yield return null;
            Assert.AreEqual("Let's Play!", ctx.L("menu.play_button"));
            Assert.AreEqual(6, ctx.GetActiveProfile().EffortStars);

            ctx.SetLanguageMode(LanguageMode.ID_ONLY);
            yield return null;
            Assert.AreEqual("Ayo Bermain!", ctx.L("menu.play_button"));
            Assert.AreEqual(6, ctx.GetActiveProfile().EffortStars);

            ctx.SetLanguageMode(LanguageMode.BILINGUAL);
            yield return null;
            Assert.AreEqual("id-ID", ctx.GetPrimaryLocale());
            Assert.AreEqual(6, ctx.GetActiveProfile().EffortStars);
        }

        [UnityTest]
        public IEnumerator BootstrapScene_AutoNavigatesToMainMenu()
        {
            SceneManager.LoadScene(EiraniaSceneNames.Bootstrap, LoadSceneMode.Single);
            yield return null;
            yield return null;
            yield return null;
            Assert.AreEqual(EiraniaSceneNames.MainMenu, SceneManager.GetActiveScene().name);
        }

        [UnityTest]
        public IEnumerator FullMiniGameAERound_HintsStarsCollectiblesAndRestart()
        {
            AppContext ctx = AppContext.Instance;
            SceneRouter.GoToLetterForest();
            yield return null;
            LetterForestSceneController lf = Object.FindFirstObjectByType<LetterForestSceneController>();
            Assert.IsNotNull(lf);
            lf.StartMiniGameRound();
            yield return null;

            // Trigger 3 wrong tries on challenge 1 (hints 0 -> 1 -> 2 + fade), verify zero star penalty
            LetterChallengePrompt first = ctx.LetterForest.GetCurrentPrompt();
            int wrongIdx = 0;
            for (int i = 0; i < first.Choices.Length; i++)
            {
                if (first.Choices[i] != first.ExpectedAnswer) { wrongIdx = i; break; }
            }
            lf.SubmitChoiceIndex(wrongIdx);
            lf.SubmitChoiceIndex(wrongIdx);
            lf.SubmitChoiceIndex(wrongIdx);
            Assert.AreEqual(0, ctx.GetActiveProfile().EffortStars, "No negative stars on wrong answers");

            // Complete all 5 letters (3 challenge types covered: UpperLower, Phonics, LetterObject)
            int guard = 0;
            while (ctx.LetterForest.IsRoundActive && guard < 10)
            {
                LetterChallengePrompt p = ctx.LetterForest.GetCurrentPrompt();
                int okIdx = Array.IndexOf(p.Choices, p.ExpectedAnswer);
                Assert.GreaterOrEqual(okIdx, 0, "ExpectedAnswer missing from choices");
                int prevIdx = ctx.LetterForest.CurrentIndex;
                lf.SubmitChoiceIndex(okIdx);
                float waited = 0f;
                while (ctx.LetterForest.IsRoundActive && ctx.LetterForest.CurrentIndex == prevIdx && waited < 3f)
                {
                    waited += Time.unscaledDeltaTime;
                    yield return null;
                }
                yield return new WaitForSeconds(1.05f);
                guard++;
            }
            Assert.AreEqual(5, guard, "All 5 A-E challenges completed");
            Assert.AreEqual(GameScreenState.Celebration, ctx.Flow.CurrentScreen);
            Assert.AreEqual(9, ctx.GetActiveProfile().EffortStars, "1 guided + 4 unguided = 9 stars");
            Assert.AreEqual(5, ctx.Repository.GetCollectibles(ctx.ActiveChildId).Count);

            // Simulate app restart against same storage dir
            string dir = _tempDir;
            string activeId = ctx.ActiveChildId;
            Object.DestroyImmediate(ctx.gameObject);
            yield return null;
            AppContext restarted = AppContext.EnsureInitialized(dir);
            Assert.AreEqual(9, restarted.Repository.GetProfile(activeId).EffortStars);
            Assert.AreEqual(5, restarted.Repository.GetCollectibles(activeId).Count);
        }

        [UnityTest]
        public IEnumerator FourCharactersAndCustomNaming_IndependentAndValidated()
        {
            AppContext ctx = AppContext.Instance;
            string cid = ctx.ActiveChildId;
            Assert.IsTrue(ctx.Repository.SetCustomCharacterName(cid, CharacterRoster.Boy01, "Raka", false, "t1").IsValid);
            Assert.IsTrue(ctx.Repository.SetCustomCharacterName(cid, CharacterRoster.Boy02, "", true, "t1").IsValid);
            Assert.IsTrue(ctx.Repository.SetCustomCharacterName(cid, CharacterRoster.Girl01, "Nana", false, "t1").IsValid);
            Assert.IsTrue(ctx.Repository.SetCustomCharacterName(cid, CharacterRoster.Girl02, "", false, "t1").IsValid);
            Assert.IsFalse(ctx.Repository.SetCustomCharacterName(cid, CharacterRoster.Boy01, "NamaTerlaluPanjang17", false, "t1").IsValid);

            Assert.AreEqual("Raka", ctx.ResolveCharacterName(CharacterRoster.Boy01));
            Assert.AreEqual("Danis", ctx.ResolveCharacterName(CharacterRoster.Boy02));
            Assert.AreEqual("Nana", ctx.ResolveCharacterName(CharacterRoster.Girl01));
            Assert.AreEqual("Sahabat", ctx.ResolveCharacterName(CharacterRoster.Girl02));

            ctx.SetActiveCharacter(CharacterRoster.Girl02);
            Assert.AreEqual(CharacterRoster.Girl02, ctx.GetActiveProfile().ActiveAvatarKey);
            yield return null;
        }

        [UnityTest]
        public IEnumerator RuntimeMemoryAndBackend_Snapshot()
        {
            Assert.IsTrue(AppContext.Instance.StoragePath.StartsWith(_tempDir, StringComparison.OrdinalIgnoreCase),
                "AppContext must use isolated override storage dir: " + AppContext.Instance.StoragePath);

            // Force-load MainMenu first so any prior W01 scene instance is discarded cleanly
            SceneManager.LoadScene(EiraniaSceneNames.MainMenu, LoadSceneMode.Single);
            yield return null;
            GC.Collect();
            long beforeGcMb = GC.GetTotalMemory(true) / (1024 * 1024);

            AppContext.Instance.Flow.EnterWorld("W01_LETTER_FOREST");
            SceneManager.LoadScene(EiraniaSceneNames.W01LetterForest, LoadSceneMode.Single);
            yield return null;
            yield return null;
            LetterForestSceneController lf = Object.FindFirstObjectByType<LetterForestSceneController>();
            Assert.IsNotNull(lf);
            lf.StartMiniGameRound();
            yield return null;

            long totalAllocMb = Profiler.GetTotalAllocatedMemoryLong() / (1024 * 1024);
            long totalReservedMb = Profiler.GetTotalReservedMemoryLong() / (1024 * 1024);
            long monoUsedMb = Profiler.GetMonoUsedSizeLong() / (1024 * 1024);
            long afterGcMb = GC.GetTotalMemory(false) / (1024 * 1024);
            long deltaGcMb = afterGcMb - beforeGcMb;
            Debug.Log(string.Format("[EIRANIA-METRICS] Backend={0} EditorTotalAllocatedMB={1} EditorTotalReservedMB={2} EditorMonoUsedMB={3} GCBeforeMB={4} GCAfterMB={5} SceneDeltaMB={6}",
                AppContext.Instance.StorageBackendName, totalAllocMb, totalReservedMb, monoUsedMb, beforeGcMb, afterGcMb, deltaGcMb));
            Assert.Greater(totalAllocMb, 0);
            Assert.Less(deltaGcMb, 128, "Loading W01_LetterForest + starting round should not spike managed heap by >=128 MB");
        }

        [UnityTest]
        public IEnumerator LetterForest_AvatarDriverAndLipSync_ReactToGameplayAndVoice()
        {
            SceneManager.LoadScene(EiraniaSceneNames.W01LetterForest, LoadSceneMode.Single);
            yield return null;
            yield return null;

            LetterForestSceneController lf = Object.FindFirstObjectByType<LetterForestSceneController>();
            Assert.IsNotNull(lf);
            Assert.IsNotNull(lf.ActiveAvatarView, "ActiveAvatarView must be bound on W01_LetterForest");

            lf.StartMiniGameRound();
            yield return null;
            Assert.IsTrue(lf.ActiveAvatarView.IsTalking, "Avatar enters Talking when prompt VO starts");
            Assert.AreEqual(CharacterAnimationState.Talking, lf.ActiveAvatarView.CurrentState);

            LetterChallengePrompt p = AppContext.Instance.LetterForest.GetCurrentPrompt();
            int wrongIdx = (p.Choices[0] != p.ExpectedAnswer) ? 0 : 1;
            lf.SubmitChoiceIndex(wrongIdx);
            Assert.AreEqual(CharacterAnimationState.Sad, lf.ActiveAvatarView.CurrentState);

            lf.SubmitChoiceIndex(wrongIdx);
            Assert.AreEqual(CharacterAnimationState.Interaction, lf.ActiveAvatarView.CurrentState);

            int okIdx = Array.IndexOf(p.Choices, p.ExpectedAnswer);
            lf.SubmitChoiceIndex(okIdx);
            Assert.AreEqual(CharacterAnimationState.Happy, lf.ActiveAvatarView.CurrentState);
        }
    }
}
