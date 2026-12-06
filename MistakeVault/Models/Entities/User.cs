namespace MistakeVault.Models.Entities;

// TODO [SUPABASE]: EDIT THIS FILE — Map to your Supabase "profiles" / "users" table (e.g. PostgREST attributes or EF Core).
// If using Supabase Auth (auth.users), change Id from int to Guid and remove PasswordHash.
public class User
{
    public int Id { get; set; } // Change to Guid if using Supabase Auth (auth.users)
    public string Username { get; set; } = string.Empty;
    public string Nickname { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string AcademicLevel { get; set; } = string.Empty;
    public string? ProfileImageUrl { get; set; } // TODO [SUPABASE]: Store Supabase Storage public/signed URL instead of local wwwroot/images/profiles path.
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    public ICollection<Course> Courses { get; set; } = [];
    public ICollection<Mistake> Mistakes { get; set; } = [];
}