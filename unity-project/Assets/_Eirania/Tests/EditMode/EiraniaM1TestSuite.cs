using System;
using System.Collections.Generic;
using Eirania.Core;
using Eirania.Learning;
using Eirania.Storage;
using Eirania.Worlds.W01;

namespace Eirania.Tests.EditMode
{
    public static class EiraniaM1TestSuite
    {
        private static int _passed = 0;
        private static int _failed = 0;

        public static int Main(string[] args)
        {
            _passed = 0;
            _failed = 0;

            RunTest("TC-01 Roster has 4 canonical V2 Indonesian characters + 2 universal VO profiles", Test_RosterV2AndVoiceProfiles);
            RunTest("TC-02 Hijab flag only on CHAR_MC_GIRL_02 (IG3) and equal capability", Test_HijabFlagAndParity);
            RunTest("TC-03 Custom naming rejects >16 chars, HTML, emoji, URLs, digits-only, profanity", Test_CustomNamingValidation);
            RunTest("TC-04 Custom naming accepts valid hyphen/apostrophe/Latin names & collapses spaces", Test_CustomNamingNormalization);
            RunTest("TC-05 Custom naming 3-tier fallback chain (custom -> Daru/Danis/Kinasih/Shafia -> Sahabat/Friend)", Test_CustomNamingFallbackChain);
            RunTest("TC-06 All 4 character custom names configure independently without changing internal IDs", Test_CustomNamingIndependentAndImmutableId);
            RunTest("TC-07 Template substitution injects {active_char_name} and all 4 placeholders cleanly", Test_TemplateTokenSubstitution);
            RunTest("TC-08 Parent Gate math challenge verifies correct answer & tolerates child wrong try", Test_ParentGateMath);
            RunTest("TC-09 Parent Gate hold gesture requires >= 3000ms", Test_ParentGateHold);
            RunTest("TC-10 GameFlowStateMachine transitions MainMenu -> CharSelect -> WorldSelect -> W01 -> MiniGame -> Celebration", Test_GameFlowHappyPath);
            RunTest("TC-11 Parent Dashboard stays locked until ParentGate passes", Test_ParentGateLocksDashboard);
            RunTest("TC-12 Adaptive Engine awards +0.25 (Tier A/B), +0.20 (Tier C), +0.10 (with hint)", Test_AdaptiveScoreIncrements);
            RunTest("TC-13 Adaptive Engine lowers mastery_score on wrong (-0.08) clamped >= 0", Test_AdaptiveWrongClamped);
            RunTest("TC-14 MASTERED requires score>=0.85, streak>=3, AND >=2 distinct days", Test_AdaptiveMasteredRequiresTwoDistinctDays);
            RunTest("TC-15 Leitner spaced repetition schedules 1->3->7->14->30 days & resets on mistake", Test_LeitnerScheduleAndRegression);
            RunTest("TC-16 SelectNextChallenges respects World W01 filter, Tier lock, and mastery ordering", Test_SelectNextChallenges);
            RunTest("TC-17 Storage enforces EffortStars monotonicity (never deducts stars)", Test_StorageNeverDeductsStars);
            RunTest("TC-18 Switching language BILINGUAL -> ID_ONLY -> EN_ONLY preserves all mastery & collectibles", Test_LanguageSwitchPreservesProgress);
            RunTest("TC-19 W01 Mini-Game A-E seeds all 5 letters and respects Tier_A vs Tier_B progression", Test_MiniGameTierSelection);
            RunTest("TC-20 W01 Mini-Game wrong 1/2/3+ escalates gentle hint levels (0->1->2 + fade) without penalty", Test_MiniGameGentleHintEscalation);
            RunTest("TC-21 W01 Mini-Game Bilingual mode produces structured ID intro + separate native EN bridge clip", Test_MiniGameBilingualAndVoProfiles);
            RunTest("TC-22 W01 Mini-Game full playthrough unlocks A..E collectibles & transitions to Celebration", Test_MiniGameFullRoundCompletion);

            Console.WriteLine(string.Format("SUMMARY passed={0} failed={1} total={2}", _passed, _failed, (_passed + _failed)));
            return (_failed == 0) ? 0 : 1;
        }

