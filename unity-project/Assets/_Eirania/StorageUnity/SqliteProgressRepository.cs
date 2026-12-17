using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Eirania.Core;
using Eirania.Learning;

namespace Eirania.Storage.Unity
{
    /// <summary>
    /// Offline-first SQLite implementation of IProgressRepository backed by 001_initial_schema.sql
    /// and additive migration 002_add_last_streak_day.sql. Uses parameterized SQL statements only.
    /// </summary>
    public sealed class SqliteProgressRepository : IProgressRepository, IDisposable
    {
        private readonly object _gate = new object();
        private IntPtr _db;

        public string DatabasePath { get; private set; }

        public SqliteProgressRepository(string databasePath, string initialSchemaSql)
        {
            if (string.IsNullOrEmpty(databasePath)) throw new ArgumentException("databasePath required", "databasePath");
            if (string.IsNullOrEmpty(initialSchemaSql)) throw new ArgumentException("initialSchemaSql required", "initialSchemaSql");
            string dir = Path.GetDirectoryName(databasePath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);

            DatabasePath = databasePath;
            _db = NativeSqlite3.Open(databasePath);
            NativeSqlite3.Exec(_db, "PRAGMA foreign_keys = ON;");
            NativeSqlite3.Exec(_db, "PRAGMA journal_mode = WAL;");
            NativeSqlite3.Exec(_db, initialSchemaSql);
            EnsureMigration002();
        }

        private void EnsureMigration002()
        {
            bool hasCol = false;
            IntPtr stmt = NativeSqlite3.Prepare(_db, "PRAGMA table_info(skill_mastery);");
            try
            {
                while (NativeSqlite3.Step(stmt) == NativeSqlite3.SQLITE_ROW)
                {
                    string name = NativeSqlite3.ColumnTextOrNull(stmt, 1);
                    if (string.Equals(name, "last_streak_day_at", StringComparison.OrdinalIgnoreCase))
                    {
                        hasCol = true;
                        break;
                    }
                }
            }
            finally { NativeSqlite3.FinalizeStmt(stmt); }

            if (!hasCol)
            {
                NativeSqlite3.Exec(_db, "ALTER TABLE skill_mastery ADD COLUMN last_streak_day_at TEXT;");
            }
        }

        public void SaveProfile(ChildProfile profile)
        {
            if (profile == null || string.IsNullOrEmpty(profile.ChildId))
            {
                throw new ArgumentException("Valid ChildId required", "profile");
            }
            if (!CharacterRoster.IsValidCharacterId(profile.ActiveAvatarKey))
            {
                throw new ArgumentException("Invalid canonical avatar key: " + profile.ActiveAvatarKey, "profile");
            }
            int limit = Clamp(profile.DailyLimitMinutes, 5, 180);
            int stars = Math.Max(0, profile.EffortStars);
            string now = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture);

            lock (_gate)
            {
                const string sql =
                    "INSERT INTO child_profiles (child_id, nickname, avatar_key, age_tier, language_mode, ui_locale, daily_limit_minutes, effort_stars, created_at, updated_at) " +
                    "VALUES (?1, ?2, ?3, ?4, ?5, ?6, ?7, ?8, ?9, ?9) " +
                    "ON CONFLICT(child_id) DO UPDATE SET " +
                    "nickname=excluded.nickname, avatar_key=excluded.avatar_key, age_tier=excluded.age_tier, " +
                    "language_mode=excluded.language_mode, ui_locale=excluded.ui_locale, daily_limit_minutes=excluded.daily_limit_minutes, " +
                    "effort_stars=MAX(child_profiles.effort_stars, excluded.effort_stars), updated_at=excluded.updated_at;";
                IntPtr stmt = NativeSqlite3.Prepare(_db, sql);
                try
                {
                    NativeSqlite3.BindTextOrNull(stmt, 1, profile.ChildId);
                    NativeSqlite3.BindTextOrNull(stmt, 2, profile.Nickname ?? string.Empty);
                    NativeSqlite3.BindTextOrNull(stmt, 3, profile.ActiveAvatarKey);
                    NativeSqlite3.BindTextOrNull(stmt, 4, profile.Tier.ToString());
                    NativeSqlite3.BindTextOrNull(stmt, 5, profile.LanguageMode.ToString());
                    NativeSqlite3.BindTextOrNull(stmt, 6, string.IsNullOrEmpty(profile.UiLocale) ? "id-ID" : profile.UiLocale);
                    NativeSqlite3.BindInt(stmt, 7, limit);
                    NativeSqlite3.BindInt(stmt, 8, stars);
                    NativeSqlite3.BindTextOrNull(stmt, 9, now);
                    RequireDone(stmt);
                }
                finally { NativeSqlite3.FinalizeStmt(stmt); }
            }
        }

