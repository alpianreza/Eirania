-- EIRANIA Additive Migration 002 (Phase 3 - M2)
-- Adds last_streak_day_at column to persist SkillMasteryRecord.LastStreakDayUtc
-- without altering existing rows or dropping any data.

ALTER TABLE skill_mastery ADD COLUMN last_streak_day_at TEXT;
