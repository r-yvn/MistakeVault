using System.Text.Json.Serialization;
using MistakeVault.Models.Enums;
using MistakeVault.Services;
using Supabase.Postgrest.Attributes;
using Supabase.Postgrest.Models;

namespace MistakeVault.Models.Entities;

[Table("mistakes")]
public class Mistake : BaseModel
{
    [PrimaryKey("id", false)]
    public int Id { get; set; }

    [Column("user_id")]
    public int UserId { get; set; }

    [Column("course_id")]
    public int CourseId { get; set; }

    [Column("topic_id")]
    public int TopicId { get; set; }

    [Column("error_type")]
    public ErrorType ErrorType { get; set; }

    [Column("source")]
    public MistakeSource? Source { get; set; }

    [Column("question_text")]
    public string QuestionText { get; set; } = string.Empty;

    [Column("correct_answer")]
    public string CorrectAnswer { get; set; } = string.Empty;

    [Column("note")]
    public string? Note { get; set; }

    [Column("photo_url")]
    public string? PhotoUrl { get; set; }

    [Column("created_at")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Spaced-repetition state
    [Column("stage")]
    public int Stage { get; set; }

    [Column("interval_days")]
    public int IntervalDays { get; set; } = 1;

    [Column("next_review_date")]
    public DateOnly? NextReviewDate { get; set; }

    [Column("review_count")]
    public int ReviewCount { get; set; }

    [Column("failed_review_count")]
    public int FailedReviewCount { get; set; }

    [Column("last_reviewed_at")]
    public DateTime? LastReviewedAt { get; set; }

    [Column("last_review_correct")]
    public bool? LastReviewCorrect { get; set; }

    [Column("mastered_at")]
    public DateTime? MasteredAt { get; set; }

    [Column("deleted_at")]
    public DateTime? DeletedAt { get; set; }

    // Computed UI helpers (ignored by PostgREST)
    [JsonIgnore] public bool IsMastered => Stage >= SpacedRepetition.MasteredStage;
    [JsonIgnore] public string StatusText => IsMastered ? "Mastered" : $"Step {Stage + 1} of {SpacedRepetition.MasteredStage}";

    // Navigation properties (ignored by PostgREST)
    [JsonIgnore] public Course? Course { get; set; }
    [JsonIgnore] public Topic? Topic { get; set; }
    [JsonIgnore] public ICollection<ReviewLog> ReviewLogs { get; set; } = [];
}