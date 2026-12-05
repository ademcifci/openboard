using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using OpenBoard_Win.Design;

namespace OpenBoard_Win;

public sealed class IconPickerDialog : ContentDialog
{
    public string? PickedIcon { get; private set; }

    private static readonly string[] Icons =
    [
        "📁", "🚀", "🎯", "💡", "🛠", "📱", "🌐", "✨", "📊", "🧪",
        "📝", "🎨", "🏠", "⭐", "🔥", "📦", "🧭", "💼", "🎮", "📌",
    ];

    public IconPickerDialog()
    {
        Title = "Pick an icon";
        CloseButtonText = "Cancel";

        var grid = new GridView { SelectionMode = ListViewSelectionMode.Single };
        foreach (var icon in Icons)
        {
            grid.Items.Add(icon);
        }

        grid.ItemClick += (_, args) =>
        {
            if (args.ClickedItem is string picked)
            {
                PickedIcon = picked;
                Hide();
            }
        };

        var clear = new Button
        {
            Content = "Clear icon",
            HorizontalAlignment = HorizontalAlignment.Left,
            Style = (Style)Application.Current.Resources["BoardToolbarButtonStyle"],
        };
        clear.Click += (_, _) =>
        {
            PickedIcon = string.Empty;
            Hide();
        };

        var body = new StackPanel
        {
            Spacing = 10,
            Children =
            {
                DialogChrome.Hint("Optional emoji shown for this space."),
                grid,
                clear,
            },
        };

        Content = DialogChrome.Panel(body);
    }
}