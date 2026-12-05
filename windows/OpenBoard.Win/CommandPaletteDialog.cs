using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using OpenBoard.Core;
using OpenBoard_Win.Design;
using Windows.System;

namespace OpenBoard_Win;

public sealed class CommandPaletteDialog : ContentDialog
{
    private readonly string _storePath;
    private readonly bool _onBoard;
    private readonly TextBox _queryBox;
    private readonly ListView _results;
    private readonly DispatcherTimer _debounce;

    public PaletteSelection? Selection { get; private set; }

    public CommandPaletteDialog(string storePath, bool onBoard)
    {
        _storePath = storePath;
        _onBoard = onBoard;
        Title = "Find anything. Run anything.";
        PrimaryButtonText = "Run";
        CloseButtonText = "Esc";
        DefaultButton = ContentDialogButton.Primary;
        _queryBox = new TextBox
        {
            PlaceholderText = "Search tasks, projects, or type a command…",
            FontSize = 14,
            Style = (Style)Application.Current.Resources["OpenBoardFieldStyle"],
        };
        _debounce = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(220) };
        _debounce.Tick += async (_, _) =>
        {
            _debounce.Stop();
            await RefreshAsync();
        };

        _queryBox.TextChanged += (_, _) =>
        {
            _debounce.Stop();
            _debounce.Start();
        };
        _queryBox.KeyDown += OnQueryKeyDown;

        _results = new ListView
        {
            MinHeight = 360,
            SelectionMode = ListViewSelectionMode.Single,
            CornerRadius = new CornerRadius(8),
            BorderThickness = new Thickness(1),
            BorderBrush = (Brush)Application.Current.Resources["OpenBoardDividerBrush"],
            DisplayMemberPath = nameof(PaletteRow.Display),
        };
        _results.ContainerContentChanging += OnResultContainerChanging;
        _results.DoubleTapped += async (_, _) => await ConfirmAsync();
        _results.KeyDown += OnResultsKeyDown;

        Content = new StackPanel
        {
            Spacing = 12,
            Children =
            {
                DialogChrome.Hint(
                    "Words in any order — tasks, modules, and commands. Ctrl+K anytime."),
                _queryBox,
                _results,
            },
        };

        PrimaryButtonClick += async (_, args) =>
        {
            if (!await TryConfirmAsync())
            {
                args.Cancel = true;
            }
        };

        Opened += async (_, _) =>
        {
            var theme = ShellDialogs.DialogTheme;
            if (Content is DependencyObject contentRoot)
            {
                DialogChrome.ApplyThemeToTree(contentRoot, theme);
            }
            _queryBox.Focus(FocusState.Programmatic);
            await RefreshAsync();
        };
    }

    private void OnResultContainerChanging(ListViewBase sender, ContainerContentChangingEventArgs args)
    {
        if (args.InRecycleQueue)
        {
            return;
        }

        if (args.Phase == 0)
        {
            args.RegisterUpdateCallback(OnResultContainerChanging);
            return;
        }

        if (args.ItemContainer is not ListViewItem item || args.Item is not PaletteRow row)
        {
            return;
        }

        var foreground = ObTheme.Brush(ObTheme.PageText(ShellDialogs.DialogTheme));
        item.Foreground = foreground;
        if (item.ContentTemplateRoot is TextBlock text)
        {
            text.Foreground = foreground;
            text.Text = row.Display;
        }
    }

    private async void OnQueryKeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key == VirtualKey.Down && _results.Items.Count > 0)
        {
            _results.SelectedIndex = Math.Max(0, _results.SelectedIndex);
            _results.Focus(FocusState.Programmatic);
            e.Handled = true;
            return;
        }

        if (e.Key == VirtualKey.Enter)
        {
            await ConfirmAsync();
            e.Handled = true;
        }
    }

    private async void OnResultsKeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key == VirtualKey.Enter)
        {
            await ConfirmAsync();
            e.Handled = true;
            return;
        }

        if (e.Key == VirtualKey.Up && _results.SelectedIndex <= 0)
        {
            _queryBox.Focus(FocusState.Programmatic);
            e.Handled = true;
        }
    }

    private async Task ConfirmAsync()
    {
        if (await TryConfirmAsync())
        {
            Hide();
        }
    }

    private async Task<bool> TryConfirmAsync()
    {
        if (_results.SelectedItem is null && _results.Items.Count > 0)
        {
            _results.SelectedIndex = 0;
        }

        if (_results.SelectedItem is not PaletteRow row)
        {
            await RefreshAsync();
            if (_results.SelectedItem is not PaletteRow retry)
            {
                return false;
            }

            row = retry;
        }

        Selection = row.Selection;
        return true;
    }

    private async Task RefreshAsync()
    {
        var query = _queryBox.Text.Trim();
        var rows = new List<PaletteRow>();
        foreach (var command in PaletteCommands.ForContext(_onBoard))
        {
            if (query.Length == 0 || PaletteCommands.Matches(query, command))
            {
                rows.Add(new PaletteRow(command.Label, command.Hint, new PaletteSelection.Command(command.Id)));
            }
        }

        if (query.Length >= 2)
        {
            var snapshot = await Task.Run(() => StoreClient.Search(_storePath, query));
            var keys = snapshot.Projects.ToDictionary(project => project.Id, project => project.Key);
            foreach (var project in snapshot.Projects)
            {
                rows.Add(new PaletteRow(
                    $"{project.Key} — {project.Name}",
                    "Project",
                    new PaletteSelection.Search(project.Id, null)));
            }

            foreach (var task in snapshot.Tasks)
            {
                var key = keys.TryGetValue(task.ProjectId, out var projectKey)
                    ? projectKey
                    : snapshot.Projects.FirstOrDefault(project => project.Id == task.ProjectId)?.Key ?? "???";
                rows.Add(new PaletteRow(
                    $"{key}-{task.Number}  {task.Title}",
                    "Task",
                    new PaletteSelection.Search(task.ProjectId, task.Id)));
            }
        }

        await UiThread.InvokeAsync(_queryBox.DispatcherQueue, () =>
        {
            var prior = _results.SelectedItem as PaletteRow;
            _results.ItemsSource = rows;
            if (rows.Count == 0)
            {
                return;
            }

            var index = 0;
            if (prior is not null)
            {
                index = rows.FindIndex(row => row.Matches(prior));
                if (index < 0)
                {
                    index = Math.Min(_results.SelectedIndex, rows.Count - 1);
                }
            }

            _results.SelectedIndex = Math.Clamp(index, 0, rows.Count - 1);
        });
    }
}

