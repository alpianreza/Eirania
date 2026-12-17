using System;
using System.IO;

namespace Eirania.Storage.Unity
{
    public sealed class RepositoryCreationResult
    {
        public IProgressRepository Repository { get; private set; }
        public string BackendName { get; private set; }
        public string StoragePath { get; private set; }

        public RepositoryCreationResult(IProgressRepository repository, string backendName, string storagePath)
        {
            Repository = repository;
            BackendName = backendName;
            StoragePath = storagePath;
        }
    }

    /// <summary>
    /// Prefers native SQLite (001_initial_schema.sql + 002_add_last_streak_day.sql).
    /// Falls back transparently to atomic JSON storage only if native sqlite3 is absent.
    /// </summary>
    public static class ProgressRepositoryFactory
    {
        public const string EmbeddedSchema001 =
            "PRAGMA foreign_keys = ON;\n" +
            "CREATE TABLE IF NOT EXISTS parent_account (parent_id TEXT PRIMARY KEY, pin_or_gate_mode TEXT NOT NULL DEFAULT 'MATH', subscription_tier TEXT NOT NULL DEFAULT 'FREE', cloud_sync_enabled INTEGER NOT NULL DEFAULT 0, updated_at TEXT NOT NULL);\n" +
            "CREATE TABLE IF NOT EXISTS child_profiles (child_id TEXT PRIMARY KEY, nickname TEXT NOT NULL, avatar_key TEXT NOT NULL CHECK (avatar_key IN ('CHAR_MC_BOY_01','CHAR_MC_BOY_02','CHAR_MC_GIRL_01','CHAR_MC_GIRL_02')), age_tier TEXT NOT NULL CHECK (age_tier IN ('TIER_A','TIER_B','TIER_C')), language_mode TEXT NOT NULL DEFAULT 'BILINGUAL' CHECK (language_mode IN ('ID_ONLY','EN_ONLY','BILINGUAL')), ui_locale TEXT NOT NULL DEFAULT 'id-ID' CHECK (ui_locale IN ('id-ID','en-US')), daily_limit_minutes INTEGER NOT NULL DEFAULT 30 CHECK (daily_limit_minutes >= 5 AND daily_limit_minutes <= 180), effort_stars INTEGER NOT NULL DEFAULT 0 CHECK (effort_stars >= 0), created_at TEXT NOT NULL, updated_at TEXT NOT NULL);\n" +
            "CREATE TABLE IF NOT EXISTS child_character_names (child_id TEXT NOT NULL, character_id TEXT NOT NULL CHECK (character_id IN ('CHAR_MC_BOY_01','CHAR_MC_BOY_02','CHAR_MC_GIRL_01','CHAR_MC_GIRL_02')), display_name TEXT NOT NULL DEFAULT '', used_suggestion INTEGER NOT NULL DEFAULT 0 CHECK (used_suggestion IN (0,1)), updated_at TEXT NOT NULL, PRIMARY KEY (child_id, character_id), FOREIGN KEY (child_id) REFERENCES child_profiles(child_id) ON DELETE CASCADE);\n" +
            "CREATE TABLE IF NOT EXISTS skill_mastery (child_id TEXT NOT NULL, skill_id TEXT NOT NULL, locale TEXT NOT NULL DEFAULT 'UNIVERSAL', mastery_score REAL NOT NULL DEFAULT 0.0, status TEXT NOT NULL DEFAULT 'UNSEEN', no_hint_streak INTEGER NOT NULL DEFAULT 0, distinct_days_mastered INTEGER NOT NULL DEFAULT 0, leitner_box INTEGER NOT NULL DEFAULT 0, last_practiced_at TEXT, next_review_at TEXT, PRIMARY KEY (child_id, skill_id, locale), FOREIGN KEY (child_id) REFERENCES child_profiles(child_id) ON DELETE CASCADE);\n" +
            "CREATE TABLE IF NOT EXISTS collectibles (child_id TEXT NOT NULL, collectible_id TEXT NOT NULL, world_id TEXT NOT NULL, unlocked_at TEXT NOT NULL, PRIMARY KEY (child_id, collectible_id), FOREIGN KEY (child_id) REFERENCES child_profiles(child_id) ON DELETE CASCADE);\n";

        public static RepositoryCreationResult Create(string persistentDirectory, string externalSchemaSql = null)
        {
            if (string.IsNullOrEmpty(persistentDirectory))
            {
                persistentDirectory = Path.Combine(Path.GetTempPath(), "Eirania");
            }
            if (!Directory.Exists(persistentDirectory)) Directory.CreateDirectory(persistentDirectory);

            if (NativeSqlite3.IsAvailable())
            {
                string dbPath = Path.Combine(persistentDirectory, "eirania.db");
                string ddl = string.IsNullOrEmpty(externalSchemaSql) ? EmbeddedSchema001 : externalSchemaSql;
                try
                {
                    SqliteProgressRepository repo = new SqliteProgressRepository(dbPath, ddl);
                    return new RepositoryCreationResult(repo, "SQLite " + NativeSqlite3.GetVersion(), dbPath);
                }
                catch
                {
                    // Fall through to atomic JSON if SQLite runtime open fails.
                }
            }

            string jsonPath = Path.Combine(persistentDirectory, "eirania_progress.json");
            return new RepositoryCreationResult(new JsonFileProgressRepository(jsonPath), "JSON-Fallback", jsonPath);
        }
    }
}
