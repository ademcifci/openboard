using System.Text.Json.Serialization;

namespace OpenBoard.Core;

public sealed class PinSummary
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("project_id")]
    public string ProjectId { get; set; } = string.Empty;

    [JsonPropertyName("kind")]
    public string Kind { get; set; } = "task";

    [JsonPropertyName("item_id")]
    public string ItemId { get; set; } = string.Empty;

    [JsonPropertyName("sort_order")]
    public long SortOrder { get; set; }
}