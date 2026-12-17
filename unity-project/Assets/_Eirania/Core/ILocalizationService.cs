using System.Collections.Generic;

namespace Eirania.Core
{
    public sealed class LocalizedSkillData
    {
        public string SkillId { get; set; }
        public string Locale { get; set; }
        public string Uppercase { get; set; }
        public string Lowercase { get; set; }
        public string PhoneticSound { get; set; }
        public string AnchorObjectId { get; set; }
        public string AnchorWord { get; set; }
        public string BilingualIdWord { get; set; }
        public string BilingualEnWord { get; set; }
        public string BoyLetterClip { get; set; }
        public string GirlLetterClip { get; set; }
        public string BoyWordClip { get; set; }
        public string GirlWordClip { get; set; }
        public string[] Distractors { get; set; }

        public LocalizedSkillData()
        {
            SkillId = string.Empty;
            Locale = "id-ID";
            Uppercase = string.Empty;
            Lowercase = string.Empty;
            PhoneticSound = string.Empty;
            AnchorObjectId = string.Empty;
            AnchorWord = string.Empty;
            BilingualIdWord = string.Empty;
            BilingualEnWord = string.Empty;
            BoyLetterClip = string.Empty;
            GirlLetterClip = string.Empty;
            BoyWordClip = string.Empty;
            GirlWordClip = string.Empty;
            Distractors = new string[0];
        }
    }

    /// <summary>
    /// Engine-agnostic localization contract backed by Localization/{id-ID,en-US}/*.json.
    /// Zero hardcoded gameplay strings in C#.
    /// </summary>
    public interface ILocalizationService
    {
        string Get(string locale, string key);
        string Format(string locale, string key, IDictionary<string, string> tokens);
        bool HasKey(string locale, string key);
        LocalizedSkillData GetSkill(string locale, string skillId);
        string ResolvePrimaryLocale(string uiLocale, LanguageMode mode);
    }
}