public sealed record PaletteRow(string Title, string Kind, PaletteSelection Selection)
{
    public string Display => $"{Title}  —  {Kind}";

    public bool Matches(PaletteRow other) =>
        Selection.Equals(other.Selection);
}

public abstract record PaletteSelection
{
    public sealed record Command(string Id) : PaletteSelection;
    public sealed record Search(string ProjectId, string? TaskId) : PaletteSelection;
}

public sealed record SearchHit(string Label, string Kind, string ProjectId, string? TaskId);

internal static class PaletteCommands
{
    internal sealed record Entry(string Id, string Label, string Hint, bool BoardOnly = false, bool HomeOnly = false);

    internal static IReadOnlyList<Entry> ForContext(bool onBoard)
    {
        var list = new List<Entry>
        {
            new("projects", "Go to home", "Navigation"),
            new("project-picker", "All spaces…", "Navigation"),
            new("manage-projects", "Manage spaces…", "Navigation", HomeOnly: true),
            new("settings", "Settings…", "App"),
            new("frame", "Toggle page frame", "Appearance"),
            new("theme", "Edit theme…", "Appearance", BoardOnly: true),
            new("project-settings", "Project settings…", "Project", BoardOnly: true),
            new("change-icon", "Change project icon…", "Project", BoardOnly: true),
            new("rename-project", "Rename project…", "Project", BoardOnly: true),
            new("export-project", "Export project…", "Project", BoardOnly: true),
            new("sample", "Load sample data", "Import", HomeOnly: true),
            new("import", "Import JSON…", "Data", HomeOnly: true),
            new("export", "Export JSON…", "Data", HomeOnly: true),
            new("new-project", "Create project", "Home", HomeOnly: true),
        };
        if (onBoard)
        {
            list.Add(new("new-task", "New task", "Board", BoardOnly: true));
            list.Add(new("archived", "Archived tasks…", "Board", BoardOnly: true));
            list.Add(new("refresh-board", "Refresh board", "Board", BoardOnly: true));
        }

        return list.Where(entry => onBoard ? !entry.HomeOnly : !entry.BoardOnly).ToList();
    }

    internal static bool Matches(string query, Entry command)
    {
        var q = query.ToLowerInvariant();
        return command.Label.Contains(q, StringComparison.OrdinalIgnoreCase)
            || command.Id.Contains(q, StringComparison.OrdinalIgnoreCase)
            || command.Hint.Contains(q, StringComparison.OrdinalIgnoreCase);
    }
}