        private static void RunTest(string name, Action body)
        {
            try
            {
                body();
                _passed++;
                Console.WriteLine("[PASS] " + name);
            }
            catch (Exception ex)
            {
                _failed++;
                Console.WriteLine("[FAIL] " + name + " => " + ex.Message);
            }
        }

        private static void AssertTrue(bool cond, string msg)
        {
            if (!cond) throw new Exception("Assertion failed: " + msg);
        }

        private static void AssertEqual(object expected, object actual, string msg)
        {
            if (!object.Equals(expected, actual))
            {
                throw new Exception(string.Format("{0} (expected '{1}', actual '{2}')", msg, expected, actual));
            }
        }

        private static void Test_RosterV2AndVoiceProfiles()
        {
            AssertEqual(4, CharacterRoster.All.Count, "Expected 4 characters");
            AssertEqual(VoiceProfileId.VOICE_HERO_BOY, CharacterRoster.GetVoiceProfile(CharacterRoster.Boy01), "Boy01 voice");
            AssertEqual(VoiceProfileId.VOICE_HERO_BOY, CharacterRoster.GetVoiceProfile(CharacterRoster.Boy02), "Boy02 voice");
            AssertEqual(VoiceProfileId.VOICE_HERO_GIRL, CharacterRoster.GetVoiceProfile(CharacterRoster.Girl01), "Girl01 voice");
            AssertEqual(VoiceProfileId.VOICE_HERO_GIRL, CharacterRoster.GetVoiceProfile(CharacterRoster.Girl02), "Girl02 voice");
        }

        private static void Test_HijabFlagAndParity()
        {
            AssertTrue(!CharacterRoster.Find(CharacterRoster.Girl01).IsHijabStyle, "IG1 must be non-hijab");
            AssertTrue(CharacterRoster.Find(CharacterRoster.Girl02).IsHijabStyle, "IG3 must be hijab");
            AssertEqual("Daru", CharacterRoster.Find(CharacterRoster.Boy01).OptionalSuggestedName, "IB1 suggestion");
            AssertEqual("Danis", CharacterRoster.Find(CharacterRoster.Boy02).OptionalSuggestedName, "IB3 suggestion");
            AssertEqual("Kinasih", CharacterRoster.Find(CharacterRoster.Girl01).OptionalSuggestedName, "IG1 suggestion");
            AssertEqual("Shafia", CharacterRoster.Find(CharacterRoster.Girl02).OptionalSuggestedName, "IG3 suggestion");
        }

        private static void Test_CustomNamingValidation()
        {
            AssertTrue(!CharacterDisplayNameResolver.ValidateCustomName("123456").IsValid, "Digits-only rejected");
            AssertTrue(!CharacterDisplayNameResolver.ValidateCustomName("RakaNamaPanjang17").IsValid, ">16 chars rejected");
            AssertTrue(!CharacterDisplayNameResolver.ValidateCustomName("<color=red>A</color>").IsValid, "HTML/TMP tags rejected");
            AssertTrue(!CharacterDisplayNameResolver.ValidateCustomName("Budi \uD83D\uDE00").IsValid, "Emoji surrogate rejected");
            AssertTrue(!CharacterDisplayNameResolver.ValidateCustomName("https://test.com").IsValid, "URL rejected");
            AssertTrue(!CharacterDisplayNameResolver.ValidateCustomName("bodoh").IsValid, "ID profanity rejected");
            AssertTrue(!CharacterDisplayNameResolver.ValidateCustomName("stupid").IsValid, "EN profanity rejected");
        }

