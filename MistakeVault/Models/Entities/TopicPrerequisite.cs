using System.Text.Json.Serialization;
using Supabase.Postgrest.Attributes;
using Supabase.Postgrest.Models;

namespace MistakeVault.Models.Entities;

/// <summary>Join entity representing a directional prerequisite edge in the Concept Map.</summary>
[Table("topic_prerequisites")]
public class TopicPrerequisite : BaseModel
{
    [PrimaryKey("topic_id", true)]
    public int TopicId { get; set; }

    [PrimaryKey("prerequisite_topic_id", true)]
    public int PrerequisiteTopicId { get; set; }

    [Column("deleted_at")]
    public DateTime? DeletedAt { get; set; }

    // Navigation properties (ignored by PostgREST)
    [JsonIgnore] public Topic? Topic { get; set; }
    [JsonIgnore] public Topic? PrerequisiteTopic { get; set; }
}