using System;
using System.Collections.Generic;
using System.IO;
using Eirania.Core;
using Eirania.Learning;
using Eirania.Localization;
using Eirania.Storage;
using Eirania.Storage.Unity;
using Eirania.Worlds.W01;

namespace Eirania.Tests.EditMode
{
    /// <summary>
    /// M2 pure-C# domain tests: JsonLocalizationService, zero-hardcode LetterForest controller,
    /// JsonFileProgressRepository persistence across restart, and real SQLite3 persistence.
    /// </summary>
    public static class EiraniaM2DomainTests
    {
        public sealed class TestRunSummary
        {
            public int Passed;
            public int Failed;
            public bool SqliteTested;
            public string SqliteVersion;
            public List<string> Lines = new List<string>();
        }

        public static TestRunSummary RunAll(string localizationRoot, string schemaSqlPath, string tempWorkDir)
        {
            TestRunSummary s = new TestRunSummary();
            s.SqliteTested = NativeSqlite3.IsAvailable();
            s.SqliteVersion = NativeSqlite3.GetVersion();

            Run(s, "M2-TC-01 SimpleJson round-trip (UTF-8, escapes, nested objects/arrays, numbers, bool, null)", Test_SimpleJsonRoundTrip);
            Run(s, "M2-TC-02 JsonLocalizationService loads id-ID & en-US tables, tokens, skills, fallback", delegate { Test_LocalizationService(localizationRoot); });
            Run(s, "M2-TC-03 LetterForest controller uses localization keys (zero hardcoded prose) in all 3 modes", delegate { Test_MiniGameLocalizedModes(localizationRoot); });
            Run(s, "M2-TC-04 LetterObjectMatch uses localized anchor words (id-ID vs en-US) & shuffled choices", delegate { Test_LetterObjectLocalizedChoices(localizationRoot); });
            Run(s, "M2-TC-05 JsonFileProgressRepository persists & restores profile, 4 names, mastery, stars, collectibles", delegate { Test_JsonRepoRestart(tempWorkDir); });
            Run(s, "M2-TC-06 Multi-profile isolation & language switch preserves progress on JsonFileProgressRepository", delegate { Test_JsonRepoMultiProfileAndLang(tempWorkDir); });
            Run(s, "M2-TC-07 EiraniaSceneNames defines exact 7 canonical scenes with Bootstrap first", Test_SceneNamesOrder);

            if (s.SqliteTested)
            {
                Run(s, "M2-TC-08 SqliteProgressRepository (" + s.SqliteVersion + ") persists & restores across reopen + migration 002", delegate { Test_SqliteRepoRestart(schemaSqlPath, tempWorkDir); });
                Run(s, "M2-TC-09 SqliteProgressRepository enforces V2 CHECK constraint & star monotonicity", delegate { Test_SqliteConstraints(schemaSqlPath, tempWorkDir); });
                Run(s, "M2-TC-10 ProgressRepositoryFactory selects SQLite when native sqlite3 is present", delegate { Test_FactoryPrefersSqlite(schemaSqlPath, tempWorkDir); });
            }
            else
            {
                s.Lines.Add("[SKIP] M2-TC-08..10 native sqlite3 binary not available in current runtime");
            }

            return s;
        }

        private static void Run(TestRunSummary s, string name, Action body)
        {
            try
            {
                body();
                s.Passed++;
                s.Lines.Add("[PASS] " + name);
            }
            catch (Exception ex)
            {
                s.Failed++;
                s.Lines.Add("[FAIL] " + name + " => " + ex.Message);
            }
        }

        private static void AssertTrue(bool cond, string msg)
        {
            if (!cond) throw new Exception("Assertion failed: " + msg);
        }

        private static void AssertEq(object expected, object actual, string msg)
        {
            if (!object.Equals(expected, actual))
            {
                throw new Exception(string.Format("{0} (expected '{1}', actual '{2}')", msg, expected, actual));
            }
        }