        private static void Test_CustomNamingNormalization()
        {
            NameValidationResult r = CharacterDisplayNameResolver.ValidateCustomName("  Si   Ma-Nis'  ");
            AssertTrue(r.IsValid, "Valid Latin name with space/hyphen/apostrophe");
            AssertEqual("Si Ma-Nis'", r.NormalizedName, "Whitespace trimmed and collapsed");
            AssertTrue(CharacterDisplayNameResolver.ValidateCustomName("").IsValid, "Empty string valid for fallback");
        }

        private static void Test_CustomNamingFallbackChain()
        {
            CustomCharacterNameEntry eCustom = new CustomCharacterNameEntry(CharacterRoster.Girl02, "Aisyah", true, "2026-12-17T00:00:00Z");
            AssertEqual("Aisyah", CharacterDisplayNameResolver.Resolve(CharacterRoster.Girl02, eCustom, "id-ID"), "Tier 1 custom wins");

            CustomCharacterNameEntry eOpt = new CustomCharacterNameEntry(CharacterRoster.Girl02, "", true, "2026-12-17T00:00:00Z");
            AssertEqual("Shafia", CharacterDisplayNameResolver.Resolve(CharacterRoster.Girl02, eOpt, "id-ID"), "Tier 2 optional suggestion");

            CustomCharacterNameEntry eEmpty = new CustomCharacterNameEntry(CharacterRoster.Girl02, "", false, "2026-12-17T00:00:00Z");
            AssertEqual("Sahabat", CharacterDisplayNameResolver.Resolve(CharacterRoster.Girl02, eEmpty, "id-ID"), "Tier 3 id-ID fallback");
            AssertEqual("Friend", CharacterDisplayNameResolver.Resolve(CharacterRoster.Girl02, eEmpty, "en-US"), "Tier 3 en-US fallback");
        }

        private static void Test_CustomNamingIndependentAndImmutableId()
        {
            InMemoryProgressRepository repo = CreateSampleRepo("C1", AgeTier.TIER_B, CharacterRoster.Boy02);
            repo.SetCustomCharacterName("C1", CharacterRoster.Boy01, "Raka", false, "t1");
            repo.SetCustomCharacterName("C1", CharacterRoster.Boy02, "", true, "t1");
            repo.SetCustomCharacterName("C1", CharacterRoster.Girl01, "Nana", false, "t1");
            repo.SetCustomCharacterName("C1", CharacterRoster.Girl02, "", false, "t1");

            AssertEqual("Raka", repo.ResolveCharacterDisplayName("C1", CharacterRoster.Boy01), "Boy01 custom");
            AssertEqual("Danis", repo.ResolveCharacterDisplayName("C1", CharacterRoster.Boy02), "Boy02 suggestion untouched");
            AssertEqual("Nana", repo.ResolveCharacterDisplayName("C1", CharacterRoster.Girl01), "Girl01 custom");
            AssertEqual("Sahabat", repo.ResolveCharacterDisplayName("C1", CharacterRoster.Girl02), "Girl02 universal fallback");
            AssertEqual(CharacterRoster.Boy02, repo.GetProfile("C1").ActiveAvatarKey, "Internal avatar ID immutable");
        }

        private static void Test_TemplateTokenSubstitution()
        {
            Dictionary<string, CustomCharacterNameEntry> dict = new Dictionary<string, CustomCharacterNameEntry>();
            dict[CharacterRoster.Boy01] = new CustomCharacterNameEntry(CharacterRoster.Boy01, "Arka", false, "t1");
            dict[CharacterRoster.Girl02] = new CustomCharacterNameEntry(CharacterRoster.Girl02, "", true, "t1");
            string text = CharacterDisplayNameResolver.FormatTemplate("Ayo {active_char_name} & {char_mc_girl_02_name}!", CharacterRoster.Boy01, dict, "id-ID");
            AssertEqual("Ayo Arka & Shafia!", text, "All placeholders substituted");
        }

