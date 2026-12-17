using System;
using System.Collections.Generic;
using Eirania.Core;
using Eirania.Learning;
using Eirania.Storage;

namespace Eirania.Worlds.W01
{
    public enum LetterChallengeType
    {
        UpperLowerMatch = 0,
        PhonicsSoundMatch = 1,
        LetterObjectMatch = 2
    }

    public sealed class LetterItemDefinition
    {
        public string SkillId { get; private set; }
        public string Uppercase { get; private set; }
        public string Lowercase { get; private set; }
        public AgeTier MinTier { get; private set; }
        public string AnchorId { get; private set; }
        public string AnchorEn { get; private set; }
        public string BilingualId { get; private set; }
        public string BilingualEn { get; private set; }
        public string[] Distractors { get; private set; }

        public LetterItemDefinition(
            string skillId,
            string uppercase,
            string lowercase,
            AgeTier minTier,
            string anchorId,
            string anchorEn,
            string bilingualId,
            string bilingualEn,
            params string[] distractors)
        {
            SkillId = skillId;
            Uppercase = uppercase;
            Lowercase = lowercase;
            MinTier = minTier;
            AnchorId = anchorId;
            AnchorEn = anchorEn;
            BilingualId = bilingualId;
            BilingualEn = bilingualEn;
            Distractors = distractors ?? new string[0];
        }
    }

    public sealed class LetterChallengePrompt
    {
        public string SkillId { get; set; }
        public LetterChallengeType ChallengeType { get; set; }
        public string PrimaryLocale { get; set; }
        public string PromptKey { get; set; }
        public string PromptLetter { get; set; }
        public string PromptAnchorWord { get; set; }
        public string PhoneticSound { get; set; }
        public string PromptSubtitle { get; set; }
        public string BilingualIndonesianWord { get; set; }
        public string BilingualEnglishWord { get; set; }
        public string StructuredEnglishBridge { get; set; }
        public string PrimaryVoClipKey { get; set; }
        public string SecondaryEnglishVoClipKey { get; set; }
        public string[] Choices { get; set; }
        public string ExpectedAnswer { get; set; }

        public LetterChallengePrompt()
        {
            SkillId = string.Empty;
            PrimaryLocale = "id-ID";
            PromptKey = string.Empty;
            PromptLetter = string.Empty;
            PromptAnchorWord = string.Empty;
            PhoneticSound = string.Empty;
            PromptSubtitle = string.Empty;
            BilingualIndonesianWord = string.Empty;
            BilingualEnglishWord = string.Empty;
            StructuredEnglishBridge = string.Empty;
            PrimaryVoClipKey = string.Empty;
            SecondaryEnglishVoClipKey = string.Empty;
            Choices = new string[0];
            ExpectedAnswer = string.Empty;
        }
    }

    public sealed class AttemptFeedbackResult
    {
        public bool IsCorrect { get; set; }
        public int ActiveHintLevel { get; set; }
        public bool FadeDistractors { get; set; }
        public string FeedbackMessageKey { get; set; }
        public int EffortStarsAwarded { get; set; }
        public int TotalEffortStars { get; set; }
        public bool SessionCompleted { get; set; }
        public string UnlockedCollectibleId { get; set; }

        public AttemptFeedbackResult()
        {
            FeedbackMessageKey = string.Empty;
            UnlockedCollectibleId = string.Empty;
        }
    }

    /// <summary>
    /// Playable domain controller for W01_LETTER_FOREST Mini-Game (Letters A-E).
    /// Supports Indonesia-First + Belajar Inggris, 2 universal VO profiles, 3-level gentle hints,
    /// deterministic adaptive selection, and zero-punishment rewards.
    /// </summary>
    public sealed class LetterForestMiniGameController
    {
        public const string WorldId = "W01_LETTER_FOREST";

        private static readonly LetterItemDefinition[] AlphaAETable = new LetterItemDefinition[]
        {
            new LetterItemDefinition("LF.ALPHA.A", "A", "a", AgeTier.TIER_A, "Apel", "Apple", "Apel", "Apple", "B", "E"),
            new LetterItemDefinition("LF.ALPHA.B", "B", "b", AgeTier.TIER_A, "Bola", "Ball", "Bola", "Ball", "D", "A"),
            new LetterItemDefinition("LF.ALPHA.C", "C", "c", AgeTier.TIER_B, "Cangkir", "Cat", "Cangkir", "Cup", "A", "D"),
            new LetterItemDefinition("LF.ALPHA.D", "D", "d", AgeTier.TIER_B, "Daun", "Duck", "Daun", "Leaf", "B", "C"),
            new LetterItemDefinition("LF.ALPHA.E", "E", "e", AgeTier.TIER_A, "Ember", "Egg", "Ember", "Bucket", "A", "C")
        };

