using System;
using System.Collections.Generic;
using System.IO;
using Eirania.Core;

namespace Eirania.Localization
{
    /// <summary>
    /// Loads UI.json, Instructions.json, and LearningContent.json for id-ID and en-US.
    /// Indonesia-First default with safe fallback to id-ID then raw key marker if missing.
    /// </summary>
    public sealed class JsonLocalizationService : ILocalizationService
    {
        public const string DefaultLocale = "id-ID";
        public const string EnglishLocale = "en-US";

        private readonly Dictionary<string, Dictionary<string, string>> _strings =
            new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);

        private readonly Dictionary<string, Dictionary<string, LocalizedSkillData>> _skills =
            new Dictionary<string, Dictionary<string, LocalizedSkillData>>(StringComparer.OrdinalIgnoreCase);

        public void LoadStringTableJson(string locale, string jsonContent)
        {
            if (string.IsNullOrEmpty(locale) || string.IsNullOrEmpty(jsonContent)) return;
            Dictionary<string, object> root = SimpleJson.Parse(jsonContent) as Dictionary<string, object>;
            if (root == null) return;

            Dictionary<string, string> table = GetOrCreateStringTable(locale);
            foreach (KeyValuePair<string, object> kv in root)
            {
                if (kv.Key.StartsWith("_", StringComparison.Ordinal)) continue;
                string str = kv.Value as string;
                if (str != null)
                {
                    table[kv.Key] = str;
                }
            }
        }

        public void LoadLearningContentJson(string locale, string jsonContent)
        {
            if (string.IsNullOrEmpty(locale) || string.IsNullOrEmpty(jsonContent)) return;
            Dictionary<string, object> root = SimpleJson.Parse(jsonContent) as Dictionary<string, object>;
            if (root == null) return;

            object skillsObj;
            if (!root.TryGetValue("skills", out skillsObj)) return;
            List<object> list = skillsObj as List<object>;
            if (list == null) return;

            Dictionary<string, LocalizedSkillData> table = GetOrCreateSkillTable(locale);
            for (int i = 0; i < list.Count; i++)
            {
                Dictionary<string, object> row = list[i] as Dictionary<string, object>;
                if (row == null) continue;

                LocalizedSkillData item = new LocalizedSkillData();
                item.Locale = locale;
                item.SkillId = ReadString(row, "skill_id");
                item.Uppercase = ReadString(row, "uppercase");
                item.Lowercase = ReadString(row, "lowercase");
                item.PhoneticSound = ReadString(row, "phonetic_sound");
                item.AnchorObjectId = ReadString(row, "anchor_object_id");
                item.AnchorWord = ReadString(row, "anchor_word");

                object biObj;
                if (row.TryGetValue("bilingual_concept", out biObj))
                {
                    Dictionary<string, object> bi = biObj as Dictionary<string, object>;
                    if (bi != null)
                    {
                        item.BilingualIdWord = ReadString(bi, "id_word");
                        item.BilingualEnWord = ReadString(bi, "en_word");
                    }
                }

                object audioObj;
                if (row.TryGetValue("audio", out audioObj))
                {
                    Dictionary<string, object> audio = audioObj as Dictionary<string, object>;
                    if (audio != null)
                    {
                        item.BoyLetterClip = ReadString(audio, "boy_letter");
                        item.GirlLetterClip = ReadString(audio, "girl_letter");
                        item.BoyWordClip = ReadString(audio, "boy_word");
                        item.GirlWordClip = ReadString(audio, "girl_word");
                    }
                }

                object distObj;
                if (row.TryGetValue("distractors", out distObj))
                {
                    List<object> distList = distObj as List<object>;
                    if (distList != null)
                    {
                        List<string> d = new List<string>();
                        for (int j = 0; j < distList.Count; j++)
                        {
                            string s = distList[j] as string;
                            if (!string.IsNullOrEmpty(s)) d.Add(s);
                        }
                        item.Distractors = d.ToArray();
                    }
                }

                if (!string.IsNullOrEmpty(item.SkillId))
                {
                    table[item.SkillId] = item;
                }
            }
        }

