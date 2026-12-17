using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Eirania.Core;
using Eirania.Learning;
using Eirania.Localization;

namespace Eirania.Storage.Unity
{
    /// <summary>
    /// Atomic JSON file fallback repository mirroring IProgressRepository semantics
    /// when a native sqlite3 binary is unavailable on the host/target platform.
    /// </summary>
    public sealed class JsonFileProgressRepository : IProgressRepository
    {
        private readonly object _gate = new object();
        private readonly string _filePath;
        private readonly InMemoryProgressRepository _inner = new InMemoryProgressRepository();

        public string FilePath { get { return _filePath; } }

        public JsonFileProgressRepository(string filePath)
        {
            if (string.IsNullOrEmpty(filePath)) throw new ArgumentException("filePath required", "filePath");
            _filePath = filePath;
            LoadFromDisk();
        }

        public void SaveProfile(ChildProfile profile)
        {
            lock (_gate)
            {
                ChildProfile existing = _inner.GetProfile(profile != null ? profile.ChildId : null);
                if (existing != null && profile != null && profile.EffortStars < existing.EffortStars)
                {
                    profile.EffortStars = existing.EffortStars;
                }
                _inner.SaveProfile(profile);
                PersistToDisk();
            }
        }

        public ChildProfile GetProfile(string childId) { lock (_gate) { return _inner.GetProfile(childId); } }
        public IList<ChildProfile> GetAllProfiles() { lock (_gate) { return _inner.GetAllProfiles(); } }

        public void SetLanguageSettings(string childId, string uiLocale, LanguageMode mode)
        {
            lock (_gate)
            {
                _inner.SetLanguageSettings(childId, uiLocale, mode);
                PersistToDisk();
            }
        }

        public NameValidationResult SetCustomCharacterName(string childId, string characterId, string rawName, bool usedSuggestion, string updatedAtUtc)
        {
            lock (_gate)
            {
                NameValidationResult res = _inner.SetCustomCharacterName(childId, characterId, rawName, usedSuggestion, updatedAtUtc);
                if (res.IsValid) PersistToDisk();
                return res;
            }
        }

        public IDictionary<string, CustomCharacterNameEntry> GetCustomCharacterNames(string childId) { lock (_gate) { return _inner.GetCustomCharacterNames(childId); } }
        public string ResolveCharacterDisplayName(string childId, string characterId) { lock (_gate) { return _inner.ResolveCharacterDisplayName(childId, characterId); } }
        public SkillMasteryRecord GetMastery(string childId, string skillId, string locale) { lock (_gate) { return _inner.GetMastery(childId, skillId, locale); } }
        public IList<SkillMasteryRecord> GetAllMastery(string childId) { lock (_gate) { return _inner.GetAllMastery(childId); } }

        public void UpsertMastery(SkillMasteryRecord record)
        {
            lock (_gate)
            {
                _inner.UpsertMastery(record);
                PersistToDisk();
            }
        }

        public int AddEffortStars(string childId, int deltaPositive)
        {
            lock (_gate)
            {
                int total = _inner.AddEffortStars(childId, deltaPositive);
                PersistToDisk();
                return total;
            }
        }

        public void UnlockCollectible(string childId, string collectibleId, string worldId, string unlockedAtUtc)
        {
            lock (_gate)
            {
                _inner.UnlockCollectible(childId, collectibleId, worldId, unlockedAtUtc);
                PersistToDisk();
            }
        }

        public IList<CollectibleRecord> GetCollectibles(string childId) { lock (_gate) { return _inner.GetCollectibles(childId); } }