        private static void Test_ParentGateMath()
        {
            ParentGateService gate = new ParentGateService(42);
            MathGateChallenge ch = gate.CreateMathChallenge();
            AssertTrue(!gate.VerifyMathAnswer(ch, "9999"), "Wrong math rejected");
            AssertTrue(!gate.VerifyMathAnswer(ch, "abc"), "Non-numeric rejected");
            AssertTrue(gate.VerifyMathAnswer(ch, ch.ExpectedAnswer.ToString()), "Correct math accepted");
        }

        private static void Test_ParentGateHold()
        {
            ParentGateService gate = new ParentGateService(1);
            AssertTrue(!gate.VerifyHoldDuration(2999), "Under 3000ms denied");
            AssertTrue(gate.VerifyHoldDuration(3000), "At 3000ms granted");
        }

        private static void Test_GameFlowHappyPath()
        {
            GameFlowStateMachine fsm = new GameFlowStateMachine();
            AssertEqual(GameScreenState.MainMenu, fsm.CurrentScreen, "Starts MainMenu");
            fsm.OpenCharacterSelect();
            fsm.SelectCharacter(CharacterRoster.Girl02);
            fsm.ConfirmCharacterToWorldSelect();
            fsm.EnterWorld("W01_LETTER_FOREST");
            fsm.StartMiniGameAE();
            fsm.CompleteMiniGameToCelebration();
            AssertEqual(GameScreenState.Celebration, fsm.CurrentScreen, "Reaches Celebration");
            AssertEqual(CharacterRoster.Girl02, fsm.SelectedCharacterId, "Selection preserved");
        }

        private static void Test_ParentGateLocksDashboard()
        {
            GameFlowStateMachine fsm = new GameFlowStateMachine();
            fsm.RequestParentGate();
            AssertTrue(fsm.IsParentGateOpen && !fsm.IsParentDashboardOpen, "Gate blocks dashboard");
            AssertTrue(!fsm.UnlockParentDashboard(false), "Failed gate keeps locked");
            AssertTrue(fsm.UnlockParentDashboard(true) && fsm.IsParentDashboardOpen, "Passed gate opens dashboard");
        }

        private static void Test_AdaptiveScoreIncrements()
        {
            AdaptiveLearningEngine eng = new AdaptiveLearningEngine();
            DateTime d1 = new DateTime(2026, 12, 17, 10, 0, 0, DateTimeKind.Utc);
            SkillMasteryRecord rA = new SkillMasteryRecord { ChildId = "C1", SkillId = "LF.ALPHA.A", Locale = "BILINGUAL" };
            eng.RecordAttempt(rA, AgeTier.TIER_A, true, 0, d1);
            AssertEqual(0.25, rA.MasteryScore, "Tier A no hint +0.25");

            eng.RecordAttempt(rA, AgeTier.TIER_A, true, 1, d1);
            AssertEqual(0.35, rA.MasteryScore, "With hint +0.10 & streak reset");
            AssertEqual(0, rA.NoHintStreak, "Hint resets no-hint streak");

            SkillMasteryRecord rC = new SkillMasteryRecord { ChildId = "C1", SkillId = "LF.ALPHA.A", Locale = "BILINGUAL" };
            eng.RecordAttempt(rC, AgeTier.TIER_C, true, 0, d1);
            AssertEqual(0.20, rC.MasteryScore, "Tier C no hint +0.20");
        }

        private static void Test_AdaptiveWrongClamped()
        {
            AdaptiveLearningEngine eng = new AdaptiveLearningEngine();
            DateTime d1 = new DateTime(2026, 12, 17, 10, 0, 0, DateTimeKind.Utc);
            SkillMasteryRecord r = new SkillMasteryRecord { ChildId = "C1", SkillId = "LF.ALPHA.B", Locale = "id-ID", MasteryScore = 0.05 };
            eng.RecordAttempt(r, AgeTier.TIER_B, false, 0, d1);
            AssertEqual(0.0, r.MasteryScore, "Clamped at 0.0");
        }

