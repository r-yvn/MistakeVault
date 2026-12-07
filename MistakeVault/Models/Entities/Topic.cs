using Supabase.Postgrest.Attributes;
using Supabase.Postgrest.Models;

namespace MistakeVault.Models.Entities;

/// <summary>A topic in a course.</summary>
[Table("topics")]
public class Topic : BaseModel
{
    [PrimaryKey("id", false)]
    public int Id { get; set; }

    [Column("user_id")]
    public int UserId { get; set; }

    [Column("course_id")]
    public int CourseId { get; set; }

    [Column("name")]
    public string Name { get; set; } = string.Empty;

    [Column("deleted_at")]
    public DateTime? DeletedAt { get; set; }

    // Navigation properties (ignored by PostgREST)
    public Course? Course { get; set; }

    public ICollection<Mistake> Mistakes { get; set; } = [];

    /// <summary>Topics that this topic requires as prerequisites.</summary>
    public ICollection<TopicPrerequisite> Prerequisites { get; set; } = [];

    /// <summary>Topics that depend on this topic as a prerequisite.</summary>
    public ICollection<TopicPrerequisite> DependentTopics { get; set; } = [];
}
