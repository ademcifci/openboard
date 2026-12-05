using Microsoft.UI.Xaml.Controls;
using OpenBoard_Win.Design;

namespace OpenBoard_Win;

public sealed class AppSettingsDialog : ContentDialog
{
    public AppSettingsDialog(string storePath)
    {
        Title = "Settings";
        CloseButtonText = "Close";
        var frameToggle = new ToggleSwitch
        {
            Header = "Page frame",
            IsOn = AppPreferences.ShowsPageFrame,
        };
        var insetSlider = new Slider
        {
            Header = "Page inset",
            Minimum = 0,
            Maximum = 24,
            StepFrequency = 2,
            Value = AppPreferences.PageFrameInset,
            IsEnabled = frameToggle.IsOn,
        };
        frameToggle.Toggled += (_, _) => insetSlider.IsEnabled = frameToggle.IsOn == true;

        var launchBox = new ComboBox { Header = "Open on launch" };
        DialogChrome.StyleCombo(launchBox);
        launchBox.Items.Add(new ComboBoxItem { Content = "Last viewed project", Tag = AppPreferences.LaunchLastProject });
        launchBox.Items.Add(new ComboBoxItem { Content = "Home", Tag = AppPreferences.LaunchHome });
        SelectTag(launchBox, AppPreferences.LaunchPage);

        var defaultLayout = new ComboBox { Header = "Default board layout" };
        DialogChrome.StyleCombo(defaultLayout);
        defaultLayout.Items.Add(new ComboBoxItem { Content = "Board (Kanban)", Tag = "kanban" });
        defaultLayout.Items.Add(new ComboBoxItem { Content = "List", Tag = "list" });
        SelectTag(defaultLayout, AppPreferences.DefaultBoardListView ? "list" : "kanban");

        var confirmDeletes = new ToggleSwitch
        {
            Header = "Confirm before deleting tasks",
            IsOn = AppPreferences.ConfirmDeletes,
        };
        var appearanceBox = WindowAppearance.BuildAppearanceCombo();
        appearanceBox.SelectionChanged += (_, _) =>
        {
            var choice = WindowAppearance.SelectedAppearance(appearanceBox);
            if (choice is null || WindowAppearance.EnvironmentOverrides)
            {
                return;
            }

            AppPreferences.AppAppearance = choice;
            WindowAppearance.ApplyFromPreferences();
        };

        Closing += (_, _) =>
        {
            AppPreferences.ShowsPageFrame = frameToggle.IsOn == true;
            AppPreferences.PageFrameInset = insetSlider.Value;
            AppPreferences.LaunchPage = SelectedTag(launchBox) ?? AppPreferences.LaunchLastProject;
            AppPreferences.DefaultBoardListView = SelectedTag(defaultLayout) == "list";
            AppPreferences.ConfirmDeletes = confirmDeletes.IsOn == true;
            var appearance = WindowAppearance.SelectedAppearance(appearanceBox);
            if (appearance is not null && !WindowAppearance.EnvironmentOverrides)
            {
                AppPreferences.AppAppearance = appearance;
            }

            WindowAppearance.ApplyFromPreferences(App.MainWindowInstance as MainWindow);
            if (App.MainWindowInstance is MainWindow shell)
            {
                shell.SyncPageFrameMenuLabel();
            }
        };

        var body = new StackPanel
        {
            Spacing = 12,
            Children =
            {
                DialogChrome.Section("Data"),
                DialogChrome.Mono(storePath),
                DialogChrome.Hint("Import supports merge or replace (File menu). Export is the full store JSON."),
                DialogChrome.Section("Launch"),
                DialogChrome.EnsureLabeled(launchBox),
                DialogChrome.EnsureLabeled(defaultLayout),
                DialogChrome.Section("Appearance"),
                DialogChrome.EnsureLabeled(appearanceBox),
                WindowAppearance.EnvironmentOverrides
                    ? DialogChrome.Hint("OPENBOARD_APP_THEME overrides window appearance for this session.")
                    : DialogChrome.Hint("Sidebar colors stay per project (Theme on the board)."),
                DialogChrome.EnsureLabeled(frameToggle),
                DialogChrome.EnsureLabeled(insetSlider),
                DialogChrome.Section("Safety"),
                DialogChrome.EnsureLabeled(confirmDeletes),
                DialogChrome.Section("Shortcuts"),
                DialogChrome.Mono(
                    "Ctrl+K  Search · Ctrl+P  Spaces · Ctrl+0  Home\n" +
                    "Ctrl+1–4  Tabs · Ctrl+Alt+1–9  Jump to project\n" +
                    "Ctrl+N  New task · Ctrl+Shift+N  New project\n" +
                    "Ctrl+Shift+I/E  Import / Export\n" +
                    "Ctrl+Alt+←/→  Previous / next project\n" +
                    "Ctrl+Alt+F  Toggle page frame · Ctrl+S  Sidebar\n" +
                    "Ctrl+J/K  Previous / next task on board\n" +
                    "Ctrl+Enter  Mark done · Ctrl+O  Open task editor"),
                DialogChrome.Hint("Board display (backlog column, done window, card fields) lives on the Board tab → Display."),
            },
        };

        Content = DialogChrome.Scroll(body);
    }

    private static void SelectTag(ComboBox box, string tag)
    {
        foreach (var item in box.Items)
        {
            if (item is ComboBoxItem combo && (combo.Tag as string) == tag)
            {
                box.SelectedItem = combo;
                return;
            }
        }
    }

    private static string? SelectedTag(ComboBox box) =>
        (box.SelectedItem as ComboBoxItem)?.Tag as string;
}