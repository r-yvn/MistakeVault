using MistakeVault.Models.Entities;
using MistakeVault.Models.Enums;
using MistakeVault.Models.Extensions;

namespace MistakeVault.Services;

public record MistakeFilter(int CourseId = 0, DateOnly? From = null, DateOnly? To = null);
public record Slice(string Label, int Count, double Percent, string Css = "");
public record TopicRisk(Topic Topic, double Mastery, double Risk, int OpenMistakes, int TotalMistakes, int FailedReviews, List<Topic> WeakPrereqs);
public record RootCause(Topic Topic, int ChainCount, List<Topic> Affected, bool HasOwnMistakes);
public record Improvement(string Name, double Before, double After)
{
    public double Delta => After - Before;
}

/// <summary>Plain counting, percentages and fixed formulas. No AI, no models.</summary>
public static class Analytics
{
    // ---------- Filtering & error patterns ----------
    public static List<Mistake> Apply(IEnumerable<Mistake> src, MistakeFilter f) =>
        src.Where(m =>
                (f.CourseId == 0 || m.CourseId == f.CourseId)
                && (f.From is null || DateOnly.FromDateTime(m.CreatedAt) >= f.From)
                && (f.To is null || DateOnly.FromDateTime(m.CreatedAt) <= f.To))
            .ToList();

    private static double Pct(int count, int total) => total == 0 ? 0 : Math.Round(100.0 * count / total);

    public static List<Slice> ByErrorType(IReadOnlyList<Mistake> ms) =>
        Enum.GetValues<ErrorType>()
            .Select(t =>
            {
                var c = ms.Count(m => m.ErrorType == t);
                return new Slice(t.Label(), c, Pct(c, ms.Count), t.Css());
            })
            .OrderByDescending(s => s.Count)
            .ToList();

    public static List<Slice> ByTopic(IReadOnlyList<Mistake> ms, VaultSnapshot s, int take = 6) =>
        ms.GroupBy(m => m.TopicId)
            .Select(g => new Slice(s.TopicName(g.Key), g.Count(), Pct(g.Count(), ms.Count)))
            .OrderByDescending(x => x.Count).Take(take).ToList();

    public static List<string> Insights(IReadOnlyList<Mistake> ms)
    {
        var list = new List<string>();
        if (ms.Count == 0) return list;

        var top = ByErrorType(ms)[0];
        list.Add($"{top.Percent}% of your errors are {top.Label}.");

        var exam = ms.Where(m => m.Source == MistakeSource.Exam).ToList();
        if (exam.Count >= 3)
        {
            var examShare = exam.Count(m => m.ErrorType == ErrorType.RanOutOfTime) / (double)exam.Count;
            var overall = ms.Count(m => m.ErrorType == ErrorType.RanOutOfTime) / (double)ms.Count;
            if (examShare >= overall + 0.15)
                list.Add($"Mistakes spike when you run out of time: {Math.Round(examShare * 100)}% of your exam mistakes are time-pressure errors, against {Math.Round(overall * 100)}% overall.");
        }

        var careless = ms.Count(m => m.ErrorType == ErrorType.Careless) / (double)ms.Count;
        if (careless >= 0.3)
            list.Add("Many errors are careless slips. A checking routine (re-read, plug the answer back in) is your cheapest win.");

        return list;
    }

    // ---------- Mastery & risk ----------
    /// <summary>0 = just logged, 1 = mastered. Each step up the review ladder is worth a quarter.</summary>
    public static double MistakeScore(Mistake m) => Math.Min(m.Stage, SpacedRepetition.MasteredStage) / (double)SpacedRepetition.MasteredStage;

    /// <summary>
    /// Topic mastery 0-100: 100 * (1 + sum of mistake scores) / (1 + number of mistakes).
    /// A topic with no mistakes is at 100; every unlearned mistake pulls it down.
    /// </summary>
    public static double TopicMastery(IEnumerable<Mistake> topicMistakes)
    {
        var l = topicMistakes.ToList();
        return 100.0 * (1 + l.Sum(MistakeScore)) / (1 + l.Count);
    }

    /// <summary>
    /// Risk score 0-100 per topic = (100 - mastery)
    ///   + 4 per failed review (max 20)
    ///   + 5 per shaky prerequisite (max 15). A prerequisite is shaky when it has mistakes and mastery under 60.
    /// </summary>
    public static List<TopicRisk> Rank(IEnumerable<int> topicIds, VaultSnapshot s)
    {
        var byTopic = s.Mistakes.ToLookup(m => m.TopicId);
        double MasteryOf(int id) => TopicMastery(byTopic[id]);

        return topicIds.Distinct().Where(s.TopicById.ContainsKey).Select(id =>
            {
                var t = s.TopicById[id];
                var ms = byTopic[id].ToList();
                var mastery = MasteryOf(id);
                var failed = ms.Sum(m => m.FailedReviewCount);
                var weak = Chain(id, s).Where(x => x != id)
                    .Where(x => byTopic[x].Any() && MasteryOf(x) < 60 && s.TopicById.ContainsKey(x))
                    .Select(x => s.TopicById[x]).ToList();
                var risk = Math.Min(100, (100 - mastery) + Math.Min(20, 4 * failed) + Math.Min(15, 5 * weak.Count));
                return new TopicRisk(t, mastery, risk, ms.Count(m => !m.IsMastered), ms.Count, failed, weak);
            })
            .OrderByDescending(r => r.Risk).ThenByDescending(r => r.OpenMistakes).ToList();
    }