        private static void Test_SimpleJsonRoundTrip()
        {
            Dictionary<string, object> obj = new Dictionary<string, object>();
            obj["text"] = "Halo \"EIRANIA\" \n garis\\miring A\u2013E";
            obj["num"] = 42.5;
            obj["ok"] = true;
            obj["none"] = null;
            obj["arr"] = new List<object> { "a", "b", 3 };

            string json = SimpleJson.Serialize(obj);
            Dictionary<string, object> parsed = SimpleJson.Parse(json) as Dictionary<string, object>;
            AssertTrue(parsed != null, "Parsed root is dictionary");
            AssertEq(obj["text"], parsed["text"], "String escapes & unicode preserved");
            AssertEq(42.5, (double)parsed["num"], "Number preserved");
            AssertEq(true, parsed["ok"], "Bool preserved");
            AssertEq(null, parsed["none"], "Null preserved");
            List<object> arr = parsed["arr"] as List<object>;
            AssertEq(3, arr.Count, "Array length preserved");
        }

        private static JsonLocalizationService LoadLoc(string root)
        {
            JsonLocalizationService loc = new JsonLocalizationService();
            loc.LoadFromDirectory(root);
            return loc;
        }

        private static void Test_LocalizationService(string root)
        {
            JsonLocalizationService loc = LoadLoc(root);
            AssertEq("Ayo Bermain!", loc.Get("id-ID", "menu.play_button"), "id-ID UI key");
            AssertEq("Let's Play!", loc.Get("en-US", "menu.play_button"), "en-US UI key");
            AssertEq("[no.such.key]", loc.Get("id-ID", "no.such.key"), "Missing key returns bracketed key");

            Dictionary<string, string> tok = new Dictionary<string, string>();
            tok["a"] = "7";
            tok["b"] = "8";
            AssertEq("What is 7 x 8?", loc.Format("en-US", "parent_gate.math_prompt", tok), "Token format");

            LocalizedSkillData cId = loc.GetSkill("id-ID", "LF.ALPHA.C");
            LocalizedSkillData cEn = loc.GetSkill("en-US", "LF.ALPHA.C");
            AssertEq("Cangkir", cId.AnchorWord, "id-ID C anchor");
            AssertEq("Cup", cId.BilingualEnWord, "id-ID C bilingual bridge");
            AssertEq("Cat", cEn.AnchorWord, "en-US C anchor");

            AssertEq("id-ID", loc.ResolvePrimaryLocale("id-ID", LanguageMode.BILINGUAL), "BILINGUAL defaults to id-ID");
            AssertEq("id-ID", loc.ResolvePrimaryLocale("en-US", LanguageMode.ID_ONLY), "ID_ONLY forces id-ID");
            AssertEq("en-US", loc.ResolvePrimaryLocale("id-ID", LanguageMode.EN_ONLY), "EN_ONLY forces en-US");
        }

        private static void Test_MiniGameLocalizedModes(string root)
        {
            JsonLocalizationService loc = LoadLoc(root);
            InMemoryProgressRepository repo = new InMemoryProgressRepository();
            repo.SaveProfile(new ChildProfile { ChildId = "C1", Nickname = "Test", ActiveAvatarKey = CharacterRoster.Girl01, Tier = AgeTier.TIER_B, LanguageMode = LanguageMode.BILINGUAL, UiLocale = "id-ID" });

            LetterForestMiniGameController mg = new LetterForestMiniGameController(repo, new AdaptiveLearningEngine(), loc);
            IList<LetterChallengePrompt> bi = mg.StartRound("C1", 3, DateTime.UtcNow);
            AssertEq("w01.prompt.upper_lower", bi[0].PromptKey, "PromptKey recorded");
            AssertTrue(bi[0].PromptSubtitle.StartsWith("Ketuk pasangan huruf "), "id-ID subtitle loaded from Instructions.json");
            AssertTrue(!string.IsNullOrEmpty(bi[0].StructuredEnglishBridge), "Bilingual bridge populated");
            AssertTrue(bi[0].PrimaryVoClipKey.StartsWith("id-ID/girl/"), "IG1 uses girl universal VO");

            repo.SetLanguageSettings("C1", "id-ID", LanguageMode.ID_ONLY);
            IList<LetterChallengePrompt> idOnly = mg.StartRound("C1", 3, DateTime.UtcNow);
            AssertEq(string.Empty, idOnly[0].StructuredEnglishBridge, "ID_ONLY hides English bridge");
            AssertEq(string.Empty, idOnly[0].SecondaryEnglishVoClipKey, "ID_ONLY has no secondary EN clip");

            repo.SetLanguageSettings("C1", "en-US", LanguageMode.EN_ONLY);
            IList<LetterChallengePrompt> enOnly = mg.StartRound("C1", 3, DateTime.UtcNow);
            AssertTrue(enOnly[0].PromptSubtitle.StartsWith("Tap the matching letter "), "en-US subtitle loaded from Instructions.json");
            AssertTrue(enOnly[0].PrimaryVoClipKey.StartsWith("en-US/girl/"), "EN_ONLY uses en-US VO");
        }

