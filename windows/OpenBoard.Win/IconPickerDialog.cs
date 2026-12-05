using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using OpenBoard_Win.Design;

namespace OpenBoard_Win;

public sealed class IconPickerDialog : ContentDialog
{
    public string? PickedIcon { get; private set; }

    private static readonly (string Icon, string Name)[] Icons =
    [
        ("📁", "folder"), ("🚀", "rocket"), ("🎯", "target"), ("💡", "idea light bulb"),
        ("🛠", "tools"), ("📱", "phone"), ("🌐", "globe web"), ("✨", "sparkles"),
        ("📊", "chart"), ("🧪", "science"), ("📝", "notes"), ("🎨", "art"),
        ("🏠", "home"), ("⭐", "star"), ("🔥", "fire"), ("📦", "package"),
        ("🧭", "compass"), ("💼", "work"), ("🎮", "game"), ("📌", "pin"),
    ];

    public IconPickerDialog()
    {
        Title = "Pick an icon";
        CloseButtonText = "Cancel";
        Content = CreatePickerContent(icon => { PickedIcon = icon; Hide(); });
    }

    internal static UIElement CreatePickerContent(Action<string> pick)
    {
        var grid = new GridView { SelectionMode = ListViewSelectionMode.Single, IsItemClickEnabled = true, FontSize = 24 };
        var search = new TextBox { Header = "Search icons", PlaceholderText = "Search presets" };
        DialogChrome.StyleField(search);
        void FilterIcons()
        {
            var query = search.Text.Trim();
            grid.Items.Clear();
            foreach (var icon in Icons.Where(item => item.Name.Contains(query, StringComparison.OrdinalIgnoreCase)))
                grid.Items.Add(icon.Icon);
        }
        search.TextChanged += (_, _) => FilterIcons();
        FilterIcons();

        grid.ItemClick += (_, args) =>
        {
            if (args.ClickedItem is string picked)
            {
                pick(picked);
            }
        };

        var custom = new TextBox { Header = "Emoji", PlaceholderText = "Enter an emoji (Win + .)" };
        DialogChrome.StyleField(custom);
        var useCustom = new Button { Content = "Use emoji" };
        useCustom.Click += (_, _) =>
        {
            var value = custom.Text.Trim();
            if (value.Length == 0) return;
            pick(value);
        };

        var clear = new Button
        {
            Content = "Clear icon",
            HorizontalAlignment = HorizontalAlignment.Left,
            Style = (Style)Application.Current.Resources["BoardToolbarButtonStyle"],
        };
        clear.Click += (_, _) =>
        {
            pick(string.Empty);
        };

        var body = new StackPanel
        {
            Spacing = 10,
            Children =
            {
                DialogChrome.Hint("Choose an emoji, or use the Windows emoji picker for more."),
                DialogChrome.EnsureLabeled(search),
                grid,
                DialogChrome.EnsureLabeled(custom),
                useCustom,
                clear,
            },
        };

        return DialogChrome.Scroll(DialogChrome.Panel(body), 420);
    }
}