    // ---------- Concept graph / root cause ----------
    private static IEnumerable<int> PrerequisiteIdsOf(int topicId, VaultSnapshot s) =>
        s.TopicById.TryGetValue(topicId, out var topic) && topic.Prerequisites is { Count: > 0 }
            ? topic.Prerequisites.Select(p => p.PrerequisiteTopicId)
            : [];

    /// <summary>The topic plus every prerequisite behind it (follows the student's links backward).</summary>
    public static HashSet<int> Chain(int topicId, VaultSnapshot s)
    {
        var seen = new HashSet<int>();
        var stack = new Stack<int>();
        stack.Push(topicId);
        while (stack.Count > 0)
        {
            var id = stack.Pop();
            if (!seen.Add(id)) continue;
            if (s.TopicById.ContainsKey(id))
                foreach (var p in PrerequisiteIdsOf(id, s)) stack.Push(p);
        }
        return seen;
    }

    /// <summary>0 for a topic with no prerequisites, otherwise 1 + the deepest prerequisite.</summary>
    public static int Depth(int id, VaultSnapshot s, HashSet<int>? visiting = null)
    {
        visiting ??= [];
        if (!s.TopicById.ContainsKey(id) || !visiting.Add(id)) return 0;
        var prereqs = PrerequisiteIdsOf(id, s).ToList();
        var d = prereqs.Count == 0 ? 0 : 1 + prereqs.Max(p => Depth(p, s, visiting));
        visiting.Remove(id);
        return d;
    }

    /// <summary>
    /// For each topic with an unresolved mistake, follow prerequisites backward to build its ancestor chain,
    /// then count how many chains pass through each topic. The highest count is the root cause
    /// (ties go to the more basic topic). A topic needs a count of at least 2 to be reported.
    /// </summary>
    public static List<RootCause> RootCauses(IEnumerable<Mistake> ms, VaultSnapshot s)
    {
        var topics = ms.Where(m => !m.IsMastered).Select(m => m.TopicId).Distinct()
            .Where(s.TopicById.ContainsKey).ToList();

        var counts = new Dictionary<int, int>();
        var affected = new Dictionary<int, List<Topic>>();

        foreach (var t in topics)
        {
            foreach (var id in Chain(t, s))
            {
                if (!s.TopicById.ContainsKey(id)) continue;
                counts[id] = counts.GetValueOrDefault(id) + 1;
                if (id == t) continue;
                if (!affected.TryGetValue(id, out var l)) affected[id] = l = [];
                l.Add(s.TopicById[t]);
            }
        }

        return counts.Where(kv => kv.Value >= 2 && s.TopicById.ContainsKey(kv.Key))
            .Select(kv => new RootCause(s.TopicById[kv.Key], kv.Value, affected.GetValueOrDefault(kv.Key) ?? [], topics.Contains(kv.Key)))
            .OrderByDescending(r => r.ChainCount)
            .ThenBy(r => Depth(r.Topic.Id, s))
            .ThenBy(r => r.Topic.Name)
            .ToList();
    }

    // ---------- Lifetime stats (Profile) ----------
    public static int Streak(IEnumerable<ReviewLog> logs, DateOnly today)
    {
        var days = logs.Select(l => DateOnly.FromDateTime(l.ReviewedAt)).ToHashSet();
        var d = days.Contains(today) ? today : today.AddDays(-1);
        var n = 0;
        while (days.Contains(d)) { n++; d = d.AddDays(-1); }
        return n;
    }

    public static int LongestStreak(IEnumerable<ReviewLog> logs)
    {
        var days = logs.Select(l => DateOnly.FromDateTime(l.ReviewedAt)).Distinct().OrderBy(d => d).ToList();
        int best = 0, cur = 0;
        DateOnly? prev = null;
        foreach (var d in days)
        {
            cur = prev is not null && d == prev.Value.AddDays(1) ? cur + 1 : 1;
            best = Math.Max(best, cur);
            prev = d;
        }
        return best;
    }

    /// <summary>
    /// Most improved = biggest rise in the share of "got it right" between the first half and the second half
    /// of the reviews, counting only groups with at least 4 reviews.
    /// </summary>
    private static Improvement? Best(IEnumerable<IGrouping<string, ReviewLog>> groups)
    {
        Improvement? best = null;
        foreach (var g in groups)
        {
            var l = g.OrderBy(x => x.ReviewedAt).ToList();
            if (l.Count < 4) continue;
            var half = l.Count / 2;
            var before = 100.0 * l.Take(half).Count(x => x.Correct) / half;
            var after = 100.0 * l.Skip(l.Count - half).Count(x => x.Correct) / half;
            var candidate = new Improvement(g.Key, Math.Round(before), Math.Round(after));
            if (candidate.Delta > 0 && (best is null || candidate.Delta > best.Delta)) best = candidate;
        }
        return best;
    }

    public static Improvement? MostImprovedTopic(VaultSnapshot s)
    {
        var byId = s.Mistakes.ToDictionary(m => m.Id);
        return Best(s.Logs.Where(l => byId.ContainsKey(l.MistakeId))
            .GroupBy(l => { var m = byId[l.MistakeId]; return $"{s.TopicName(m.TopicId)} ({s.CourseName(m.CourseId)})"; }));
    }

    public static Improvement? MostImprovedCourse(VaultSnapshot s)
    {
        var byId = s.Mistakes.ToDictionary(m => m.Id);
        return Best(s.Logs.Where(l => byId.ContainsKey(l.MistakeId))
            .GroupBy(l => s.CourseName(byId[l.MistakeId].CourseId)));
    }
}