        public ChildProfile GetProfile(string childId)
        {
            if (string.IsNullOrEmpty(childId)) return null;
            lock (_gate)
            {
                const string sql = "SELECT child_id, nickname, avatar_key, age_tier, language_mode, ui_locale, daily_limit_minutes, effort_stars FROM child_profiles WHERE child_id=?1;";
                IntPtr stmt = NativeSqlite3.Prepare(_db, sql);
                try
                {
                    NativeSqlite3.BindTextOrNull(stmt, 1, childId);
                    if (NativeSqlite3.Step(stmt) == NativeSqlite3.SQLITE_ROW)
                    {
                        return ReadProfileRow(stmt);
                    }
                    return null;
                }
                finally { NativeSqlite3.FinalizeStmt(stmt); }
            }
        }

        public IList<ChildProfile> GetAllProfiles()
        {
            List<ChildProfile> list = new List<ChildProfile>();
            lock (_gate)
            {
                const string sql = "SELECT child_id, nickname, avatar_key, age_tier, language_mode, ui_locale, daily_limit_minutes, effort_stars FROM child_profiles ORDER BY child_id ASC;";
                IntPtr stmt = NativeSqlite3.Prepare(_db, sql);
                try
                {
                    while (NativeSqlite3.Step(stmt) == NativeSqlite3.SQLITE_ROW)
                    {
                        list.Add(ReadProfileRow(stmt));
                    }
                }
                finally { NativeSqlite3.FinalizeStmt(stmt); }
            }
            return list;
        }

