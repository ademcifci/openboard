using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using OpenBoard_Win.Design;
using Windows.UI.ViewManagement;

namespace OpenBoard_Win;

internal static class WindowAppearance
{
    public const string System = "system";
    public const string Light = "light";
    public const string Dark = "dark";

    public static bool EnvironmentOverrides
    {
        get
        {
            var theme = Environment.GetEnvironmentVariable("OPENBOARD_APP_THEME");
            return string.Equals(theme, "dark", StringComparison.OrdinalIgnoreCase)
                || string.Equals(theme, "light", StringComparison.OrdinalIgnoreCase);
        }
    }

    public static void ApplyFromPreferences(MainWindow? shell = null)
    {
        shell ??= App.MainWindowInstance as MainWindow;
        var pref = EnvironmentOverrides
            ? CurrentFromApplication()
            : AppPreferences.AppAppearance;

        var elementTheme = pref switch
        {
            Light => ElementTheme.Light,
            Dark => ElementTheme.Dark,
            _ => ElementTheme.Default,
        };

        shell?.ApplyWindowAppearance(elementTheme);
    }

    internal static bool SystemIsDark()
    {
        try
        {
            var settings = new UISettings();
            var bg = settings.GetColorValue(UIColorType.Background);
            return bg.R + bg.G + bg.B < 384;
        }
        catch
        {
            return Application.Current.RequestedTheme == ApplicationTheme.Dark;
        }
    }

    internal static ComboBox BuildAppearanceCombo()
    {
        var box = new ComboBox { Header = "Window appearance" };
        DialogChrome.StyleCombo(box);
        box.Items.Add(new ComboBoxItem { Content = "Match system", Tag = System });
        box.Items.Add(new ComboBoxItem { Content = "Light", Tag = Light });
        box.Items.Add(new ComboBoxItem { Content = "Dark", Tag = Dark });
        SelectAppearance(box, EnvironmentOverrides ? CurrentFromApplication() : AppPreferences.AppAppearance);
        if (EnvironmentOverrides)
        {
            box.IsEnabled = false;
            box.Items.Clear();
            box.Items.Add(new ComboBoxItem
            {
                Content = "Controlled by OPENBOARD_APP_THEME",
                Tag = CurrentFromApplication(),
            });
            box.SelectedIndex = 0;
        }

        return box;
    }

    internal static void SelectAppearance(ComboBox box, string tag)
    {
        foreach (var item in box.Items)
        {
            if (item is ComboBoxItem combo && string.Equals(combo.Tag as string, tag, StringComparison.Ordinal))
            {
                box.SelectedItem = combo;
                return;
            }
        }
    }

    internal static string? SelectedAppearance(ComboBox box) =>
        (box.SelectedItem as ComboBoxItem)?.Tag as string;

    private static string CurrentFromApplication() =>
        Application.Current.RequestedTheme == ApplicationTheme.Dark ? Dark : Light;
}