        public void LoadFromDirectory(string localizationRootPath)
        {
            if (string.IsNullOrEmpty(localizationRootPath) || !Directory.Exists(localizationRootPath)) return;
            string[] locales = new string[] { DefaultLocale, EnglishLocale };
            for (int i = 0; i < locales.Length; i++)
            {
                string loc = locales[i];
                string dir = Path.Combine(localizationRootPath, loc);
                if (!Directory.Exists(dir)) continue;

                string uiPath = Path.Combine(dir, "UI.json");
                if (File.Exists(uiPath)) LoadStringTableJson(loc, File.ReadAllText(uiPath));

                string instPath = Path.Combine(dir, "Instructions.json");
                if (File.Exists(instPath)) LoadStringTableJson(loc, File.ReadAllText(instPath));

                string lcPath = Path.Combine(dir, "LearningContent.json");
                if (File.Exists(lcPath)) LoadLearningContentJson(loc, File.ReadAllText(lcPath));
            }
        }

        public string Get(string locale, string key)
        {
            if (string.IsNullOrEmpty(key)) return string.Empty;
            string normalized = NormalizeLocale(locale);
            Dictionary<string, string> table;
            string value;
            if (_strings.TryGetValue(normalized, out table) && table.TryGetValue(key, out value))
            {
                return value;
            }
            if (!string.Equals(normalized, DefaultLocale, StringComparison.OrdinalIgnoreCase) &&
                _strings.TryGetValue(DefaultLocale, out table) &&
                table.TryGetValue(key, out value))
            {
                return value;
            }
            return "[" + key + "]";
        }

        public string Format(string locale, string key, IDictionary<string, string> tokens)
        {
            string template = Get(locale, key);
            if (tokens == null || tokens.Count == 0) return template;
            string result = template;
            foreach (KeyValuePair<string, string> kv in tokens)
            {
                result = result.Replace("{" + kv.Key + "}", kv.Value ?? string.Empty);
            }
            return result;
        }

        public bool HasKey(string locale, string key)
        {
            if (string.IsNullOrEmpty(key)) return false;
            Dictionary<string, string> table;
            return _strings.TryGetValue(NormalizeLocale(locale), out table) && table.ContainsKey(key);
        }

        public LocalizedSkillData GetSkill(string locale, string skillId)
        {
            if (string.IsNullOrEmpty(skillId)) return null;
            string normalized = NormalizeLocale(locale);
            Dictionary<string, LocalizedSkillData> table;
            LocalizedSkillData skill;
            if (_skills.TryGetValue(normalized, out table) && table.TryGetValue(skillId, out skill))
            {
                return skill;
            }
            if (!string.Equals(normalized, DefaultLocale, StringComparison.OrdinalIgnoreCase) &&
                _skills.TryGetValue(DefaultLocale, out table) &&
                table.TryGetValue(skillId, out skill))
            {
                return skill;
            }
            return null;
        }

        public string ResolvePrimaryLocale(string uiLocale, LanguageMode mode)
        {
            if (mode == LanguageMode.EN_ONLY) return EnglishLocale;
            if (mode == LanguageMode.ID_ONLY) return DefaultLocale;
            return string.Equals(uiLocale, EnglishLocale, StringComparison.OrdinalIgnoreCase)
                ? EnglishLocale
                : DefaultLocale;
        }

        private static string NormalizeLocale(string locale)
        {
            if (string.Equals(locale, EnglishLocale, StringComparison.OrdinalIgnoreCase)) return EnglishLocale;
            return DefaultLocale;
        }

        private Dictionary<string, string> GetOrCreateStringTable(string locale)
        {
            Dictionary<string, string> table;
            if (!_strings.TryGetValue(locale, out table))
            {
                table = new Dictionary<string, string>(StringComparer.Ordinal);
                _strings[locale] = table;
            }
            return table;
        }

        private Dictionary<string, LocalizedSkillData> GetOrCreateSkillTable(string locale)
        {
            Dictionary<string, LocalizedSkillData> table;
            if (!_skills.TryGetValue(locale, out table))
            {
                table = new Dictionary<string, LocalizedSkillData>(StringComparer.Ordinal);
                _skills[locale] = table;
            }
            return table;
        }

        private static string ReadString(Dictionary<string, object> map, string key)
        {
            object val;
            if (map.TryGetValue(key, out val))
            {
                return val as string ?? string.Empty;
            }
            return string.Empty;
        }
    }
}