        private void PersistToDisk()
        {
            string dir = Path.GetDirectoryName(_filePath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);

            List<object> profilesOut = new List<object>();
            IList<ChildProfile> profiles = _inner.GetAllProfiles();
            for (int i = 0; i < profiles.Count; i++)
            {
                ChildProfile p = profiles[i];
                Dictionary<string, object> po = new Dictionary<string, object>();
                po["child_id"] = p.ChildId;
                po["nickname"] = p.Nickname;
                po["avatar_key"] = p.ActiveAvatarKey;
                po["age_tier"] = p.Tier.ToString();
                po["language_mode"] = p.LanguageMode.ToString();
                po["ui_locale"] = p.UiLocale;
                po["daily_limit_minutes"] = p.DailyLimitMinutes;
                po["effort_stars"] = p.EffortStars;

                List<object> namesOut = new List<object>();
                foreach (KeyValuePair<string, CustomCharacterNameEntry> kv in _inner.GetCustomCharacterNames(p.ChildId))
                {
                    Dictionary<string, object> no = new Dictionary<string, object>();
                    no["character_id"] = kv.Value.CharacterId;
                    no["display_name"] = kv.Value.DisplayName;
                    no["used_suggestion"] = kv.Value.UsedSuggestion;
                    no["updated_at"] = kv.Value.UpdatedAtUtc;
                    namesOut.Add(no);
                }
                po["character_names"] = namesOut;

                List<object> masteryOut = new List<object>();
                IList<SkillMasteryRecord> mastery = _inner.GetAllMastery(p.ChildId);
                for (int m = 0; m < mastery.Count; m++)
                {
                    SkillMasteryRecord r = mastery[m];
                    Dictionary<string, object> mo = new Dictionary<string, object>();
                    mo["skill_id"] = r.SkillId;
                    mo["locale"] = r.Locale;
                    mo["mastery_score"] = r.MasteryScore;
                    mo["status"] = r.Status.ToString();
                    mo["no_hint_streak"] = r.NoHintStreak;
                    mo["distinct_days_mastered"] = r.DistinctDaysMastered;
                    mo["leitner_box"] = r.LeitnerBox;
                    mo["last_practiced_at"] = FormatIso(r.LastPracticedUtc);
                    mo["next_review_at"] = FormatIso(r.NextReviewUtc);
                    mo["last_streak_day_at"] = FormatIso(r.LastStreakDayUtc);
                    masteryOut.Add(mo);
                }
                po["mastery"] = masteryOut;

                List<object> colsOut = new List<object>();
                IList<CollectibleRecord> cols = _inner.GetCollectibles(p.ChildId);
                for (int c = 0; c < cols.Count; c++)
                {
                    CollectibleRecord cr = cols[c];
                    Dictionary<string, object> co = new Dictionary<string, object>();
                    co["collectible_id"] = cr.CollectibleId;
                    co["world_id"] = cr.WorldId;
                    co["unlocked_at"] = cr.UnlockedAtUtc;
                    colsOut.Add(co);
                }
                po["collectibles"] = colsOut;
                profilesOut.Add(po);
            }

            Dictionary<string, object> root = new Dictionary<string, object>();
            root["schema_version"] = 2;
            root["profiles"] = profilesOut;

            string tmp = _filePath + ".tmp";
            File.WriteAllText(tmp, SimpleJson.Serialize(root), Encoding.UTF8);
            if (File.Exists(_filePath)) File.Delete(_filePath);
            File.Move(tmp, _filePath);
        }

