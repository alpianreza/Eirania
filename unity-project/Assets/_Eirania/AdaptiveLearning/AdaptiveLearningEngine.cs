using System;
using System.Collections.Generic;
using Eirania.Core;

namespace Eirania.Learning
{
    /// <summary>
    /// Deterministic Adaptive Learning Engine implementing 03_LDD_Learning_Design_Document.md Sec 5.
    /// Zero AI cloud dependency; 100% transparent to parents; switching language preserves all rows.
    /// </summary>
    public sealed class AdaptiveLearningEngine
    {
        public const double MasteredThreshold = 0.85;
        public const int RequiredNoHintStreak = 3;
        public const int RequiredDistinctDays = 2;

        private static readonly int[] LeitnerIntervalsDays = new int[] { 1, 3, 7, 14, 30 };

        public SkillMasteryRecord RecordAttempt(
            SkillMasteryRecord record,
            AgeTier childTier,
            bool isCorrect,
            int hintLevel,
            DateTime attemptUtc)
        {
            if (record == null) throw new ArgumentNullException("record");

            DateTime day = attemptUtc.Date;
            bool isNewDistinctDay = !record.LastStreakDayUtc.HasValue || record.LastStreakDayUtc.Value.Date != day;

            if (isCorrect)
            {
                double delta;
                if (hintLevel > 0)
                {
                    delta = 0.10;
                    record.NoHintStreak = 0;
                }
                else
                {
                    delta = (childTier == AgeTier.TIER_C) ? 0.20 : 0.25;
                    record.NoHintStreak += 1;
                    if (isNewDistinctDay)
                    {
                        record.DistinctDaysMastered += 1;
                        record.LastStreakDayUtc = day;
                    }
                }

                record.MasteryScore = Math.Min(1.0, Math.Round(record.MasteryScore + delta, 4));

                if (record.MasteryScore >= MasteredThreshold
                    && record.NoHintStreak >= RequiredNoHintStreak
                    && record.DistinctDaysMastered >= RequiredDistinctDays)
                {
                    record.Status = MasteryStatus.MASTERED;
                    int nextBox = Math.Min(LeitnerIntervalsDays.Length - 1, record.LeitnerBox);
                    int days = LeitnerIntervalsDays[nextBox];
                    record.LeitnerBox = Math.Min(LeitnerIntervalsDays.Length, record.LeitnerBox + 1);
                    record.NextReviewUtc = day.AddDays(days);
                }
                else
                {
                    record.Status = (record.Status == MasteryStatus.UNSEEN)
                        ? MasteryStatus.INTRODUCED
                        : MasteryStatus.PRACTICING;
                }
            }
            else
            {
                // Internal adaptive mastery drop ONLY; child stars are NEVER deducted.
                record.MasteryScore = Math.Max(0.0, Math.Round(record.MasteryScore - 0.08, 4));
                record.NoHintStreak = 0;

                if (record.Status == MasteryStatus.MASTERED || record.Status == MasteryStatus.NEEDS_REVIEW)
                {
                    record.Status = MasteryStatus.NEEDS_REVIEW;
                    record.LeitnerBox = 0;
                    record.NextReviewUtc = day;
                }
                else
                {
                    record.Status = (record.Status == MasteryStatus.UNSEEN)
                        ? MasteryStatus.INTRODUCED
                        : MasteryStatus.PRACTICING;
                }
            }

            record.LastPracticedUtc = attemptUtc;
            return record;
        }

        public List<SkillNodeDefinition> SelectNextChallenges(
            AgeTier childTier,
            string worldId,
            IList<SkillNodeDefinition> allNodes,
            IDictionary<string, SkillMasteryRecord> masteryBySkillId,
            int count,
            DateTime todayUtc)
        {
            List<SkillNodeDefinition> dueReview = new List<SkillNodeDefinition>();
            List<SkillNodeDefinition> practicing = new List<SkillNodeDefinition>();
            List<SkillNodeDefinition> unseen = new List<SkillNodeDefinition>();
            List<SkillNodeDefinition> mastered = new List<SkillNodeDefinition>();

            for (int i = 0; i < allNodes.Count; i++)
            {
                SkillNodeDefinition node = allNodes[i];
                if (!string.Equals(node.WorldId, worldId, StringComparison.Ordinal)) continue;
                if (node.MinTier > childTier) continue;
                if (!ArePrerequisitesMet(node, masteryBySkillId)) continue;

                SkillMasteryRecord rec;
                masteryBySkillId.TryGetValue(node.SkillId, out rec);
                MasteryStatus st = (rec == null) ? MasteryStatus.UNSEEN : rec.Status;

                if (st == MasteryStatus.NEEDS_REVIEW || (rec != null && rec.NextReviewUtc.HasValue && rec.NextReviewUtc.Value.Date <= todayUtc.Date && st == MasteryStatus.MASTERED))
                {
                    dueReview.Add(node);
                }
                else if (st == MasteryStatus.INTRODUCED || st == MasteryStatus.PRACTICING)
                {
                    practicing.Add(node);
                }
                else if (st == MasteryStatus.UNSEEN)
                {
                    unseen.Add(node);
                }
                else if (st == MasteryStatus.MASTERED)
                {
                    mastered.Add(node);
                }
            }

            practicing.Sort(delegate(SkillNodeDefinition a, SkillNodeDefinition b)
            {
                double sa = masteryBySkillId.ContainsKey(a.SkillId) ? masteryBySkillId[a.SkillId].MasteryScore : 0.0;
                double sb = masteryBySkillId.ContainsKey(b.SkillId) ? masteryBySkillId[b.SkillId].MasteryScore : 0.0;
                return sa.CompareTo(sb);
            });

            List<SkillNodeDefinition> playlist = new List<SkillNodeDefinition>();
            AddUpTo(playlist, dueReview, 1);
            AddUpTo(playlist, practicing, 2);
            AddUpTo(playlist, unseen, 1);

            int idx = 0;
            while (playlist.Count < count && idx < mastered.Count)
            {
                AddIfMissing(playlist, mastered[idx]);
                idx++;
            }
            idx = 0;
            while (playlist.Count < count && idx < practicing.Count)
            {
                AddIfMissing(playlist, practicing[idx]);
                idx++;
            }
            idx = 0;
            while (playlist.Count < count && idx < unseen.Count)
            {
                AddIfMissing(playlist, unseen[idx]);
                idx++;
            }

            return playlist;
        }

        private static bool ArePrerequisitesMet(SkillNodeDefinition node, IDictionary<string, SkillMasteryRecord> masteryBySkillId)
        {
            if (node.Prerequisites == null || node.Prerequisites.Length == 0) return true;
            for (int i = 0; i < node.Prerequisites.Length; i++)
            {
                SkillMasteryRecord pre;
                if (!masteryBySkillId.TryGetValue(node.Prerequisites[i], out pre) || pre.MasteryScore < 0.50)
                {
                    return false;
                }
            }
            return true;
        }

        private static void AddUpTo(List<SkillNodeDefinition> target, List<SkillNodeDefinition> source, int maxAdd)
        {
            int added = 0;
            for (int i = 0; i < source.Count && added < maxAdd; i++)
            {
                if (AddIfMissing(target, source[i])) added++;
            }
        }

        private static bool AddIfMissing(List<SkillNodeDefinition> target, SkillNodeDefinition item)
        {
            for (int i = 0; i < target.Count; i++)
            {
                if (string.Equals(target[i].SkillId, item.SkillId, StringComparison.Ordinal)) return false;
            }
            target.Add(item);
            return true;
        }
    }
}
