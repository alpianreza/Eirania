-- EIRANIA Offline-First SQLite Schema (Phase 3 - M1)
-- Source of truth: docs/01-foundation/04_Technical_Architecture.md & UI_DESIGN_SYSTEM.md (V2 Indonesia-First)

PRAGMA foreign_keys = ON;

CREATE TABLE IF NOT EXISTS parent_account (
  parent_id TEXT PRIMARY KEY,
  pin_or_gate_mode TEXT NOT NULL DEFAULT 'MATH' CHECK (pin_or_gate_mode IN ('MATH', 'HOLD_3S')),
  subscription_tier TEXT NOT NULL DEFAULT 'FREE' CHECK (subscription_tier IN ('FREE', 'PASS_MONTHLY', 'PASS_YEARLY', 'LIFETIME')),
  cloud_sync_enabled INTEGER NOT NULL DEFAULT 0 CHECK (cloud_sync_enabled IN (0, 1)),
  updated_at TEXT NOT NULL
);

CREATE TABLE IF NOT EXISTS child_profiles (
  child_id TEXT PRIMARY KEY,
  nickname TEXT NOT NULL,
  avatar_key TEXT NOT NULL CHECK (avatar_key IN ('CHAR_MC_BOY_01', 'CHAR_MC_BOY_02', 'CHAR_MC_GIRL_01', 'CHAR_MC_GIRL_02')),
  age_tier TEXT NOT NULL CHECK (age_tier IN ('TIER_A', 'TIER_B', 'TIER_C')),
  language_mode TEXT NOT NULL DEFAULT 'BILINGUAL' CHECK (language_mode IN ('ID_ONLY', 'EN_ONLY', 'BILINGUAL')),
  ui_locale TEXT NOT NULL DEFAULT 'id-ID' CHECK (ui_locale IN ('id-ID', 'en-US')),
  daily_limit_minutes INTEGER NOT NULL DEFAULT 30 CHECK (daily_limit_minutes >= 5 AND daily_limit_minutes <= 180),
  effort_stars INTEGER NOT NULL DEFAULT 0 CHECK (effort_stars >= 0),
  created_at TEXT NOT NULL,
  updated_at TEXT NOT NULL
);

CREATE TABLE IF NOT EXISTS child_character_names (
  child_id TEXT NOT NULL,
  character_id TEXT NOT NULL CHECK (character_id IN ('CHAR_MC_BOY_01', 'CHAR_MC_BOY_02', 'CHAR_MC_GIRL_01', 'CHAR_MC_GIRL_02')),
  display_name TEXT NOT NULL DEFAULT '',
  used_suggestion INTEGER NOT NULL DEFAULT 0 CHECK (used_suggestion IN (0, 1)),
  updated_at TEXT NOT NULL,
  PRIMARY KEY (child_id, character_id),
  FOREIGN KEY (child_id) REFERENCES child_profiles(child_id) ON DELETE CASCADE
);

CREATE TABLE IF NOT EXISTS skill_mastery (
  child_id TEXT NOT NULL,
  skill_id TEXT NOT NULL,
  locale TEXT NOT NULL DEFAULT 'UNIVERSAL' CHECK (locale IN ('id-ID', 'en-US', 'BILINGUAL', 'UNIVERSAL')),
  mastery_score REAL NOT NULL DEFAULT 0.0 CHECK (mastery_score >= 0.0 AND mastery_score <= 1.0),
  status TEXT NOT NULL DEFAULT 'UNSEEN' CHECK (status IN ('UNSEEN', 'INTRODUCED', 'PRACTICING', 'MASTERED', 'NEEDS_REVIEW')),
  no_hint_streak INTEGER NOT NULL DEFAULT 0 CHECK (no_hint_streak >= 0),
  distinct_days_mastered INTEGER NOT NULL DEFAULT 0 CHECK (distinct_days_mastered >= 0),
  leitner_box INTEGER NOT NULL DEFAULT 0 CHECK (leitner_box >= 0 AND leitner_box <= 5),
  last_practiced_at TEXT,
  next_review_at TEXT,
  PRIMARY KEY (child_id, skill_id, locale),
  FOREIGN KEY (child_id) REFERENCES child_profiles(child_id) ON DELETE CASCADE
);

CREATE TABLE IF NOT EXISTS learning_sessions (
  session_id TEXT PRIMARY KEY,
  child_id TEXT NOT NULL,
  world_id TEXT NOT NULL,
  started_at TEXT NOT NULL,
  duration_sec INTEGER NOT NULL DEFAULT 0 CHECK (duration_sec >= 0),
  FOREIGN KEY (child_id) REFERENCES child_profiles(child_id) ON DELETE CASCADE
);

CREATE TABLE IF NOT EXISTS attempt_logs (
  attempt_id TEXT PRIMARY KEY,
  session_id TEXT NOT NULL,
  child_id TEXT NOT NULL,
  skill_id TEXT NOT NULL,
  item_id TEXT NOT NULL,
  is_correct INTEGER NOT NULL CHECK (is_correct IN (0, 1)),
  hint_level INTEGER NOT NULL DEFAULT 0 CHECK (hint_level >= 0 AND hint_level <= 2),
  locale TEXT NOT NULL DEFAULT 'id-ID' CHECK (locale IN ('id-ID', 'en-US')),
  language_mode TEXT NOT NULL DEFAULT 'BILINGUAL' CHECK (language_mode IN ('ID_ONLY', 'EN_ONLY', 'BILINGUAL')),
  response_ms INTEGER CHECK (response_ms IS NULL OR response_ms >= 0),
  created_at TEXT NOT NULL,
  FOREIGN KEY (session_id) REFERENCES learning_sessions(session_id) ON DELETE CASCADE,
  FOREIGN KEY (child_id) REFERENCES child_profiles(child_id) ON DELETE CASCADE
);

CREATE TABLE IF NOT EXISTS collectibles (
  child_id TEXT NOT NULL,
  collectible_id TEXT NOT NULL,
  world_id TEXT NOT NULL,
  unlocked_at TEXT NOT NULL,
  PRIMARY KEY (child_id, collectible_id),
  FOREIGN KEY (child_id) REFERENCES child_profiles(child_id) ON DELETE CASCADE
);

CREATE TABLE IF NOT EXISTS daily_missions (
  child_id TEXT NOT NULL,
  mission_date TEXT NOT NULL,
  mission_id TEXT NOT NULL,
  progress INTEGER NOT NULL DEFAULT 0 CHECK (progress >= 0),
  target INTEGER NOT NULL CHECK (target > 0),
  completed INTEGER NOT NULL DEFAULT 0 CHECK (completed IN (0, 1)),
  PRIMARY KEY (child_id, mission_date, mission_id),
  FOREIGN KEY (child_id) REFERENCES child_profiles(child_id) ON DELETE CASCADE
);

CREATE TABLE IF NOT EXISTS app_settings (
  setting_key TEXT PRIMARY KEY,
  setting_value TEXT NOT NULL
);

CREATE INDEX IF NOT EXISTS idx_skill_mastery_review ON skill_mastery(child_id, status, next_review_at);
CREATE INDEX IF NOT EXISTS idx_attempt_logs_child_time ON attempt_logs(child_id, created_at);
CREATE INDEX IF NOT EXISTS idx_collectibles_world ON collectibles(child_id, world_id);
