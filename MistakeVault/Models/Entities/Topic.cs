namespace MistakeVault.Models.Entities;

///A topic in a course.
// TODO [SUPABASE]: EDIT THIS FILE — Map to Supabase "topics" table; change UserId to Guid if using Supabase Auth.
public class Topic
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public int CourseId { get; set; }
    public string Name { get; set; } = string.Empty;

    // Navigation properties
    public Course? Course { get; set; }
    public ICollection<Mistake> Mistakes { get; set; } = [];

    /// <summary>Topics that this topic requires as prerequisites.</summary>
    public ICollection<TopicPrerequisite> Prerequisites { get; set; } = [];

    /// <summary>Topics that depend on this topic as a prerequisite.</summary>
    public ICollection<TopicPrerequisite> DependentTopics { get; set; } = [];
}