using System.Text.Json.Serialization;

namespace OpenBoard.Core;

public sealed class UpdateProjectThemeRequest
{
    [JsonPropertyName("project_id")]
    public string ProjectId { get; set; } = string.Empty;

    [JsonPropertyName("theme_colors")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<string>? ThemeColors { get; set; }

    [JsonPropertyName("theme_intensity")]
    public long? ThemeIntensity { get; set; }

    [JsonPropertyName("theme_grain")]
    public long? ThemeGrain { get; set; }

    [JsonPropertyName("theme_mode")]
    public string? ThemeMode { get; set; }

    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonPropertyName("key")]
    public string? Key { get; set; }

    [JsonPropertyName("icon")]
    public string? Icon { get; set; }

    [JsonPropertyName("notes")]
    public string? Notes { get; set; }
}
