using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using OpenBoard_Win.Design;
using Windows.UI;

namespace OpenBoard_Win;

public sealed class SidebarProjectRow
{
    public SidebarProjectRow(
        string id,
        string key,
        string name,
        string icon,
        Brush dotBrush,
        bool isActive,
        bool darkSidebar)
    {
        Id = id;
        Key = key;
        Name = name;
        Icon = string.IsNullOrEmpty(icon) ? string.Empty : ProjectGlyph.Text(icon);
        DotBrush = dotBrush;
        IsActive = isActive;
        RowBackground = new SolidColorBrush(isActive
            ? ObTheme.SidebarTintFill(darkSidebar, selected: true)
            : ObTheme.SidebarTintFill(darkSidebar, selected: false));
        RowBorder = new SolidColorBrush(isActive
            ? ObTheme.SidebarTintStroke(darkSidebar)
            : Color.FromArgb(darkSidebar ? (byte)40 : (byte)60, 255, 255, 255));
        NameOpacity = isActive ? 1.0 : 0.88;
    }

    public string Id { get; }
    public string Key { get; }
    public string Name { get; }
    public string Icon { get; }
    public Brush DotBrush { get; }
    public bool IsActive { get; }
    public Brush RowBackground { get; }
    public Brush RowBorder { get; }
    public double NameOpacity { get; }
    public bool ShowsEmojiIcon => !string.IsNullOrEmpty(Icon);
    public Visibility EmojiVisibility => ShowsEmojiIcon ? Visibility.Visible : Visibility.Collapsed;
    public Visibility DotVisibility => ShowsEmojiIcon ? Visibility.Collapsed : Visibility.Visible;
}
