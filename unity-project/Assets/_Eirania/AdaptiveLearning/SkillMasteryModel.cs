using System;
using Eirania.Core;

namespace Eirania.Learning
{
    public enum MasteryStatus
    {
        UNSEEN = 0,
        INTRODUCED = 1,
        PRACTICING = 2,
        MASTERED = 3,
        NEEDS_REVIEW = 4
    }

    public sealed class SkillNodeDefinition
    {
        public string SkillId { get; set; }
        public string WorldId { get; set; }
        public AgeTier MinTier { get; set; }
        public string[] Prerequisites { get; set; }

        public SkillNodeDefinition()
        {
            SkillId = string.Empty;
            WorldId = string.Empty;
            MinTier = AgeTier.TIER_A;
            Prerequisites = new string[0];
        }

        public SkillNodeDefinition(string skillId, string worldId, AgeTier minTier, params string[] prerequisites)
        {
            SkillId = skillId;
            WorldId = worldId;
            MinTier = minTier;
            Prerequisites = prerequisites ?? new string[0];
        }
    }

    public sealed class SkillMasteryRecord
    {
        public string ChildId { get; set; }
        public string SkillId { get; set; }
        public string Locale { get; set; }
        public double MasteryScore { get; set; }
        public MasteryStatus Status { get; set; }
        public int NoHintStreak { get; set; }
        public int DistinctDaysMastered { get; set; }
        public int LeitnerBox { get; set; }
        public DateTime? LastPracticedUtc { get; set; }
        public DateTime? LastStreakDayUtc { get; set; }
        public DateTime? NextReviewUtc { get; set; }

        public SkillMasteryRecord()
        {
            ChildId = string.Empty;
            SkillId = string.Empty;
            Locale = "id-ID";
            MasteryScore = 0.0;
            Status = MasteryStatus.UNSEEN;
            NoHintStreak = 0;
            DistinctDaysMastered = 0;
            LeitnerBox = 0;
        }
    }
}