        private readonly IProgressRepository _repo;
        private readonly AdaptiveLearningEngine _engine;
        private readonly ILocalizationService _localization;
        private readonly List<SkillNodeDefinition> _nodes;

        private string _activeChildId;
        private List<LetterChallengePrompt> _roundQueue;
        private int _currentIndex;
        private int _wrongStreakOnCurrent;
        private int _maxHintShownOnCurrent;

        public bool IsRoundActive { get { return _roundQueue != null && _currentIndex < _roundQueue.Count; } }
        public int CurrentIndex { get { return _currentIndex; } }
        public int TotalChallenges { get { return _roundQueue == null ? 0 : _roundQueue.Count; } }

        public LetterForestMiniGameController(IProgressRepository repo, AdaptiveLearningEngine engine)
            : this(repo, engine, null)
        {
        }

        public LetterForestMiniGameController(IProgressRepository repo, AdaptiveLearningEngine engine, ILocalizationService localization)
        {
            _repo = repo;
            _engine = engine;
            _localization = localization;
            _nodes = new List<SkillNodeDefinition>();
            for (int i = 0; i < AlphaAETable.Length; i++)
            {
                _nodes.Add(new SkillNodeDefinition(AlphaAETable[i].SkillId, WorldId, AlphaAETable[i].MinTier));
            }
            _roundQueue = new List<LetterChallengePrompt>();
        }

        public static IReadOnlyList<LetterItemDefinition> GetAlphaAEItems()
        {
            return AlphaAETable;
        }

        public IList<LetterChallengePrompt> StartRound(string childId, int challengeCount, DateTime todayUtc)
        {
            ChildProfile profile = _repo.GetProfile(childId);
            if (profile == null) throw new KeyNotFoundException("Child profile not found: " + childId);

            _activeChildId = childId;
            string masteryLocale = ResolveMasteryLocale(profile);
            Dictionary<string, SkillMasteryRecord> map = new Dictionary<string, SkillMasteryRecord>(StringComparer.Ordinal);
            for (int i = 0; i < _nodes.Count; i++)
            {
                SkillMasteryRecord rec = _repo.GetMastery(childId, _nodes[i].SkillId, masteryLocale);
                map[_nodes[i].SkillId] = rec;
            }

            List<SkillNodeDefinition> selected = _engine.SelectNextChallenges(profile.Tier, WorldId, _nodes, map, challengeCount, todayUtc);
            _roundQueue = new List<LetterChallengePrompt>();
            string activeCharName = _repo.ResolveCharacterDisplayName(childId, profile.ActiveAvatarKey);
            VoiceProfileId vo = CharacterRoster.GetVoiceProfile(profile.ActiveAvatarKey);

            for (int i = 0; i < selected.Count; i++)
            {
                LetterItemDefinition item = FindItem(selected[i].SkillId);
                LetterChallengeType ctype = (LetterChallengeType)(i % 3);
                _roundQueue.Add(BuildPrompt(item, ctype, profile.UiLocale, profile.LanguageMode, vo, activeCharName));
            }

            _currentIndex = 0;
            _wrongStreakOnCurrent = 0;
            _maxHintShownOnCurrent = 0;
            return new List<LetterChallengePrompt>(_roundQueue);
        }

        public LetterChallengePrompt GetCurrentPrompt()
        {
            if (!IsRoundActive) return null;
            return _roundQueue[_currentIndex];
        }