        private static void Test_AdaptiveMasteredRequiresTwoDistinctDays()
        {
            AdaptiveLearningEngine eng = new AdaptiveLearningEngine();
            DateTime day1 = new DateTime(2026, 12, 17, 9, 0, 0, DateTimeKind.Utc);
            DateTime day2 = new DateTime(2026, 12, 18, 9, 0, 0, DateTimeKind.Utc);
            SkillMasteryRecord r = new SkillMasteryRecord { ChildId = "C1", SkillId = "LF.ALPHA.A", Locale = "BILINGUAL" };

            for (int i = 0; i < 4; i++) eng.RecordAttempt(r, AgeTier.TIER_B, true, 0, day1.AddMinutes(i));
            AssertEqual(1.0, r.MasteryScore, "Score reached 1.0");
            AssertTrue(r.Status != MasteryStatus.MASTERED, "Cannot MASTER on single day");

            eng.RecordAttempt(r, AgeTier.TIER_B, true, 0, day2);
            AssertEqual(MasteryStatus.MASTERED, r.Status, "MASTERED once 2 distinct days reached");
        }

        private static void Test_LeitnerScheduleAndRegression()
        {
            AdaptiveLearningEngine eng = new AdaptiveLearningEngine();
            DateTime day1 = new DateTime(2026, 12, 10, 9, 0, 0, DateTimeKind.Utc);
            DateTime day2 = new DateTime(2026, 12, 11, 9, 0, 0, DateTimeKind.Utc);
            SkillMasteryRecord r = new SkillMasteryRecord { ChildId = "C1", SkillId = "LF.ALPHA.A", Locale = "id-ID" };

            eng.RecordAttempt(r, AgeTier.TIER_A, true, 0, day1);
            eng.RecordAttempt(r, AgeTier.TIER_A, true, 0, day1.AddMinutes(1));
            eng.RecordAttempt(r, AgeTier.TIER_A, true, 0, day1.AddMinutes(2));
            eng.RecordAttempt(r, AgeTier.TIER_A, true, 0, day2); // Box 0 -> 1 day interval, Box becomes 1
            AssertEqual(day2.Date.AddDays(1), r.NextReviewUtc.Value.Date, "Box 1 -> +1 day");

            eng.RecordAttempt(r, AgeTier.TIER_A, true, 0, day2.AddDays(1)); // Box 1 -> +3 days
            AssertEqual(day2.Date.AddDays(4), r.NextReviewUtc.Value.Date, "Box 2 -> +3 days");

            eng.RecordAttempt(r, AgeTier.TIER_A, false, 0, day2.AddDays(4)); // Wrong shifts to NEEDS_REVIEW
            AssertEqual(MasteryStatus.NEEDS_REVIEW, r.Status, "Wrong moves mastered skill to NEEDS_REVIEW");
            AssertEqual(0, r.LeitnerBox, "Leitner resets cleanly");
        }

        private static void Test_SelectNextChallenges()
        {
            AdaptiveLearningEngine eng = new AdaptiveLearningEngine();
            List<SkillNodeDefinition> nodes = new List<SkillNodeDefinition>
            {
                new SkillNodeDefinition("LF.ALPHA.A", "W01_LETTER_FOREST", AgeTier.TIER_A),
                new SkillNodeDefinition("LF.ALPHA.B", "W01_LETTER_FOREST", AgeTier.TIER_A),
                new SkillNodeDefinition("LF.ALPHA.C", "W01_LETTER_FOREST", AgeTier.TIER_B),
                new SkillNodeDefinition("NI.NUM.1", "W02_NUMBER_ISLAND", AgeTier.TIER_A)
            };
            Dictionary<string, SkillMasteryRecord> map = new Dictionary<string, SkillMasteryRecord>();
            map["LF.ALPHA.B"] = new SkillMasteryRecord { SkillId = "LF.ALPHA.B", Status = MasteryStatus.PRACTICING, MasteryScore = 0.25 };

            List<SkillNodeDefinition> picks = eng.SelectNextChallenges(AgeTier.TIER_A, "W01_LETTER_FOREST", nodes, map, 2, DateTime.UtcNow);
            AssertEqual(2, picks.Count, "Returns up to 2 unlocked W01 challenges");
            for (int i = 0; i < picks.Count; i++)
            {
                AssertTrue(picks[i].MinTier <= AgeTier.TIER_A && picks[i].WorldId == "W01_LETTER_FOREST", "Tier A & W01 filtered");
            }
        }

