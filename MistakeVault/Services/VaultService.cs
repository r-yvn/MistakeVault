using MistakeVault.Models.Entities;
using MistakeVault.Models.Extensions;

namespace MistakeVault.Services;

/// <summary>Everything loaded for one screen. Pure analytics run on this (see Analytics).</summary>
public class VaultSnapshot
{
    public User User { get; init; } = default!;
    public IReadOnlyList<Course> Courses { get; init; } = [];
    public IReadOnlyList<Topic> Topics { get; init; } = [];
    public IReadOnlyList<Mistake> Mistakes { get; init; } = [];
    public IReadOnlyList<ReviewLog> Logs { get; init; } = [];

    private Dictionary<int, Topic>? _byId;
    public IReadOnlyDictionary<int, Topic> TopicById => _byId ??= Topics.ToDictionary(t => t.Id);

    public string TopicName(int id) => TopicById.TryGetValue(id, out var t) ? t.Name : "Unknown topic";
    public string CourseName(int id) => Courses.FirstOrDefault(c => c.Id == id)?.Name ?? "Unknown course";
}

/// <summary>
/// The "helper" in the notebook-and-helper picture: reads the repository for the signed-in student and applies the rules.
/// </summary>
public class VaultService(IVaultRepository repo, AuthState auth)
{
    /// <summary>Raised after courses, topics, links or mistakes change, so open screens can refresh.</summary>
    public event Action? Changed;

    private int Uid => auth.User?.Id ?? 0;
    private void Notify() => Changed?.Invoke();

    public async Task<VaultSnapshot> GetSnapshotAsync() => new()
    {
        User = auth.User!,
        Courses = await repo.GetCoursesAsync(Uid),
        Topics = await repo.GetTopicsAsync(Uid),
        Mistakes = await repo.GetMistakesAsync(Uid),
        Logs = await repo.GetReviewLogsAsync(Uid),
    };

    // ---- Courses & topics ----------------------------------------------------
    public async Task<Course> AddCourseAsync(string name)
    {
        name = name.Trim();
        var existing = (await repo.GetCoursesAsync(Uid))
            .FirstOrDefault(c => string.Equals(c.Name, name, StringComparison.OrdinalIgnoreCase));
        if (existing is not null) return existing;

        var course = await repo.AddCourseAsync(new Course { UserId = Uid, Name = name });
        Notify();
        return course;
    }

    public async Task DeleteCourseAsync(int courseId)
    {
        await repo.DeleteCourseAsync(Uid, courseId);
        Notify();
    }

    public async Task<Topic> AddTopicAsync(int courseId, string name)
    {
        name = name.Trim();
        var existing = (await repo.GetTopicsAsync(Uid))
            .FirstOrDefault(t => t.CourseId == courseId && string.Equals(t.Name, name, StringComparison.OrdinalIgnoreCase));
        if (existing is not null) return existing;

        var topic = await repo.AddTopicAsync(new Topic { UserId = Uid, CourseId = courseId, Name = name });
        Notify();
        return topic;
    }

    public async Task DeleteTopicAsync(int topicId)
    {
        await repo.DeleteTopicAsync(Uid, topicId);
        Notify();
    }

    /// <summary>"topicId requires prerequisiteId". Returns an error message, or null on success.</summary>
    public async Task<string?> AddPrerequisiteAsync(int topicId, int prerequisiteId)
    {
        var topicList = await repo.GetTopicsAsync(Uid);
        var topics = topicList.ToDictionary(t => t.Id);
        if (!topics.TryGetValue(topicId, out var topic) || !topics.TryGetValue(prerequisiteId, out var prereq))
            return "Choose both topics.";
        if (topicId == prerequisiteId) return "A topic cannot require itself.";
        if (topic.CourseId != prereq.CourseId) return "Both topics must be in the same course.";
        if (topic.Prerequisites.Any(p => p.PrerequisiteTopicId == prerequisiteId))
            return "That link already exists.";

        var snapshot = new VaultSnapshot { Topics = topicList };
        if (Analytics.Chain(prerequisiteId, snapshot).Contains(topicId))
            return $"That would create a loop: {prereq.Name} already depends on {topic.Name}.";

        topic.Prerequisites.Add(new TopicPrerequisite
        {
            TopicId = topic.Id,
            PrerequisiteTopicId = prerequisiteId
        });
        await repo.UpdateTopicAsync(topic);
        Notify();
        return null;
    }

    public async Task RemovePrerequisiteAsync(int topicId, int prerequisiteId)
    {
        var topic = (await repo.GetTopicsAsync(Uid)).FirstOrDefault(t => t.Id == topicId);
        if (topic is null) return;

        var matchingEdges = topic.Prerequisites
            .Where(p => p.PrerequisiteTopicId == prerequisiteId)
            .ToList();
        foreach (var edge in matchingEdges)
            topic.Prerequisites.Remove(edge);

        await repo.UpdateTopicAsync(topic);
        Notify();
    }

    // ---- Mistakes ------------------------------------------------------------
    /// <summary>Saves a mistake and schedules its first review for tomorrow.</summary>
    public async Task<Mistake> AddMistakeAsync(Mistake m)
    {
        // brand new mistakes always start tomorrow on step 0
        m.UserId = Uid;
        m.CreatedAt = DateTime.UtcNow;
        SpacedRepetition.Initialize(m, Clock.Today);
        var saved = await repo.AddMistakeAsync(m);
        Notify();
        return saved;
    }

    public async Task UpdateMistakeAsync(Mistake m)
    {
        await repo.UpdateMistakeAsync(m);
        Notify();
    }

    /// <summary>Puts a mastered mistake back on the ladder, due tomorrow.</summary>
    public async Task ReopenAsync(Mistake m)
    {
        SpacedRepetition.Initialize(m, Clock.Today);
        await repo.UpdateMistakeAsync(m);
        Notify();
    }

    public async Task DeleteMistakeAsync(int id)
    {
        await repo.DeleteMistakeAsync(Uid, id);
        Notify();
    }

    /// <summary>
    /// Records a self-graded review. With advance = false (Exam Mode practice) a right answer is logged
    /// but does not move the card up the ladder; a wrong answer always resets it.
    /// </summary>
    public async Task SubmitReviewAsync(Mistake m, bool correct, bool advance = true)
    {
        // exam mode uses advance = false so getting it right logs practice without skipping review steps
        var now = DateTime.UtcNow;
        if (advance || !correct)
        {
            SpacedRepetition.Apply(m, correct, now);
        }
        else
        {
            m.ReviewCount++;
            m.LastReviewedAt = now;
            m.LastReviewCorrect = true;
        }

        await repo.UpdateMistakeAsync(m);
        await repo.AddReviewLogAsync(new ReviewLog
        {
            UserId = Uid, MistakeId = m.Id, ReviewedAt = now, Correct = correct, StageAfter = m.Stage
        });
    }
}