        public void SetLanguageSettings(string childId, string uiLocale, LanguageMode mode)
        {
            if (!string.Equals(uiLocale, "id-ID", StringComparison.Ordinal) && !string.Equals(uiLocale, "en-US", StringComparison.Ordinal))
            {
                throw new ArgumentException("Unsupported uiLocale: " + uiLocale, "uiLocale");
            }
            ChildProfile p = GetProfile(childId);
            if (p == null) throw new KeyNotFoundException("Child profile not found: " + childId);

            string now = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture);
            lock (_gate)
            {
                const string sql = "UPDATE child_profiles SET ui_locale=?1, language_mode=?2, updated_at=?3 WHERE child_id=?4;";
                IntPtr stmt = NativeSqlite3.Prepare(_db, sql);
                try
                {
                    NativeSqlite3.BindTextOrNull(stmt, 1, uiLocale);
                    NativeSqlite3.BindTextOrNull(stmt, 2, mode.ToString());
                    NativeSqlite3.BindTextOrNull(stmt, 3, now);
                    NativeSqlite3.BindTextOrNull(stmt, 4, childId);
                    RequireDone(stmt);
                }
                finally { NativeSqlite3.FinalizeStmt(stmt); }
            }
        }

        public NameValidationResult SetCustomCharacterName(string childId, string characterId, string rawName, bool usedSuggestion, string updatedAtUtc)
        {
            if (GetProfile(childId) == null) throw new KeyNotFoundException("Child profile not found: " + childId);
            if (!CharacterRoster.IsValidCharacterId(characterId))
            {
                return new NameValidationResult(false, string.Empty, "INVALID_CHARACTER_ID");
            }
            NameValidationResult validation = CharacterDisplayNameResolver.ValidateCustomName(rawName);
            if (!validation.IsValid) return validation;

            string ts = string.IsNullOrEmpty(updatedAtUtc) ? DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture) : updatedAtUtc;
            lock (_gate)
            {
                const string sql =
                    "INSERT INTO child_character_names (child_id, character_id, display_name, used_suggestion, updated_at) " +
                    "VALUES (?1, ?2, ?3, ?4, ?5) " +
                    "ON CONFLICT(child_id, character_id) DO UPDATE SET " +
                    "display_name=excluded.display_name, used_suggestion=excluded.used_suggestion, updated_at=excluded.updated_at;";
                IntPtr stmt = NativeSqlite3.Prepare(_db, sql);
                try
                {
                    NativeSqlite3.BindTextOrNull(stmt, 1, childId);
                    NativeSqlite3.BindTextOrNull(stmt, 2, characterId);
                    NativeSqlite3.BindTextOrNull(stmt, 3, validation.NormalizedName ?? string.Empty);
                    NativeSqlite3.BindInt(stmt, 4, usedSuggestion ? 1 : 0);
                    NativeSqlite3.BindTextOrNull(stmt, 5, ts);
                    RequireDone(stmt);
                }
                finally { NativeSqlite3.FinalizeStmt(stmt); }
            }
            return validation;
        }

        public IDictionary<string, CustomCharacterNameEntry> GetCustomCharacterNames(string childId)
        {
            Dictionary<string, CustomCharacterNameEntry> map = new Dictionary<string, CustomCharacterNameEntry>(StringComparer.Ordinal);
            lock (_gate)
            {
                const string sql = "SELECT character_id, display_name, used_suggestion, updated_at FROM child_character_names WHERE child_id=?1;";
                IntPtr stmt = NativeSqlite3.Prepare(_db, sql);
                try
                {
                    NativeSqlite3.BindTextOrNull(stmt, 1, childId ?? string.Empty);
                    while (NativeSqlite3.Step(stmt) == NativeSqlite3.SQLITE_ROW)
                    {
                        string cid = NativeSqlite3.ColumnTextOrNull(stmt, 0) ?? string.Empty;
                        map[cid] = new CustomCharacterNameEntry(
                            cid,
                            NativeSqlite3.ColumnTextOrNull(stmt, 1) ?? string.Empty,
                            NativeSqlite3.ColumnInt(stmt, 2) == 1,
                            NativeSqlite3.ColumnTextOrNull(stmt, 3) ?? string.Empty);
                    }
                }
                finally { NativeSqlite3.FinalizeStmt(stmt); }
            }
            return map;
        }

        public string ResolveCharacterDisplayName(string childId, string characterId)
        {
            ChildProfile profile = GetProfile(childId);
            if (profile == null) throw new KeyNotFoundException("Child profile not found: " + childId);
            IDictionary<string, CustomCharacterNameEntry> map = GetCustomCharacterNames(childId);
            CustomCharacterNameEntry entry;
            map.TryGetValue(characterId, out entry);
            return CharacterDisplayNameResolver.Resolve(characterId, entry, profile.UiLocale);
        }

        public SkillMasteryRecord GetMastery(string childId, string skillId, string locale)
        {
            lock (_gate)
            {
                const string sql =
                    "SELECT child_id, skill_id, locale, mastery_score, status, no_hint_streak, distinct_days_mastered, leitner_box, last_practiced_at, next_review_at, last_streak_day_at " +
                    "FROM skill_mastery WHERE child_id=?1 AND skill_id=?2 AND locale=?3;";
                IntPtr stmt = NativeSqlite3.Prepare(_db, sql);
                try
                {
                    NativeSqlite3.BindTextOrNull(stmt, 1, childId);
                    NativeSqlite3.BindTextOrNull(stmt, 2, skillId);
                    NativeSqlite3.BindTextOrNull(stmt, 3, locale);
                    if (NativeSqlite3.Step(stmt) == NativeSqlite3.SQLITE_ROW)
                    {
                        return ReadMasteryRow(stmt);
                    }
                }
                finally { NativeSqlite3.FinalizeStmt(stmt); }
            }
            return new SkillMasteryRecord
            {
                ChildId = childId,
                SkillId = skillId,
                Locale = locale,
                MasteryScore = 0.0,
                Status = MasteryStatus.UNSEEN
            };
        }

        public IList<SkillMasteryRecord> GetAllMastery(string childId)
        {
            List<SkillMasteryRecord> list = new List<SkillMasteryRecord>();
            lock (_gate)
            {
                const string sql =
                    "SELECT child_id, skill_id, locale, mastery_score, status, no_hint_streak, distinct_days_mastered, leitner_box, last_practiced_at, next_review_at, last_streak_day_at " +
                    "FROM skill_mastery WHERE child_id=?1;";
                IntPtr stmt = NativeSqlite3.Prepare(_db, sql);
                try
                {
                    NativeSqlite3.BindTextOrNull(stmt, 1, childId ?? string.Empty);
                    while (NativeSqlite3.Step(stmt) == NativeSqlite3.SQLITE_ROW)
                    {
                        list.Add(ReadMasteryRow(stmt));
                    }
                }
                finally { NativeSqlite3.FinalizeStmt(stmt); }
            }
            return list;
        }

        public void UpsertMastery(SkillMasteryRecord record)
        {
            if (record == null) throw new ArgumentNullException("record");
            if (GetProfile(record.ChildId) == null) throw new KeyNotFoundException("Child profile not found: " + record.ChildId);

            double score = Math.Max(0.0, Math.Min(1.0, record.MasteryScore));
            int streak = Math.Max(0, record.NoHintStreak);
            int days = Math.Max(0, record.DistinctDaysMastered);
            int box = Clamp(record.LeitnerBox, 0, 5);

            lock (_gate)
            {
                const string sql =
                    "INSERT INTO skill_mastery (child_id, skill_id, locale, mastery_score, status, no_hint_streak, distinct_days_mastered, leitner_box, last_practiced_at, next_review_at, last_streak_day_at) " +
                    "VALUES (?1, ?2, ?3, ?4, ?5, ?6, ?7, ?8, ?9, ?10, ?11) " +
                    "ON CONFLICT(child_id, skill_id, locale) DO UPDATE SET " +
                    "mastery_score=excluded.mastery_score, status=excluded.status, no_hint_streak=excluded.no_hint_streak, " +
                    "distinct_days_mastered=excluded.distinct_days_mastered, leitner_box=excluded.leitner_box, " +
                    "last_practiced_at=excluded.last_practiced_at, next_review_at=excluded.next_review_at, last_streak_day_at=excluded.last_streak_day_at;";
                IntPtr stmt = NativeSqlite3.Prepare(_db, sql);
                try
                {
                    NativeSqlite3.BindTextOrNull(stmt, 1, record.ChildId);
                    NativeSqlite3.BindTextOrNull(stmt, 2, record.SkillId);
                    NativeSqlite3.BindTextOrNull(stmt, 3, record.Locale);
                    NativeSqlite3.BindDouble(stmt, 4, score);
                    NativeSqlite3.BindTextOrNull(stmt, 5, record.Status.ToString());
                    NativeSqlite3.BindInt(stmt, 6, streak);
                    NativeSqlite3.BindInt(stmt, 7, days);
                    NativeSqlite3.BindInt(stmt, 8, box);
                    NativeSqlite3.BindTextOrNull(stmt, 9, FormatIso(record.LastPracticedUtc));
                    NativeSqlite3.BindTextOrNull(stmt, 10, FormatIso(record.NextReviewUtc));
                    NativeSqlite3.BindTextOrNull(stmt, 11, FormatIso(record.LastStreakDayUtc));
                    RequireDone(stmt);
                }
                finally { NativeSqlite3.FinalizeStmt(stmt); }
            }
        }

        public int AddEffortStars(string childId, int deltaPositive)
        {
            if (deltaPositive < 0)
            {
                throw new ArgumentOutOfRangeException("deltaPositive", "Effort stars cannot be deducted.");
            }
            ChildProfile p = GetProfile(childId);
            if (p == null) throw new KeyNotFoundException("Child profile not found: " + childId);

            string now = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture);
            lock (_gate)
            {
                const string sql = "UPDATE child_profiles SET effort_stars = effort_stars + ?1, updated_at = ?2 WHERE child_id = ?3;";
                IntPtr stmt = NativeSqlite3.Prepare(_db, sql);
                try
                {
                    NativeSqlite3.BindInt(stmt, 1, deltaPositive);
                    NativeSqlite3.BindTextOrNull(stmt, 2, now);
                    NativeSqlite3.BindTextOrNull(stmt, 3, childId);
                    RequireDone(stmt);
                }
                finally { NativeSqlite3.FinalizeStmt(stmt); }
            }
            return p.EffortStars + deltaPositive;
        }

        public void UnlockCollectible(string childId, string collectibleId, string worldId, string unlockedAtUtc)
        {
            if (GetProfile(childId) == null) throw new KeyNotFoundException("Child profile not found: " + childId);
            string ts = string.IsNullOrEmpty(unlockedAtUtc) ? DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture) : unlockedAtUtc;
            lock (_gate)
            {
                const string sql = "INSERT OR IGNORE INTO collectibles (child_id, collectible_id, world_id, unlocked_at) VALUES (?1, ?2, ?3, ?4);";
                IntPtr stmt = NativeSqlite3.Prepare(_db, sql);
                try
                {
                    NativeSqlite3.BindTextOrNull(stmt, 1, childId);
                    NativeSqlite3.BindTextOrNull(stmt, 2, collectibleId);
                    NativeSqlite3.BindTextOrNull(stmt, 3, worldId);
                    NativeSqlite3.BindTextOrNull(stmt, 4, ts);
                    RequireDone(stmt);
                }
                finally { NativeSqlite3.FinalizeStmt(stmt); }
            }
        }

        public IList<CollectibleRecord> GetCollectibles(string childId)
        {
            List<CollectibleRecord> list = new List<CollectibleRecord>();
            lock (_gate)
            {
                const string sql = "SELECT child_id, collectible_id, world_id, unlocked_at FROM collectibles WHERE child_id=?1 ORDER BY collectible_id ASC;";
                IntPtr stmt = NativeSqlite3.Prepare(_db, sql);
                try
                {
                    NativeSqlite3.BindTextOrNull(stmt, 1, childId ?? string.Empty);
                    while (NativeSqlite3.Step(stmt) == NativeSqlite3.SQLITE_ROW)
                    {
                        list.Add(new CollectibleRecord
                        {
                            ChildId = NativeSqlite3.ColumnTextOrNull(stmt, 0) ?? string.Empty,
                            CollectibleId = NativeSqlite3.ColumnTextOrNull(stmt, 1) ?? string.Empty,
                            WorldId = NativeSqlite3.ColumnTextOrNull(stmt, 2) ?? string.Empty,
                            UnlockedAtUtc = NativeSqlite3.ColumnTextOrNull(stmt, 3) ?? string.Empty
                        });
                    }
                }
                finally { NativeSqlite3.FinalizeStmt(stmt); }
            }
            return list;
        }

        public void Dispose()
        {
            lock (_gate)
            {
                if (_db != IntPtr.Zero)
                {
                    NativeSqlite3.Close(_db);
                    _db = IntPtr.Zero;
                }
            }
        }

        private void RequireDone(IntPtr stmt)
        {
            int rc = NativeSqlite3.Step(stmt);
            if (rc != NativeSqlite3.SQLITE_DONE)
            {
                throw new InvalidOperationException("sqlite3_step failed (" + rc + "): " + NativeSqlite3.GetErrorMessage(_db));
            }
        }

        private static ChildProfile ReadProfileRow(IntPtr stmt)
        {
            return new ChildProfile
            {
                ChildId = NativeSqlite3.ColumnTextOrNull(stmt, 0) ?? string.Empty,
                Nickname = NativeSqlite3.ColumnTextOrNull(stmt, 1) ?? string.Empty,
                ActiveAvatarKey = NativeSqlite3.ColumnTextOrNull(stmt, 2) ?? CharacterRoster.Girl02,
                Tier = ParseEnum<AgeTier>(NativeSqlite3.ColumnTextOrNull(stmt, 3), AgeTier.TIER_B),
                LanguageMode = ParseEnum<LanguageMode>(NativeSqlite3.ColumnTextOrNull(stmt, 4), LanguageMode.BILINGUAL),
                UiLocale = NativeSqlite3.ColumnTextOrNull(stmt, 5) ?? "id-ID",
                DailyLimitMinutes = NativeSqlite3.ColumnInt(stmt, 6),
                EffortStars = NativeSqlite3.ColumnInt(stmt, 7)
            };
        }

        private static SkillMasteryRecord ReadMasteryRow(IntPtr stmt)
        {
            return new SkillMasteryRecord
            {
                ChildId = NativeSqlite3.ColumnTextOrNull(stmt, 0) ?? string.Empty,
                SkillId = NativeSqlite3.ColumnTextOrNull(stmt, 1) ?? string.Empty,
                Locale = NativeSqlite3.ColumnTextOrNull(stmt, 2) ?? "BILINGUAL",
                MasteryScore = NativeSqlite3.ColumnDouble(stmt, 3),
                Status = ParseEnum<MasteryStatus>(NativeSqlite3.ColumnTextOrNull(stmt, 4), MasteryStatus.UNSEEN),
                NoHintStreak = NativeSqlite3.ColumnInt(stmt, 5),
                DistinctDaysMastered = NativeSqlite3.ColumnInt(stmt, 6),
                LeitnerBox = NativeSqlite3.ColumnInt(stmt, 7),
                LastPracticedUtc = ParseIso(NativeSqlite3.ColumnTextOrNull(stmt, 8)),
                NextReviewUtc = ParseIso(NativeSqlite3.ColumnTextOrNull(stmt, 9)),
                LastStreakDayUtc = ParseIso(NativeSqlite3.ColumnTextOrNull(stmt, 10))
            };
        }

        private static string FormatIso(DateTime? dt)
        {
            if (!dt.HasValue) return null;
            return dt.Value.ToUniversalTime().ToString("o", CultureInfo.InvariantCulture);
        }

        private static DateTime? ParseIso(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return null;
            DateTime parsed;
            if (DateTime.TryParse(raw, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out parsed))
            {
                return parsed.ToUniversalTime();
            }
            return null;
        }

        private static T ParseEnum<T>(string raw, T fallback) where T : struct
        {
            if (string.IsNullOrEmpty(raw)) return fallback;
            T parsed;
            return Enum.TryParse<T>(raw, true, out parsed) ? parsed : fallback;
        }

        private static int Clamp(int value, int min, int max)
        {
            if (value < min) return min;
            if (value > max) return max;
            return value;
        }
    }
}
