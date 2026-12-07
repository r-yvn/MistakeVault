using System.Text.Json.Serialization;
using Supabase.Postgrest.Attributes;
using Supabase.Postgrest.Models;

namespace MistakeVault.Models.Entities;

[Table("review_logs")]
public class ReviewLog : BaseModel
{
    [PrimaryKey("id", false)]
    public int Id { get; set; }

    [Column("user_id")]
    public int UserId { get; set; }

    [Column("mistake_id")]
    public int MistakeId { get; set; }

    [Column("reviewed_at")]
    public DateTime ReviewedAt { get; set; } = DateTime.UtcNow;

    [Column("correct")]
    public bool Correct { get; set; }

    [Column("stage_after")]
    public int StageAfter { get; set; }

    [Column("deleted_at")]
    public DateTime? DeletedAt { get; set; }

    // Navigation properties (ignored by PostgREST)
    [JsonIgnore] public Mistake? Mistake { get; set; }
}