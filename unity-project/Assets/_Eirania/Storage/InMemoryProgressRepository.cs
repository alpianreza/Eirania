using System;
using System.Collections.Generic;
using Eirania.Core;
using Eirania.Learning;

namespace Eirania.Storage
{
    /// <summary>
    /// Deterministic in-memory mirror of 001_initial_schema.sql for EditMode domain tests
    /// and headless runtime verification prior to Unity native SQLite plugin wiring in M2.
    /// </summary>
    public sealed class InMemoryProgressRepository : IProgressRepository
    {
        private readonly Dictionary<string, ChildProfile> _profiles = new Dictionary<string, ChildProfile>(StringComparer.Ordinal);
        private readonly Dictionary<string, Dictionary<string, CustomCharacterNameEntry>> _charNames = new Dictionary<string, Dictionary<string, CustomCharacterNameEntry>>(StringComparer.Ordinal);
        private readonly Dictionary<string, SkillMasteryRecord> _mastery = new Dictionary<string, SkillMasteryRecord>(StringComparer.Ordinal);
        private readonly Dictionary<string, Dictionary<string, CollectibleRecord>> _collectibles = new Dictionary<string, Dictionary<string, CollectibleRecord>>(StringComparer.Ordinal);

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
            _profiles[profile.ChildId] = profile;
        }

        public ChildProfile GetProfile(string childId)
        {
            ChildProfile profile;
            if (_profiles.TryGetValue(childId, out profile)) return profile;
            return null;
        }

        public IList<ChildProfile> GetAllProfiles()
        {
            List<ChildProfile> list = new List<ChildProfile>(_profiles.Values);
            list.Sort(delegate(ChildProfile a, ChildProfile b)
            {
                return string.Compare(a.ChildId, b.ChildId, StringComparison.Ordinal);
            });
            return list;
        }

        public void SetLanguageSettings(string childId, string uiLocale, LanguageMode mode)
        {
            ChildProfile profile = RequireProfile(childId);
            if (!string.Equals(uiLocale, "id-ID", StringComparison.Ordinal) && !string.Equals(uiLocale, "en-US", StringComparison.Ordinal))
            {
                throw new ArgumentException("Unsupported uiLocale: " + uiLocale, "uiLocale");
            }
            // Switching language NEVER resets mastery or stars.
            profile.UiLocale = uiLocale;
            profile.LanguageMode = mode;
        }

        public NameValidationResult SetCustomCharacterName(string childId, string characterId, string rawName, bool usedSuggestion, string updatedAtUtc)
        {
            RequireProfile(childId);
            if (!CharacterRoster.IsValidCharacterId(characterId))
            {
                return new NameValidationResult(false, string.Empty, "INVALID_CHARACTER_ID");
            }

            NameValidationResult validation = CharacterDisplayNameResolver.ValidateCustomName(rawName);
            if (!validation.IsValid)
            {
                return validation;
            }

            Dictionary<string, CustomCharacterNameEntry> map;
            if (!_charNames.TryGetValue(childId, out map))
            {
                map = new Dictionary<string, CustomCharacterNameEntry>(StringComparer.Ordinal);
                _charNames[childId] = map;
            }

            map[characterId] = new CustomCharacterNameEntry(characterId, validation.NormalizedName, usedSuggestion, updatedAtUtc);
            return validation;
        }

        public IDictionary<string, CustomCharacterNameEntry> GetCustomCharacterNames(string childId)
        {
            Dictionary<string, CustomCharacterNameEntry> map;
            if (_charNames.TryGetValue(childId, out map))
            {
                return new Dictionary<string, CustomCharacterNameEntry>(map, StringComparer.Ordinal);
            }
            return new Dictionary<string, CustomCharacterNameEntry>(StringComparer.Ordinal);
        }

        public string ResolveCharacterDisplayName(string childId, string characterId)
        {
            ChildProfile profile = RequireProfile(childId);
            IDictionary<string, CustomCharacterNameEntry> map = GetCustomCharacterNames(childId);
            CustomCharacterNameEntry entry;
            map.TryGetValue(characterId, out entry);
            return CharacterDisplayNameResolver.Resolve(characterId, entry, profile.UiLocale);
        }

        public SkillMasteryRecord GetMastery(string childId, string skillId, string locale)
        {
            string key = BuildMasteryKey(childId, skillId, locale);
            SkillMasteryRecord rec;
            if (_mastery.TryGetValue(key, out rec)) return rec;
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
            string prefix = childId + "|";
            foreach (KeyValuePair<string, SkillMasteryRecord> kv in _mastery)
            {
                if (kv.Key.StartsWith(prefix, StringComparison.Ordinal))
                {
                    list.Add(kv.Value);
                }
            }
            return list;
        }

        public void UpsertMastery(SkillMasteryRecord record)
        {
            if (record == null) throw new ArgumentNullException("record");
            RequireProfile(record.ChildId);
            _mastery[BuildMasteryKey(record.ChildId, record.SkillId, record.Locale)] = record;
        }

        public int AddEffortStars(string childId, int deltaPositive)
        {
            if (deltaPositive < 0)
            {
                throw new ArgumentOutOfRangeException("deltaPositive", "Effort stars cannot be deducted.");
            }
            ChildProfile profile = RequireProfile(childId);
            profile.EffortStars += deltaPositive;
            return profile.EffortStars;
        }

        public void UnlockCollectible(string childId, string collectibleId, string worldId, string unlockedAtUtc)
        {
            RequireProfile(childId);
            Dictionary<string, CollectibleRecord> bag;
            if (!_collectibles.TryGetValue(childId, out bag))
            {
                bag = new Dictionary<string, CollectibleRecord>(StringComparer.Ordinal);
                _collectibles[childId] = bag;
            }
            if (!bag.ContainsKey(collectibleId))
            {
                bag[collectibleId] = new CollectibleRecord
                {
                    ChildId = childId,
                    CollectibleId = collectibleId,
                    WorldId = worldId,
                    UnlockedAtUtc = unlockedAtUtc ?? string.Empty
                };
            }
        }

        public IList<CollectibleRecord> GetCollectibles(string childId)
        {
            List<CollectibleRecord> list = new List<CollectibleRecord>();
            Dictionary<string, CollectibleRecord> bag;
            if (_collectibles.TryGetValue(childId, out bag))
            {
                foreach (CollectibleRecord rec in bag.Values) list.Add(rec);
            }
            return list;
        }

        private ChildProfile RequireProfile(string childId)
        {
            ChildProfile p = GetProfile(childId);
            if (p == null) throw new KeyNotFoundException("Child profile not found: " + childId);
            return p;
        }

        private static string BuildMasteryKey(string childId, string skillId, string locale)
        {
            return string.Format("{0}|{1}|{2}", childId, skillId, locale);
        }
    }
}
