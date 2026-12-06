using MistakeVault.Models.Enums;
using MistakeVault.Services;

namespace MistakeVault.Models.Entities;

// TODO [SUPABASE]: EDIT THIS FILE — Map to Supabase "mistakes" table; change UserId to Guid if using Supabase Auth.
public class Mistake
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public int CourseId { get; set; }
    public int TopicId { get; set; }
    public ErrorType ErrorType { get; set; }
    public MistakeSource? Source { get; set; }

    /// <summary>Front of the review card. Stored exactly as typed.</summary>
    public string QuestionText { get; set; } = string.Empty;

    /// <summary>Back of the review card. Stored exactly as typed.</summary>
    public string CorrectAnswer { get; set; } = string.Empty;

    public string? Note { get; set; }
    public string? PhotoUrl { get; set; } // Renamed from PhotoDataUrl for Supabase Storage compatibility
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Spaced-repetition state
    public int Stage { get; set; }                 // 0..3 = on the ladder, 4 = mastered
    public int IntervalDays { get; set; } = 1;
    public DateOnly? NextReviewDate { get; set; }  // null once mastered
    public int ReviewCount { get; set; }
    public int FailedReviewCount { get; set; }
    public DateTime? LastReviewedAt { get; set; }
    public bool? LastReviewCorrect { get; set; }
    public DateTime? MasteredAt { get; set; }

    // Computed UI helpers (ignore in DB mapping)
    public bool IsMastered => Stage >= SpacedRepetition.MasteredStage;
    public string StatusText => IsMastered ? "Mastered" : $"Step {Stage + 1} of {SpacedRepetition.MasteredStage}";

    // Navigation properties
    public Course? Course { get; set; }
    public Topic? Topic { get; set; }
    public ICollection<ReviewLog> ReviewLogs { get; set; } = [];
}