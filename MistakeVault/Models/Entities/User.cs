namespace MistakeVault.Models.Entities;

public class User
{
    public int Id { get; set; } // Change to Guid if using Supabase Auth (auth.users)
    public string Username { get; set; } = string.Empty;
    public string Nickname { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string AcademicLevel { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    public ICollection<Course> Courses { get; set; } = [];
    public ICollection<Mistake> Mistakes { get; set; } = [];
}