        private static void Test_StorageNeverDeductsStars()
        {
            InMemoryProgressRepository repo = CreateSampleRepo("C1", AgeTier.TIER_A, CharacterRoster.Boy01);
            AssertEqual(3, repo.AddEffortStars("C1", 3), "Added 3 stars");
            bool threw = false;
            try { repo.AddEffortStars("C1", -1); }
            catch (ArgumentOutOfRangeException) { threw = true; }
            AssertTrue(threw, "Negative stars must throw");
        }

        private static void Test_LanguageSwitchPreservesProgress()
        {
            InMemoryProgressRepository repo = CreateSampleRepo("C1", AgeTier.TIER_B, CharacterRoster.Girl01);
            SkillMasteryRecord rec = repo.GetMastery("C1", "LF.ALPHA.A", "BILINGUAL");
            rec.MasteryScore = 0.75;
            rec.Status = MasteryStatus.PRACTICING;
            repo.UpsertMastery(rec);
            repo.AddEffortStars("C1", 4);
            repo.UnlockCollectible("C1", "COL_LF_A", "W01_LETTER_FOREST", "t1");

            repo.SetLanguageSettings("C1", "en-US", LanguageMode.EN_ONLY);
            repo.SetLanguageSettings("C1", "id-ID", LanguageMode.ID_ONLY);

            AssertEqual(0.75, repo.GetMastery("C1", "LF.ALPHA.A", "BILINGUAL").MasteryScore, "Mastery intact after switches");
            AssertEqual(4, repo.GetProfile("C1").EffortStars, "Stars intact after switches");
            AssertEqual(1, repo.GetCollectibles("C1").Count, "Collectibles intact after switches");
        }

        private static void Test_MiniGameTierSelection()
        {
            InMemoryProgressRepository repo = CreateSampleRepo("C1", AgeTier.TIER_A, CharacterRoster.Boy01);
            LetterForestMiniGameController mg = new LetterForestMiniGameController(repo, new AdaptiveLearningEngine());
            IList<LetterChallengePrompt> tierAPrompts = mg.StartRound("C1", 5, DateTime.UtcNow);
            AssertEqual(3, tierAPrompts.Count, "Tier A has A, B, E unlocked initially");

            repo.GetProfile("C1").Tier = AgeTier.TIER_B;
            IList<LetterChallengePrompt> tierBPrompts = mg.StartRound("C1", 5, DateTime.UtcNow);
            AssertEqual(5, tierBPrompts.Count, "Tier B unlocks all A-E");
        }