        public AttemptFeedbackResult SubmitAnswer(string selectedAnswer, DateTime attemptUtc)
        {
            if (!IsRoundActive)
            {
                throw new InvalidOperationException("No active mini-game round.");
            }

            ChildProfile profile = _repo.GetProfile(_activeChildId);
            LetterChallengePrompt current = _roundQueue[_currentIndex];
            bool isCorrect = string.Equals(selectedAnswer, current.ExpectedAnswer, StringComparison.Ordinal);

            AttemptFeedbackResult result = new AttemptFeedbackResult();
            result.IsCorrect = isCorrect;

            if (isCorrect)
            {
                int usedHint = _maxHintShownOnCurrent;
                string masteryLocale = ResolveMasteryLocale(profile);
                SkillMasteryRecord rec = _repo.GetMastery(_activeChildId, current.SkillId, masteryLocale);
                _engine.RecordAttempt(rec, profile.Tier, true, usedHint, attemptUtc);
                _repo.UpsertMastery(rec);

                int starsEarned = (usedHint == 0) ? 2 : 1;
                result.EffortStarsAwarded = starsEarned;
                result.TotalEffortStars = _repo.AddEffortStars(_activeChildId, starsEarned);
                result.ActiveHintLevel = usedHint;
                result.FeedbackMessageKey = "feedback.correct";

                LetterItemDefinition item = FindItem(current.SkillId);
                string collectibleId = "COL_LF_" + item.Uppercase;
                _repo.UnlockCollectible(_activeChildId, collectibleId, WorldId, attemptUtc.ToString("o"));
                result.UnlockedCollectibleId = collectibleId;

                _currentIndex++;
                _wrongStreakOnCurrent = 0;
                _maxHintShownOnCurrent = 0;
                result.SessionCompleted = !IsRoundActive;
            }
            else
            {
                _wrongStreakOnCurrent++;
                string masteryLocale = ResolveMasteryLocale(profile);
                SkillMasteryRecord rec = _repo.GetMastery(_activeChildId, current.SkillId, masteryLocale);
                _engine.RecordAttempt(rec, profile.Tier, false, 0, attemptUtc);
                _repo.UpsertMastery(rec);

                // Anti-Dark-Pattern: zero star deduction! Only gentle escalating hints.
                result.EffortStarsAwarded = 0;
                result.TotalEffortStars = profile.EffortStars;
                if (_wrongStreakOnCurrent == 1)
                {
                    result.ActiveHintLevel = 0;
                    result.FadeDistractors = false;
                    result.FeedbackMessageKey = "feedback.wrong_1";
                }
                else if (_wrongStreakOnCurrent == 2)
                {
                    result.ActiveHintLevel = 1;
                    result.FadeDistractors = false;
                    result.FeedbackMessageKey = "feedback.hint_1";
                }
                else
                {
                    result.ActiveHintLevel = 2;
                    result.FadeDistractors = true;
                    result.FeedbackMessageKey = "feedback.hint_2";
                }

                if (result.ActiveHintLevel > _maxHintShownOnCurrent)
                {
                    _maxHintShownOnCurrent = result.ActiveHintLevel;
                }
            }

            return result;
        }

        private static string ResolveMasteryLocale(ChildProfile profile)
        {
            if (profile.LanguageMode == LanguageMode.EN_ONLY) return "en-US";
            if (profile.LanguageMode == LanguageMode.ID_ONLY) return "id-ID";
            return "BILINGUAL";
        }

        private static LetterItemDefinition FindItem(string skillId)
        {
            for (int i = 0; i < AlphaAETable.Length; i++)
            {
                if (string.Equals(AlphaAETable[i].SkillId, skillId, StringComparison.Ordinal)) return AlphaAETable[i];
            }
            throw new KeyNotFoundException("Unknown W01 skillId: " + skillId);
        }

