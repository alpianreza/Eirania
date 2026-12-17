using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace Eirania.Core
{
    public sealed class NameValidationResult
    {
        public bool IsValid { get; private set; }
        public string NormalizedName { get; private set; }
        public string ErrorCode { get; private set; }

        public NameValidationResult(bool isValid, string normalizedName, string errorCode)
        {
            IsValid = isValid;
            NormalizedName = normalizedName;
            ErrorCode = errorCode;
        }
    }

    public sealed class CustomCharacterNameEntry
    {
        public string CharacterId { get; set; }
        public string DisplayName { get; set; }
        public bool UsedSuggestion { get; set; }
        public string UpdatedAtUtc { get; set; }

        public CustomCharacterNameEntry()
        {
            CharacterId = string.Empty;
            DisplayName = string.Empty;
            UsedSuggestion = false;
            UpdatedAtUtc = string.Empty;
        }

        public CustomCharacterNameEntry(string characterId, string displayName, bool usedSuggestion, string updatedAtUtc)
        {
            CharacterId = characterId;
            DisplayName = displayName ?? string.Empty;
            UsedSuggestion = usedSuggestion;
            UpdatedAtUtc = updatedAtUtc ?? string.Empty;
        }
    }

    /// <summary>
    /// Enforces all 10 Custom Character Naming rules: validation (1-16 chars, Latin+space/-/'),
    /// COPPA-safe fallback chain, and dynamic token binding across UI and subtitles.
    /// </summary>
    public static class CharacterDisplayNameResolver
    {
        public const int MaxLength = 16;

        private static readonly HashSet<string> BlockedWords = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "anjing", "babi", "bangsat", "bodoh", "goblok", "tolol", "kontol", "memek", "jancok",
            "idiot", "stupid", "fuck", "shit", "bitch", "asshole", "bastard", "porn", "sex",
            "admin", "system", "http", "https", "www"
        };

        private static readonly Regex CollapseSpaces = new Regex(@"\s+", RegexOptions.Compiled);
        private static readonly Regex AllowedChars = new Regex(@"^[A-Za-z\u00C0-\u024F\s\-']+$", RegexOptions.Compiled);
        private static readonly Regex HasLetter = new Regex(@"[A-Za-z\u00C0-\u024F]", RegexOptions.Compiled);

        public static NameValidationResult ValidateCustomName(string rawInput)
        {
            if (string.IsNullOrWhiteSpace(rawInput))
            {
                return new NameValidationResult(true, string.Empty, string.Empty);
            }

            string normalized = CollapseSpaces.Replace(rawInput.Trim(), " ");

            for (int i = 0; i < normalized.Length; i++)
            {
                char ch = normalized[i];
                if (char.IsControl(ch) || char.IsSurrogate(ch))
                {
                    return new NameValidationResult(false, string.Empty, "DISALLOWED_CONTROL_OR_EMOJI");
                }
            }

            if (normalized.IndexOf('<') >= 0 || normalized.IndexOf('>') >= 0)
            {
                return new NameValidationResult(false, string.Empty, "DISALLOWED_MARKUP");
            }

            string lower = normalized.ToLowerInvariant();
            if (lower.Contains("http:") || lower.Contains("https:") || lower.Contains("www.") || lower.Contains(".com") || lower.Contains(".id"))
            {
                return new NameValidationResult(false, string.Empty, "DISALLOWED_URL");
            }

            if (normalized.Length > MaxLength)
            {
                return new NameValidationResult(false, string.Empty, "EXCEEDS_MAX_LENGTH_16");
            }

            if (!AllowedChars.IsMatch(normalized) || !HasLetter.IsMatch(normalized))
            {
                return new NameValidationResult(false, string.Empty, "INVALID_CHARACTERS");
            }

            string[] tokens = normalized.Split(new char[] { ' ', '-', '\'' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < tokens.Length; i++)
            {
                if (BlockedWords.Contains(tokens[i]))
                {
                    return new NameValidationResult(false, string.Empty, "INAPPROPRIATE_WORD");
                }
            }

            return new NameValidationResult(true, normalized, string.Empty);
        }

        public static string GetUniversalFallback(string uiLocale)
        {
            if (string.Equals(uiLocale, "en-US", StringComparison.OrdinalIgnoreCase))
            {
                return "Friend";
            }
            return "Sahabat";
        }

        public static string Resolve(string characterId, CustomCharacterNameEntry entry, string uiLocale)
        {
            CharacterDefinition def = CharacterRoster.Find(characterId);
            if (def == null)
            {
                return GetUniversalFallback(uiLocale);
            }

            if (entry != null)
            {
                NameValidationResult check = ValidateCustomName(entry.DisplayName);
                if (check.IsValid && !string.IsNullOrEmpty(check.NormalizedName))
                {
                    return check.NormalizedName;
                }
                if (entry.UsedSuggestion)
                {
                    return def.OptionalSuggestedName;
                }
            }

            return GetUniversalFallback(uiLocale);
        }

        public static string FormatTemplate(
            string template,
            string activeCharacterId,
            IDictionary<string, CustomCharacterNameEntry> entries,
            string uiLocale)
        {
            if (string.IsNullOrEmpty(template)) return string.Empty;

            string activeName = Resolve(activeCharacterId, GetEntry(entries, activeCharacterId), uiLocale);
            string result = template.Replace("{active_char_name}", activeName);
            result = result.Replace("{char_mc_boy_01_name}", Resolve(CharacterRoster.Boy01, GetEntry(entries, CharacterRoster.Boy01), uiLocale));
            result = result.Replace("{char_mc_boy_02_name}", Resolve(CharacterRoster.Boy02, GetEntry(entries, CharacterRoster.Boy02), uiLocale));
            result = result.Replace("{char_mc_girl_01_name}", Resolve(CharacterRoster.Girl01, GetEntry(entries, CharacterRoster.Girl01), uiLocale));
            result = result.Replace("{char_mc_girl_02_name}", Resolve(CharacterRoster.Girl02, GetEntry(entries, CharacterRoster.Girl02), uiLocale));
            return result;
        }

        private static CustomCharacterNameEntry GetEntry(IDictionary<string, CustomCharacterNameEntry> entries, string characterId)
        {
            if (entries == null) return null;
            CustomCharacterNameEntry val;
            if (entries.TryGetValue(characterId, out val)) return val;
            return null;
        }
    }
}
