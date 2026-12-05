namespace MistakeVault.Models.Entities;

/// <summary>Join entity representing a directional prerequisite edge in the Concept Map.</summary>
public class TopicPrerequisite
{
    public int TopicId { get; set; }
    public Topic? Topic { get; set; }

    public int PrerequisiteTopicId { get; set; }
    public Topic? PrerequisiteTopic { get; set; }
}