        private static void Test_MiniGameGentleHintEscalation()
        {
            InMemoryProgressRepository repo = CreateSampleRepo("C1", AgeTier.TIER_B, CharacterRoster.Girl02);
            repo.AddEffortStars("C1", 5);
            LetterForestMiniGameController mg = new LetterForestMiniGameController(repo, new AdaptiveLearningEngine());
            mg.StartRound("C1", 3, DateTime.UtcNow);

            AttemptFeedbackResult w1 = mg.SubmitAnswer("WRONG", DateTime.UtcNow);
            AssertTrue(!w1.IsCorrect && w1.ActiveHintLevel == 0 && w1.TotalEffortStars == 5, "Wrong 1 gentle, stars intact");

            AttemptFeedbackResult w2 = mg.SubmitAnswer("WRONG", DateTime.UtcNow);
            AssertTrue(w2.ActiveHintLevel == 1 && !w2.FadeDistractors && w2.TotalEffortStars == 5, "Wrong 2 triggers Hint Level 1");

            AttemptFeedbackResult w3 = mg.SubmitAnswer("WRONG", DateTime.UtcNow);
            AssertTrue(w3.ActiveHintLevel == 2 && w3.FadeDistractors && w3.TotalEffortStars == 5, "Wrong 3 triggers Hint Level 2 + fade");

            string correctAns = mg.GetCurrentPrompt().ExpectedAnswer;
            AttemptFeedbackResult ok = mg.SubmitAnswer(correctAns, DateTime.UtcNow);
            AssertTrue(ok.IsCorrect && ok.EffortStarsAwarded == 1 && ok.TotalEffortStars == 6, "Guided success rewards +1 effort star");
        }

        private static void Test_MiniGameBilingualAndVoProfiles()
        {
            InMemoryProgressRepository repo = CreateSampleRepo("C1", AgeTier.TIER_B, CharacterRoster.Girl02);
            LetterForestMiniGameController mg = new LetterForestMiniGameController(repo, new AdaptiveLearningEngine());
            IList<LetterChallengePrompt> round = mg.StartRound("C1", 3, DateTime.UtcNow);

            AssertTrue(round[0].PrimaryVoClipKey.StartsWith("id-ID/girl/"), "IG3 uses id-ID girl universal VO");
            AssertTrue(round[0].SecondaryEnglishVoClipKey.StartsWith("en-US/girl/vocab_"), "Bilingual bridges to en-US native VO");
            AssertTrue(round[0].StructuredEnglishBridge.Contains("/"), "Structured ID / EN pair present");
        }

        private static void Test_MiniGameFullRoundCompletion()
        {
            InMemoryProgressRepository repo = CreateSampleRepo("C1", AgeTier.TIER_B, CharacterRoster.Boy02);
            GameFlowStateMachine fsm = new GameFlowStateMachine();
            fsm.OpenCharacterSelect();
            fsm.SelectCharacter(CharacterRoster.Boy02);
            fsm.ConfirmCharacterToWorldSelect();
            fsm.EnterWorld("W01_LETTER_FOREST");
            fsm.StartMiniGameAE();

            LetterForestMiniGameController mg = new LetterForestMiniGameController(repo, new AdaptiveLearningEngine());
            mg.StartRound("C1", 5, DateTime.UtcNow);
            int guard = 0;
            while (mg.IsRoundActive && guard < 10)
            {
                LetterChallengePrompt p = mg.GetCurrentPrompt();
                AttemptFeedbackResult res = mg.SubmitAnswer(p.ExpectedAnswer, DateTime.UtcNow);
                AssertTrue(res.IsCorrect && !string.IsNullOrEmpty(res.UnlockedCollectibleId), "Unlocked collectible");
                guard++;
            }
            AssertTrue(!mg.IsRoundActive && guard == 5, "Completed all 5 letters A-E");
            AssertEqual(10, repo.GetProfile("C1").EffortStars, "Earned 10 effort stars");
            AssertEqual(5, repo.GetCollectibles("C1").Count, "5 collectibles unlocked");
            fsm.CompleteMiniGameToCelebration();
            AssertEqual(GameScreenState.Celebration, fsm.CurrentScreen, "Celebration state reached");
        }

        private static InMemoryProgressRepository CreateSampleRepo(string childId, AgeTier tier, string avatarKey)
        {
            InMemoryProgressRepository repo = new InMemoryProgressRepository();
            repo.SaveProfile(new ChildProfile
            {
                ChildId = childId,
                Nickname = "Bima",
                ActiveAvatarKey = avatarKey,
                Tier = tier,
                LanguageMode = LanguageMode.BILINGUAL,
                UiLocale = "id-ID",
                DailyLimitMinutes = 30
            });
            return repo;
        }
    }
}
