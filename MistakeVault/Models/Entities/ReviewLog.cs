namespace MistakeVault.Models.Entities;

// TODO [SUPABASE]: EDIT THIS FILE — Map to Supabase "review_logs" table; change UserId to Guid if using Supabase Auth.
public class ReviewLog
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public int MistakeId { get; set; }
    public DateTime ReviewedAt { get; set; } = DateTime.UtcNow;
    public bool Correct { get; set; }
    public int StageAfter { get; set; }

    // Navigation properties
    public Mistake? Mistake { get; set; }
}