        private static void Test_LetterObjectLocalizedChoices(string root)
        {
            JsonLocalizationService loc = LoadLoc(root);
            InMemoryProgressRepository repo = new InMemoryProgressRepository();
            repo.SaveProfile(new ChildProfile { ChildId = "C1", Nickname = "Test", ActiveAvatarKey = CharacterRoster.Boy01, Tier = AgeTier.TIER_B, LanguageMode = LanguageMode.EN_ONLY, UiLocale = "en-US" });

            LetterForestMiniGameController mg = new LetterForestMiniGameController(repo, new AdaptiveLearningEngine(), loc);
            IList<LetterChallengePrompt> round = mg.StartRound("C1", 5, DateTime.UtcNow);
            LetterChallengePrompt objPrompt = null;
            for (int i = 0; i < round.Count; i++)
            {
                if (round[i].ChallengeType == LetterChallengeType.LetterObjectMatch)
                {
                    objPrompt = round[i];
                    break;
                }
            }
            AssertTrue(objPrompt != null, "LetterObjectMatch included in round");
            AssertEq(3, objPrompt.Choices.Length, "3 choices present");
            bool containsExpected = false;
            for (int i = 0; i < objPrompt.Choices.Length; i++)
            {
                if (objPrompt.Choices[i] == objPrompt.ExpectedAnswer) containsExpected = true;
            }
            AssertTrue(containsExpected, "Shuffled choices still contain ExpectedAnswer");
            HashSet<string> enAnchors = new HashSet<string> { "Apple", "Ball", "Cat", "Duck", "Egg" };
            AssertTrue(enAnchors.Contains(objPrompt.ExpectedAnswer), "EN_ONLY uses English anchor word, got: " + objPrompt.ExpectedAnswer);
        }

        private static void Test_JsonRepoRestart(string tempWorkDir)
        {
            string path = Path.Combine(tempWorkDir, "test_restart.json");
            if (File.Exists(path)) File.Delete(path);
            DateTime d1 = new DateTime(2026, 12, 16, 8, 0, 0, DateTimeKind.Utc);
            DateTime d2 = new DateTime(2026, 12, 17, 8, 0, 0, DateTimeKind.Utc);

            JsonFileProgressRepository r1 = new JsonFileProgressRepository(path);
            r1.SaveProfile(new ChildProfile { ChildId = "C1", Nickname = "Sari", ActiveAvatarKey = CharacterRoster.Girl02, Tier = AgeTier.TIER_B, DailyLimitMinutes = 45 });
            r1.SetCustomCharacterName("C1", CharacterRoster.Boy01, "Raka", false, "t1");
            r1.SetCustomCharacterName("C1", CharacterRoster.Boy02, "", true, "t1");
            r1.SetCustomCharacterName("C1", CharacterRoster.Girl01, "Lia", false, "t1");
            r1.SetCustomCharacterName("C1", CharacterRoster.Girl02, "", false, "t1");
            r1.AddEffortStars("C1", 7);
            r1.UnlockCollectible("C1", "COL_LF_A", "W01_LETTER_FOREST", "t1");
            SkillMasteryRecord m = r1.GetMastery("C1", "LF.ALPHA.A", "BILINGUAL");
            m.MasteryScore = 0.9;
            m.Status = MasteryStatus.MASTERED;
            m.NoHintStreak = 3;
            m.DistinctDaysMastered = 2;
            m.LeitnerBox = 2;
            m.LastPracticedUtc = d2;
            m.LastStreakDayUtc = d2;
            m.NextReviewUtc = d2.AddDays(3);
            r1.UpsertMastery(m);

            // Simulate app restart
            JsonFileProgressRepository r2 = new JsonFileProgressRepository(path);
            ChildProfile p = r2.GetProfile("C1");
            AssertTrue(p != null, "Profile restored");
            AssertEq("Sari", p.Nickname, "Nickname restored");
            AssertEq(CharacterRoster.Girl02, p.ActiveAvatarKey, "Avatar restored");
            AssertEq(45, p.DailyLimitMinutes, "Daily limit restored");
            AssertEq(7, p.EffortStars, "Stars restored");
            AssertEq("Raka", r2.ResolveCharacterDisplayName("C1", CharacterRoster.Boy01), "Boy01 custom restored");
            AssertEq("Danis", r2.ResolveCharacterDisplayName("C1", CharacterRoster.Boy02), "Boy02 suggestion restored");
            AssertEq("Lia", r2.ResolveCharacterDisplayName("C1", CharacterRoster.Girl01), "Girl01 custom restored");
            AssertEq("Sahabat", r2.ResolveCharacterDisplayName("C1", CharacterRoster.Girl02), "Girl02 fallback restored");
            SkillMasteryRecord m2 = r2.GetMastery("C1", "LF.ALPHA.A", "BILINGUAL");
            AssertEq(MasteryStatus.MASTERED, m2.Status, "Mastery status restored");
            AssertEq(2, m2.DistinctDaysMastered, "Distinct days restored");
            AssertEq(d2.Date, m2.LastStreakDayUtc.Value.Date, "LastStreakDayUtc restored");
            AssertEq(1, r2.GetCollectibles("C1").Count, "Collectibles restored");
        }

