namespace MistakeVault.Models.Entities;

// TODO [SUPABASE]: EDIT THIS FILE — Map to Supabase "courses" table; change UserId to Guid if using Supabase Auth.
public class Course
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string Name { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    public User? User { get; set; }
    public ICollection<Topic> Topics { get; set; } = [];
    public ICollection<Mistake> Mistakes { get; set; } = [];
}