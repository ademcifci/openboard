using System.Text.Json.Serialization;

namespace OpenBoard.Core;

public sealed class ProjectContext
{
    [JsonPropertyName("labels")]
    public List<LabelSummary> Labels { get; set; } = [];

    [JsonPropertyName("modules")]
    public List<ModuleSummary> Modules { get; set; } = [];
}

public sealed class LabelSummary
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("color")]
    public string Color { get; set; } = string.Empty;
}

public sealed class TaskChangeEntry
{
    [JsonPropertyName("at")]
    public long At { get; set; }

    [JsonPropertyName("field")]
    public string Field { get; set; } = string.Empty;

    [JsonPropertyName("old_value")]
    public string OldValue { get; set; } = string.Empty;

    [JsonPropertyName("new_value")]
    public string NewValue { get; set; } = string.Empty;
}