        private LetterChallengePrompt BuildPrompt(
            LetterItemDefinition item,
            LetterChallengeType ctype,
            string uiLocale,
            LanguageMode mode,
            VoiceProfileId vo,
            string activeCharName)
        {
            bool useEnglishPrimary = (mode == LanguageMode.EN_ONLY) || (mode == LanguageMode.BILINGUAL && string.Equals(uiLocale, "en-US", StringComparison.Ordinal));
            string voFolder = (vo == VoiceProfileId.VOICE_HERO_BOY) ? "boy" : "girl";
            string lowerKey = item.Uppercase.ToLowerInvariant();
            string primaryLocale = useEnglishPrimary ? "en-US" : "id-ID";
            LocalizedSkillData locSkill = (_localization != null) ? _localization.GetSkill(primaryLocale, item.SkillId) : null;

            string primaryClip = string.Format("{0}/{1}/lf_alpha_{2}.ogg", primaryLocale, voFolder, lowerKey);
            if (locSkill != null)
            {
                string mappedClip = (vo == VoiceProfileId.VOICE_HERO_BOY) ? locSkill.BoyLetterClip : locSkill.GirlLetterClip;
                if (!string.IsNullOrEmpty(mappedClip)) primaryClip = mappedClip;
            }

            string biId = (locSkill != null && !string.IsNullOrEmpty(locSkill.BilingualIdWord)) ? locSkill.BilingualIdWord : item.BilingualId;
            string biEn = (locSkill != null && !string.IsNullOrEmpty(locSkill.BilingualEnWord)) ? locSkill.BilingualEnWord : item.BilingualEn;
            string phonetic = (locSkill != null && !string.IsNullOrEmpty(locSkill.PhoneticSound)) ? locSkill.PhoneticSound : "/" + lowerKey + "/";
            string secondaryClip = string.Empty;
            string bridgeText = string.Empty;

            if (mode == LanguageMode.BILINGUAL)
            {
                string slug = biEn.ToLowerInvariant();
                secondaryClip = string.Format("en-US/{0}/vocab_{1}.ogg", voFolder, slug);
                bridgeText = string.Format("{0} / {1}", biId, biEn);
            }

            string anchor = (locSkill != null && !string.IsNullOrEmpty(locSkill.AnchorWord))
                ? locSkill.AnchorWord
                : (useEnglishPrimary ? item.AnchorEn : item.AnchorId);

            string promptKey;
            string expected;
            string[] choices;

            if (ctype == LetterChallengeType.UpperLowerMatch)
            {
                promptKey = "w01.prompt.upper_lower";
                expected = item.Lowercase;
                choices = new string[] { item.Lowercase, item.Distractors[0].ToLowerInvariant(), item.Distractors[1].ToLowerInvariant() };
            }
            else if (ctype == LetterChallengeType.PhonicsSoundMatch)
            {
                promptKey = "w01.prompt.phonics_sound";
                expected = item.Uppercase;
                choices = new string[] { item.Uppercase, item.Distractors[0], item.Distractors[1] };
            }
            else
            {
                promptKey = "w01.prompt.letter_object";
                expected = anchor;
                string d1Word = ResolveAnchorWord("LF.ALPHA." + item.Distractors[0], primaryLocale, useEnglishPrimary);
                string d2Word = ResolveAnchorWord("LF.ALPHA." + item.Distractors[1], primaryLocale, useEnglishPrimary);
                choices = new string[] { anchor, d1Word, d2Word };
            }

            ShuffleDeterministic(choices, item.Uppercase, (int)ctype);

            string subtitle = promptKey;
            if (_localization != null)
            {
                Dictionary<string, string> tokens = new Dictionary<string, string>(StringComparer.Ordinal);
                tokens["letter"] = item.Uppercase;
                tokens["anchor_word"] = anchor;
                tokens["active_char_name"] = activeCharName ?? string.Empty;
                subtitle = _localization.Format(primaryLocale, promptKey, tokens);
            }

            return new LetterChallengePrompt
            {
                SkillId = item.SkillId,
                ChallengeType = ctype,
                PrimaryLocale = primaryLocale,
                PromptKey = promptKey,
                PromptLetter = item.Uppercase,
                PromptAnchorWord = anchor,
                PhoneticSound = phonetic,
                PromptSubtitle = subtitle,
                BilingualIndonesianWord = biId,
                BilingualEnglishWord = biEn,
                StructuredEnglishBridge = bridgeText,
                PrimaryVoClipKey = primaryClip,
                SecondaryEnglishVoClipKey = secondaryClip,
                Choices = choices,
                ExpectedAnswer = expected
            };
        }

        private string ResolveAnchorWord(string skillId, string primaryLocale, bool useEnglishPrimary)
        {
            if (_localization != null)
            {
                LocalizedSkillData skill = _localization.GetSkill(primaryLocale, skillId);
                if (skill != null && !string.IsNullOrEmpty(skill.AnchorWord)) return skill.AnchorWord;
            }
            LetterItemDefinition def = FindItem(skillId);
            return useEnglishPrimary ? def.AnchorEn : def.AnchorId;
        }

        private static void ShuffleDeterministic(string[] items, string letter, int salt)
        {
            if (items == null || items.Length < 2) return;
            int seed = ((letter != null && letter.Length > 0) ? (int)letter[0] : 65) + (salt * 7);
            for (int i = items.Length - 1; i > 0; i--)
            {
                int j = Math.Abs(seed + i * 13) % (i + 1);
                string tmp = items[i];
                items[i] = items[j];
                items[j] = tmp;
            }
        }
    }
}