        private static void Test_JsonRepoMultiProfileAndLang(string tempWorkDir)
        {
            string path = Path.Combine(tempWorkDir, "test_multi.json");
            if (File.Exists(path)) File.Delete(path);
            JsonFileProgressRepository r = new JsonFileProgressRepository(path);
            r.SaveProfile(new ChildProfile { ChildId = "P1", Nickname = "A", ActiveAvatarKey = CharacterRoster.Boy01 });
            r.SaveProfile(new ChildProfile { ChildId = "P2", Nickname = "B", ActiveAvatarKey = CharacterRoster.Girl01 });
            r.AddEffortStars("P1", 10);
            r.SetLanguageSettings("P1", "en-US", LanguageMode.EN_ONLY);

            JsonFileProgressRepository r2 = new JsonFileProgressRepository(path);
            AssertEq(2, r2.GetAllProfiles().Count, "2 profiles stored");
            AssertEq(10, r2.GetProfile("P1").EffortStars, "P1 stars preserved after EN_ONLY switch");
            AssertEq(0, r2.GetProfile("P2").EffortStars, "P2 isolated from P1");
            AssertEq(LanguageMode.EN_ONLY, r2.GetProfile("P1").LanguageMode, "P1 mode updated");
        }

        private static void Test_SceneNamesOrder()
        {
            AssertEq(7, EiraniaSceneNames.OrderedBuildScenes.Length, "7 canonical scenes");
            AssertEq("Bootstrap", EiraniaSceneNames.OrderedBuildScenes[0], "Bootstrap at index 0");
            AssertEq("MainMenu", EiraniaSceneNames.OrderedBuildScenes[1], "MainMenu");
            AssertEq("CharacterSelection", EiraniaSceneNames.OrderedBuildScenes[2], "CharacterSelection");
            AssertEq("ParentGate", EiraniaSceneNames.OrderedBuildScenes[3], "ParentGate");
            AssertEq("WorldMap", EiraniaSceneNames.OrderedBuildScenes[4], "WorldMap");
            AssertEq("W01_LetterForest", EiraniaSceneNames.OrderedBuildScenes[5], "W01_LetterForest");
            AssertEq("Settings", EiraniaSceneNames.OrderedBuildScenes[6], "Settings");
        }

