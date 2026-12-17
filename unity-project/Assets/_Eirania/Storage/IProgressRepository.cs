using System.Collections.Generic;
using Eirania.Core;
using Eirania.Learning;

namespace Eirania.Storage
{
    public sealed class ChildProfile
    {
        public string ChildId { get; set; }
        public string Nickname { get; set; }
        public string ActiveAvatarKey { get; set; }
        public AgeTier Tier { get; set; }
        public LanguageMode LanguageMode { get; set; }
        public string UiLocale { get; set; }
        public int DailyLimitMinutes { get; set; }
        public int EffortStars { get; set; }

        public ChildProfile()
        {
            ChildId = string.Empty;
            Nickname = string.Empty;
            ActiveAvatarKey = CharacterRoster.Girl02;
            Tier = AgeTier.TIER_B;
            LanguageMode = LanguageMode.BILINGUAL;
            UiLocale = "id-ID";
            DailyLimitMinutes = 30;
            EffortStars = 0;
        }
    }

    public sealed class CollectibleRecord
    {
        public string ChildId { get; set; }
        public string CollectibleId { get; set; }
        public string WorldId { get; set; }
        public string UnlockedAtUtc { get; set; }

        public CollectibleRecord()
        {
            ChildId = string.Empty;
            CollectibleId = string.Empty;
            WorldId = string.Empty;
            UnlockedAtUtc = string.Empty;
        }
    }

    public interface IProgressRepository
    {
        void SaveProfile(ChildProfile profile);
        ChildProfile GetProfile(string childId);
        IList<ChildProfile> GetAllProfiles();
        void SetLanguageSettings(string childId, string uiLocale, LanguageMode mode);

        NameValidationResult SetCustomCharacterName(string childId, string characterId, string rawName, bool usedSuggestion, string updatedAtUtc);
        IDictionary<string, CustomCharacterNameEntry> GetCustomCharacterNames(string childId);
        string ResolveCharacterDisplayName(string childId, string characterId);

        SkillMasteryRecord GetMastery(string childId, string skillId, string locale);
        IList<SkillMasteryRecord> GetAllMastery(string childId);
        void UpsertMastery(SkillMasteryRecord record);

        int AddEffortStars(string childId, int deltaPositive);
        void UnlockCollectible(string childId, string collectibleId, string worldId, string unlockedAtUtc);
        IList<CollectibleRecord> GetCollectibles(string childId);
    }
}
