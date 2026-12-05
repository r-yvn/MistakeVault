// VaultSnapshot.cs
using MistakeVault.Models.Entities;

namespace MistakeVault.Services;

/// <summary>Everything loaded for one screen. Pure analytics run on this (see Analytics).</summary>
public class VaultSnapshot
{
    public User User { get; init; } = default!;
    public IReadOnlyList<Course> Courses { get; init; } = [];
    public IReadOnlyList<Topic> Topics { get; init; } = [];
    public IReadOnlyList<Mistake> Mistakes { get; init; } = [];
    public IReadOnlyList<ReviewLog> Logs { get; init; } = [];

    private Dictionary<int, Topic>? _topicById;
    public IReadOnlyDictionary<int, Topic> TopicById => _topicById ??= Topics.ToDictionary(t => t.Id);

    private Dictionary<int, Course>? _courseById;
    public IReadOnlyDictionary<int, Course> CourseById => _courseById ??= Courses.ToDictionary(c => c.Id);

    public string TopicName(int id) => TopicById.TryGetValue(id, out var t) ? t.Name : "Unknown Topic";
    public string CourseName(int id) => CourseById.TryGetValue(id, out var c) ? c.Name : "Unknown Course";
}