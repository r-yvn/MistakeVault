namespace MistakeVault.Models.Entities;

/// <summary>Join entity representing a directional prerequisite edge in the Concept Map.</summary>
// TODO [SUPABASE]: EDIT THIS FILE — Map to Supabase "topic_prerequisites" join table with composite key (TopicId, PrerequisiteTopicId).
public class TopicPrerequisite
{
    public int TopicId { get; set; }
    public Topic? Topic { get; set; }

    public int PrerequisiteTopicId { get; set; }
    public Topic? PrerequisiteTopic { get; set; }
}