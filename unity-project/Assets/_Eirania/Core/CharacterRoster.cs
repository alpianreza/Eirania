using System;
using System.Collections.Generic;

namespace Eirania.Core
{
    public enum VoiceProfileId
    {
        VOICE_HERO_BOY = 0,
        VOICE_HERO_GIRL = 1
    }

    public enum AgeTier
    {
        TIER_A = 0,
        TIER_B = 1,
        TIER_C = 2
    }

    public enum LanguageMode
    {
        BILINGUAL = 0,
        ID_ONLY = 1,
        EN_ONLY = 2
    }

    public sealed class CharacterDefinition
    {
        public string CharacterId { get; private set; }
        public string ConceptCode { get; private set; }
        public string OptionalSuggestedName { get; private set; }
        public VoiceProfileId VoiceProfile { get; private set; }
        public bool IsHijabStyle { get; private set; }

        public CharacterDefinition(
            string characterId,
            string conceptCode,
            string optionalSuggestedName,
            VoiceProfileId voiceProfile,
            bool isHijabStyle)
        {
            CharacterId = characterId;
            ConceptCode = conceptCode;
            OptionalSuggestedName = optionalSuggestedName;
            VoiceProfile = voiceProfile;
            IsHijabStyle = isHijabStyle;
        }
    }

    /// <summary>
    /// Canonical roster of the 4 equal-ability V2 Indonesian child protagonists.
    /// Shared 1.00m base rig and 2 universal offline voice profiles without hardcoded names.
    /// </summary>
    public static class CharacterRoster
    {
        public const string Boy01 = "CHAR_MC_BOY_01";
        public const string Boy02 = "CHAR_MC_BOY_02";
        public const string Girl01 = "CHAR_MC_GIRL_01";
        public const string Girl02 = "CHAR_MC_GIRL_02";

        private static readonly CharacterDefinition[] Definitions = new CharacterDefinition[]
        {
            new CharacterDefinition(Boy01, "IB1", "Daru", VoiceProfileId.VOICE_HERO_BOY, false),
            new CharacterDefinition(Boy02, "IB3", "Danis", VoiceProfileId.VOICE_HERO_BOY, false),
            new CharacterDefinition(Girl01, "IG1", "Kinasih", VoiceProfileId.VOICE_HERO_GIRL, false),
            new CharacterDefinition(Girl02, "IG3", "Shafia", VoiceProfileId.VOICE_HERO_GIRL, true)
        };

        public static IReadOnlyList<CharacterDefinition> All
        {
            get { return Definitions; }
        }

        public static bool IsValidCharacterId(string characterId)
        {
            return Find(characterId) != null;
        }

        public static CharacterDefinition Find(string characterId)
        {
            if (string.IsNullOrEmpty(characterId)) return null;
            for (int i = 0; i < Definitions.Length; i++)
            {
                if (string.Equals(Definitions[i].CharacterId, characterId, StringComparison.Ordinal))
                {
                    return Definitions[i];
                }
            }
            return null;
        }

        public static VoiceProfileId GetVoiceProfile(string characterId)
        {
            CharacterDefinition def = Find(characterId);
            if (def == null)
            {
                throw new ArgumentException("Unknown canonical characterId: " + characterId, "characterId");
            }
            return def.VoiceProfile;
        }
    }
}
