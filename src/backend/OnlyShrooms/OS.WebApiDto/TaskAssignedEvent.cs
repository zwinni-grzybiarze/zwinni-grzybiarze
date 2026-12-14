using System.Text.Json.Serialization;

namespace OS.WebApiDto;

public sealed class TaskAssignedEvent
{
    [JsonPropertyName("zadanieId")]
    public int ZadanieId { get; init; }

    [JsonPropertyName("assignedToId")]
    public int AssignedToId { get; init; }
}
