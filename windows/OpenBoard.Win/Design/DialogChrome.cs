using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
namespace OpenBoard_Win.Design;

internal static class DialogChrome
{
    internal const string SurfaceTag = "ob-dialog-surface";
    internal const string PanelTag = "ob-dialog-panel";

    private static ElementTheme Theme => ShellDialogs.DialogTheme;

    internal static void StyleField(TextBox box) => StyleField(box, Theme);

    internal static void StyleField(TextBox box, ElementTheme theme)
    {
        if (Application.Current.Resources.TryGetValue("OpenBoardFieldStyle", out var style))
        {
            box.Style = (Style)style;
        }

        box.Foreground = ObTheme.Brush(ObTheme.PageText(theme));
        box.PlaceholderForeground = ObTheme.Brush(ObTheme.MutedText(theme));
        box.Background = ObTheme.Brush(ObTheme.DialogFieldFill(theme));
        box.BorderBrush = ObTheme.Brush(ObTheme.Divider(theme));
    }

    internal static void StyleCombo(ComboBox box) => StyleCombo(box, Theme);

    internal static void StyleCombo(ComboBox box, ElementTheme theme)
    {
        if (Application.Current.Resources.TryGetValue("OpenBoardFieldComboStyle", out var style))
        {
            box.Style = (Style)style;
            box.HorizontalAlignment = HorizontalAlignment.Stretch;
        }

        box.Foreground = ObTheme.Brush(ObTheme.PageText(theme));
        box.Background = ObTheme.Brush(ObTheme.DialogFieldFill(theme));
        box.BorderBrush = ObTheme.Brush(ObTheme.Divider(theme));
    }

    /// <summary>Replaces WinUI Header (poor contrast on mixed themes) with an explicit label.</summary>
    internal static UIElement EnsureLabeled(UIElement element) => EnsureLabeled(element, Theme);

    internal static UIElement EnsureLabeled(UIElement element, ElementTheme theme)
    {
        if (element is TextBox textBox && textBox.Header is not null)
        {
            var label = textBox.Header.ToString() ?? string.Empty;
            textBox.Header = null;
            StyleField(textBox, theme);
            return new StackPanel { Spacing = 4, Children = { Section(label, theme), textBox } };
        }

        if (element is ComboBox comboBox && comboBox.Header is not null)
        {
            var label = comboBox.Header.ToString() ?? string.Empty;
            comboBox.Header = null;
            StyleCombo(comboBox, theme);
            return new StackPanel { Spacing = 4, Children = { Section(label, theme), comboBox } };
        }

        if (element is Slider slider && slider.Header is not null)
        {
            var label = slider.Header.ToString() ?? string.Empty;
            slider.Header = null;
            return new StackPanel { Spacing = 4, Children = { Section(label, theme), slider } };
        }

        if (element is ToggleSwitch toggle && toggle.Header is not null)
        {
            var label = toggle.Header.ToString() ?? string.Empty;
            toggle.Header = null;
            return new StackPanel { Spacing = 4, Children = { Section(label, theme), toggle } };
        }

        return element;
    }

    internal static void ApplyThemeToTree(DependencyObject? root, ElementTheme theme)
    {
        if (root is null)
        {
            return;
        }

        if (root is TextBlock textBlock)
        {
            if (textBlock.FontWeight == Microsoft.UI.Text.FontWeights.SemiBold && textBlock.FontSize >= 13)
            {
                textBlock.Foreground = ObTheme.Brush(ObTheme.PageText(theme));
            }
            else if (textBlock.FontFamily?.Source.Contains("Cascadia", StringComparison.OrdinalIgnoreCase) == true)
            {
                textBlock.Foreground = ObTheme.Brush(ObTheme.MutedText(theme));
            }
            else if (textBlock.FontSize <= 13)
            {
                textBlock.Foreground = ObTheme.Brush(ObTheme.MutedText(theme));
            }
        }
        else if (root is TextBox textBox)
        {
            StyleField(textBox, theme);
        }
        else if (root is ComboBox comboBox)
        {
            StyleCombo(comboBox, theme);
        }
        else if (root is Border border)
        {
            ApplyBorderTheme(border, theme);
        }
        else if (root is ScrollViewer scrollViewer)
        {
            scrollViewer.Background = Transparent;
            scrollViewer.HorizontalAlignment = HorizontalAlignment.Stretch;
            scrollViewer.HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;
        }
        else if (root is StackPanel stack)
        {
            stack.HorizontalAlignment = HorizontalAlignment.Stretch;
        }
        else if (root is CheckBox checkBox)
        {
            checkBox.Foreground = ObTheme.Brush(ObTheme.PageText(theme));
        }
        else if (root is ListView listView)
        {
            listView.BorderBrush = ObTheme.Brush(ObTheme.Divider(theme));
            listView.Background = ObTheme.Brush(ObTheme.DialogFieldFill(theme));
            listView.Foreground = ObTheme.Brush(ObTheme.PageText(theme));
        }

        var count = VisualTreeHelper.GetChildrenCount(root);
        for (var i = 0; i < count; i++)
        {
            ApplyThemeToTree(VisualTreeHelper.GetChild(root, i), theme);
        }
    }