        private void LoadFromDisk()
        {
            if (!File.Exists(_filePath)) return;
            string raw = File.ReadAllText(_filePath, Encoding.UTF8);
            if (string.IsNullOrWhiteSpace(raw)) return;
            Dictionary<string, object> root = SimpleJson.Parse(raw) as Dictionary<string, object>;
            if (root == null) return;
            object pObj;
            if (!root.TryGetValue("profiles", out pObj)) return;
            List<object> profiles = pObj as List<object>;
            if (profiles == null) return;

            for (int i = 0; i < profiles.Count; i++)
            {
                Dictionary<string, object> po = profiles[i] as Dictionary<string, object>;
                if (po == null) continue;
                ChildProfile p = new ChildProfile
                {
                    ChildId = ReadStr(po, "child_id"),
                    Nickname = ReadStr(po, "nickname"),
                    ActiveAvatarKey = ReadStr(po, "avatar_key", CharacterRoster.Girl02),
                    Tier = ParseEnum<AgeTier>(ReadStr(po, "age_tier"), AgeTier.TIER_B),
                    LanguageMode = ParseEnum<LanguageMode>(ReadStr(po, "language_mode"), LanguageMode.BILINGUAL),
                    UiLocale = ReadStr(po, "ui_locale", "id-ID"),
                    DailyLimitMinutes = ReadInt(po, "daily_limit_minutes", 30),
                    EffortStars = ReadInt(po, "effort_stars", 0)
                };
                if (string.IsNullOrEmpty(p.ChildId) || !CharacterRoster.IsValidCharacterId(p.ActiveAvatarKey)) continue;
                _inner.SaveProfile(p);

                List<object> names = ReadList(po, "character_names");
                for (int n = 0; n < names.Count; n++)
                {
                    Dictionary<string, object> no = names[n] as Dictionary<string, object>;
                    if (no == null) continue;
                    _inner.SetCustomCharacterName(p.ChildId, ReadStr(no, "character_id"), ReadStr(no, "display_name"), ReadBool(no, "used_suggestion"), ReadStr(no, "updated_at"));
                }

                List<object> mastery = ReadList(po, "mastery");
                for (int m = 0; m < mastery.Count; m++)
                {
                    Dictionary<string, object> mo = mastery[m] as Dictionary<string, object>;
                    if (mo == null) continue;
                    _inner.UpsertMastery(new SkillMasteryRecord
                    {
                        ChildId = p.ChildId,
                        SkillId = ReadStr(mo, "skill_id"),
                        Locale = ReadStr(mo, "locale", "BILINGUAL"),
                        MasteryScore = ReadDouble(mo, "mastery_score", 0.0),
                        Status = ParseEnum<MasteryStatus>(ReadStr(mo, "status"), MasteryStatus.UNSEEN),
                        NoHintStreak = ReadInt(mo, "no_hint_streak", 0),
                        DistinctDaysMastered = ReadInt(mo, "distinct_days_mastered", 0),
                        LeitnerBox = ReadInt(mo, "leitner_box", 0),
                        LastPracticedUtc = ParseIso(ReadStr(mo, "last_practiced_at")),
                        NextReviewUtc = ParseIso(ReadStr(mo, "next_review_at")),
                        LastStreakDayUtc = ParseIso(ReadStr(mo, "last_streak_day_at"))
                    });
                }

                List<object> cols = ReadList(po, "collectibles");
                for (int c = 0; c < cols.Count; c++)
                {
                    Dictionary<string, object> co = cols[c] as Dictionary<string, object>;
                    if (co == null) continue;
                    _inner.UnlockCollectible(p.ChildId, ReadStr(co, "collectible_id"), ReadStr(co, "world_id"), ReadStr(co, "unlocked_at"));
                }
            }
        }

        private static string ReadStr(Dictionary<string, object> d, string k, string fallback = "")
        {
            object v;
            if (d.TryGetValue(k, out v) && v is string) return (string)v;
            return fallback;
        }

        private static int ReadInt(Dictionary<string, object> d, string k, int fallback)
        {
            object v;
            if (d.TryGetValue(k, out v) && v is double) return (int)Math.Round((double)v);
            return fallback;
        }

        private static double ReadDouble(Dictionary<string, object> d, string k, double fallback)
        {
            object v;
            if (d.TryGetValue(k, out v) && v is double) return (double)v;
            return fallback;
        }

        private static bool ReadBool(Dictionary<string, object> d, string k)
        {
            object v;
            return d.TryGetValue(k, out v) && v is bool && (bool)v;
        }

        private static List<object> ReadList(Dictionary<string, object> d, string k)
        {
            object v;
            if (d.TryGetValue(k, out v) && v is List<object>) return (List<object>)v;
            return new List<object>();
        }

        private static string FormatIso(DateTime? dt)
        {
            return dt.HasValue ? dt.Value.ToUniversalTime().ToString("o", CultureInfo.InvariantCulture) : null;
        }

        private static DateTime? ParseIso(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return null;
            DateTime parsed;
            return DateTime.TryParse(raw, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out parsed) ? (DateTime?)parsed.ToUniversalTime() : null;
        }

        private static T ParseEnum<T>(string raw, T fallback) where T : struct
        {
            if (string.IsNullOrEmpty(raw)) return fallback;
            T parsed;
            return Enum.TryParse<T>(raw, true, out parsed) ? parsed : fallback;
        }
    }
}
