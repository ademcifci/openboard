using Microsoft.UI.Xaml;

namespace OpenBoard_Win;

public sealed class HomeProjectTile
{
    public HomeProjectTile(string id, string key, string name, string summary, int donePercent, string? icon)
    {
        Id = id;
        Key = key;
        Name = name;
        Summary = summary;
        DonePercent = donePercent;
        Icon = string.IsNullOrEmpty(icon) ? string.Empty : ProjectGlyph.Text(icon);
    }

    public string Id { get; }
    public string Key { get; }
    public string Name { get; }
    public string Summary { get; }
    public int DonePercent { get; }
    public string Icon { get; }
    public string IconOrKey => string.IsNullOrEmpty(Icon) ? Key : Icon;
    public bool ShowsEmojiIcon => !string.IsNullOrEmpty(Icon);
    public Visibility IconVisibility => ShowsEmojiIcon ? Visibility.Visible : Visibility.Collapsed;
}