    private static void ApplyBorderTheme(Border border, ElementTheme theme)
    {
        if (border.Tag as string == SurfaceTag)
        {
            border.Background = ObTheme.Brush(ObTheme.DialogSurface(theme));
            border.BorderThickness = new Thickness(0);
            return;
        }

        if (border.Tag as string == PanelTag)
        {
            border.Background = ObTheme.Brush(ObTheme.DialogSurface(theme));
            border.BorderBrush = ObTheme.Brush(ObTheme.Divider(theme));
        }
    }

    internal static TextBlock Section(string text) => Section(text, Theme);

    internal static TextBlock Section(string text, ElementTheme theme) =>
        new()
        {
            Text = text,
            FontSize = 13,
            FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
            Margin = new Thickness(0, 4, 0, 0),
            Foreground = ObTheme.Brush(ObTheme.PageText(theme)),
        };

    internal static TextBlock Hint(string text) => Hint(text, Theme);

    internal static TextBlock Hint(string text, ElementTheme theme) =>
        new()
        {
            Text = text,
            TextWrapping = TextWrapping.WrapWholeWords,
            FontSize = 12,
            Foreground = ObTheme.Brush(ObTheme.MutedText(theme)),
        };

    internal static TextBlock Mono(string text) => Mono(text, Theme);

    internal static TextBlock Mono(string text, ElementTheme theme) =>
        new()
        {
            Text = text,
            TextWrapping = TextWrapping.Wrap,
            FontFamily = new FontFamily("Cascadia Mono"),
            FontSize = 12,
            Foreground = ObTheme.Brush(ObTheme.MutedText(theme)),
        };

    internal static Border Panel(UIElement child) => Panel(child, Theme);

    internal static Border Panel(UIElement child, ElementTheme theme)
    {
        var border = new Border
        {
            Tag = PanelTag,
            Padding = new Thickness(12),
            CornerRadius = new CornerRadius(8),
            BorderThickness = new Thickness(1),
            HorizontalAlignment = HorizontalAlignment.Stretch,
            Child = child,
        };
        ApplyBorderTheme(border, theme);
        return border;
    }

    private static readonly SolidColorBrush Transparent = new(Microsoft.UI.Colors.Transparent);

    /// <summary>Standard dialog body: scrollable content on the shell surface (set in <see cref="WrapDialogBody"/>).</summary>
    internal static ScrollViewer Scroll(UIElement content, double maxHeight = 480) =>
        new()
        {
            MaxHeight = maxHeight,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            Content = content,
        };

    internal static Border WrapDialogBody(UIElement body, ElementTheme theme)
    {
        var border = new Border
        {
            Tag = SurfaceTag,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            Background = ObTheme.Brush(ObTheme.DialogSurface(theme)),
            Padding = new Thickness(4, 0, 4, 0),
            Child = body,
        };
        ApplyBorderTheme(border, theme);
        return border;
    }

    internal static ContentDialog Confirm(
        string title,
        string message,
        string primaryButton,
        bool destructive = false)
    {
        var dialog = new ContentDialog
        {
            Title = title,
            PrimaryButtonText = primaryButton,
            CloseButtonText = "Cancel",
            DefaultButton = destructive ? ContentDialogButton.Close : ContentDialogButton.Primary,
            Content = Hint(message),
        };
        return dialog;
    }

    internal static ContentDialog Alert(string title, string message) =>
        new()
        {
            Title = title,
            Content = Hint(message),
            CloseButtonText = "OK",
        };

    /// <summary>Template chrome only — never walk the content tree (that blanked modals).</summary>
    internal static void PaintContentDialogShell(ContentDialog dialog, ElementTheme theme)
    {
        var surface = ObTheme.Brush(ObTheme.DialogSurface(theme));
        dialog.Background = surface;
    }
}