        private static void Test_SqliteRepoRestart(string schemaSqlPath, string tempWorkDir)
        {
            string dbPath = Path.Combine(tempWorkDir, "test_eirania.db");
            if (File.Exists(dbPath)) File.Delete(dbPath);
            if (File.Exists(dbPath + "-wal")) File.Delete(dbPath + "-wal");
            if (File.Exists(dbPath + "-shm")) File.Delete(dbPath + "-shm");
            string ddl = File.ReadAllText(schemaSqlPath);
            DateTime day = new DateTime(2026, 12, 17, 10, 0, 0, DateTimeKind.Utc);

            using (SqliteProgressRepository r1 = new SqliteProgressRepository(dbPath, ddl))
            {
                r1.SaveProfile(new ChildProfile { ChildId = "S1", Nickname = "Bima", ActiveAvatarKey = CharacterRoster.Boy02, Tier = AgeTier.TIER_C, DailyLimitMinutes = 60 });
                r1.SetCustomCharacterName("S1", CharacterRoster.Boy01, "Arka", false, "t1");
                r1.SetCustomCharacterName("S1", CharacterRoster.Boy02, "", true, "t1");
                r1.SetCustomCharacterName("S1", CharacterRoster.Girl01, "Nana", false, "t1");
                r1.SetCustomCharacterName("S1", CharacterRoster.Girl02, "", false, "t1");
                r1.AddEffortStars("S1", 12);
                r1.UnlockCollectible("S1", "COL_LF_B", "W01_LETTER_FOREST", "t1");
                SkillMasteryRecord m = r1.GetMastery("S1", "LF.ALPHA.B", "BILINGUAL");
                m.MasteryScore = 0.85;
                m.Status = MasteryStatus.PRACTICING;
                m.LastStreakDayUtc = day;
                r1.UpsertMastery(m);
                r1.SetLanguageSettings("S1", "en-US", LanguageMode.EN_ONLY);
            }

            using (SqliteProgressRepository r2 = new SqliteProgressRepository(dbPath, ddl))
            {
                ChildProfile p = r2.GetProfile("S1");
                AssertTrue(p != null, "SQLite profile restored");
                AssertEq(12, p.EffortStars, "SQLite stars restored after lang switch");
                AssertEq(LanguageMode.EN_ONLY, p.LanguageMode, "SQLite mode restored");
                AssertEq("Arka", r2.ResolveCharacterDisplayName("S1", CharacterRoster.Boy01), "SQLite Boy01 custom");
                AssertEq("Danis", r2.ResolveCharacterDisplayName("S1", CharacterRoster.Boy02), "SQLite Boy02 suggestion");
                AssertEq("Nana", r2.ResolveCharacterDisplayName("S1", CharacterRoster.Girl01), "SQLite Girl01 custom");
                AssertEq("Friend", r2.ResolveCharacterDisplayName("S1", CharacterRoster.Girl02), "SQLite Girl02 en-US fallback");
                SkillMasteryRecord m2 = r2.GetMastery("S1", "LF.ALPHA.B", "BILINGUAL");
                AssertEq(0.85, m2.MasteryScore, "SQLite mastery score intact");
                AssertEq(day.Date, m2.LastStreakDayUtc.Value.Date, "SQLite migration 002 last_streak_day_at restored");
                AssertEq(1, r2.GetCollectibles("S1").Count, "SQLite collectibles restored");
            }
        }

        private static void Test_SqliteConstraints(string schemaSqlPath, string tempWorkDir)
        {
            string dbPath = Path.Combine(tempWorkDir, "test_constraints.db");
            if (File.Exists(dbPath)) File.Delete(dbPath);
            string ddl = File.ReadAllText(schemaSqlPath);
            using (SqliteProgressRepository r = new SqliteProgressRepository(dbPath, ddl))
            {
                bool rejected = false;
                try { r.SaveProfile(new ChildProfile { ChildId = "X", Nickname = "Old", ActiveAvatarKey = "CHAR_MC_BOY" }); }
                catch (ArgumentException) { rejected = true; }
                AssertTrue(rejected, "Legacy CHAR_MC_BOY rejected");

                r.SaveProfile(new ChildProfile { ChildId = "X", Nickname = "New", ActiveAvatarKey = CharacterRoster.Boy01, EffortStars = 5 });
                bool negRejected = false;
                try { r.AddEffortStars("X", -2); }
                catch (ArgumentOutOfRangeException) { negRejected = true; }
                AssertTrue(negRejected, "Negative stars rejected");
                r.SaveProfile(new ChildProfile { ChildId = "X", Nickname = "New", ActiveAvatarKey = CharacterRoster.Boy01, EffortStars = 1 });
                AssertEq(5, r.GetProfile("X").EffortStars, "SaveProfile never reduces effort_stars");
            }
        }

        private static void Test_FactoryPrefersSqlite(string schemaSqlPath, string tempWorkDir)
        {
            string dir = Path.Combine(tempWorkDir, "factory_test");
            string ddl = File.ReadAllText(schemaSqlPath);
            RepositoryCreationResult res = ProgressRepositoryFactory.Create(dir, ddl);
            try
            {
                AssertTrue(res.BackendName.StartsWith("SQLite "), "Expected SQLite backend, got: " + res.BackendName);
            }
            finally
            {
                IDisposable d = res.Repository as IDisposable;
                if (d != null) d.Dispose();
            }
        }
    }
}
