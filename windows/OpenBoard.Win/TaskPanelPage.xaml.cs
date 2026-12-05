using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using OpenBoard.Core;
using OpenBoard_Win.Design;
using Windows.System;

namespace OpenBoard_Win;

public sealed partial class TaskPanelPage : Page
{
    private readonly LiveMarkdownNotesControl NotesEditor = new();

    private MainWindow? Shell => App.MainWindowInstance as MainWindow;
    private Microsoft.UI.Xaml.DispatcherTimer? _autosaveTimer;
    private bool _suppressAutosave;
    private bool _dirty;
    private string? _loadedTaskId;

    public TaskPanelPage()
    {
        InitializeComponent();
        Loaded += (_, _) =>
        {
            ToolTipService.SetToolTip(PinButton, "Pin to sidebar");
            ToolTipService.SetToolTip(OpenButton, "Open full editor");
            ToolTipService.SetToolTip(CloseButton, "Close inspector");
            if (NotesHost.Children.Count == 0)
            {
                NotesEditor.TextChanged += OnNotesChanged;
                NotesHost.Children.Add(NotesEditor);
            }

            EnsureChoices();
            StyleTab(TabDetails, true);
            StyleTab(TabHistory, false);
            ReloadFromSession();
            WireNotesShortcuts();
            DetailsScroll.SizeChanged += (_, _) => UpdatePropertyColumns();
            SizeChanged += (_, _) => UpdatePropertyColumns();
            if (Shell is not null)
            {
                Shell.Session.Changed += OnSessionChanged;
            }
        };
        Unloaded += async (_, _) =>
        {
            if (Shell is not null)
            {
                Shell.Session.Changed -= OnSessionChanged;
            }

            await FlushSaveIfNeededAsync();
        };
    }

    internal void ReloadFromSession() => _ = ReloadCoreAsync();

    public void FocusTitleField()
    {
        InspectorTitleBox.Focus(FocusState.Programmatic);
        InspectorTitleBox.SelectAll();
    }

    private void UpdatePropertyColumns()
    {
        var width = DetailsScroll.ViewportWidth > 0 ? DetailsScroll.ViewportWidth : ActualWidth;
        var stack = width < 300;
        PriorityTypeGrid.ColumnDefinitions.Clear();
        PriorityTypeGrid.RowDefinitions.Clear();
        PriorityTypeGrid.ColumnSpacing = stack ? 0 : 8;
        if (stack)
        {
            PriorityTypeGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            PriorityTypeGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            Grid.SetColumn(PriorityBox, 0);
            Grid.SetRow(PriorityBox, 0);
            Grid.SetColumn(TypeBox, 0);
            Grid.SetRow(TypeBox, 1);
            TypeBox.Margin = new Thickness(0);
            return;
        }

        PriorityTypeGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        PriorityTypeGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        Grid.SetRow(PriorityBox, 0);
        Grid.SetRow(TypeBox, 0);
        Grid.SetColumn(PriorityBox, 0);
        Grid.SetColumn(TypeBox, 1);
    }

    private void OnSessionChanged()
    {
        var taskId = Shell?.Session.SelectedTask?.Id;
        if (taskId is not null && taskId == _loadedTaskId && !_dirty)
        {
            if (Shell?.Session.Board is { } board)
            {
                PopulateMoveLanes(board, Shell.Session.SelectedTask?.LaneId);
            }

            return;
        }

        _ = ReloadCoreAsync();
    }

    private async Task ReloadCoreAsync()
    {
        var session = Shell?.Session;
        if (session?.Project is not { } project || session.SelectedTask is not { } task)
        {
            return;
        }

        EnsureChoices();
        if (_dirty && _loadedTaskId is not null)
        {
            await FlushSaveIfNeededAsync();
        }

        _suppressAutosave = true;
        InspectorIdText.Text = task.Label(project.Project.Key);
        InspectorTitleBox.Text = task.Title;
        NotesEditor.Text = task.Notes;
        await UpdatePinButtonAsync(project, task.Id);
        PriorityBox.PlaceholderText = Humanize(task.Priority);
        TypeBox.PlaceholderText = Humanize(task.Kind);
        SelectComboTag(PriorityBox, task.Priority);
        SelectComboTag(TypeBox, task.Kind);
        DueDateBox.Text = task.DueDate ?? string.Empty;

        try
        {
            var context = await Task.Run(() =>
                StoreClient.LoadProjectContext(project.StorePath, project.Project.Id));
            ModuleBox.Items.Clear();
            ModuleBox.Items.Add(Choice("(none)", string.Empty));
            foreach (var module in context.Modules.OrderBy(module => module.Name))
            {
                ModuleBox.Items.Add(Choice(module.Name, module.Id));
            }

            SelectComboTag(ModuleBox, task.ModuleId ?? string.Empty);
            ModuleBox.PlaceholderText = string.IsNullOrEmpty(task.ModuleId)
                ? "None"
                : context.Modules.FirstOrDefault(module => module.Id == task.ModuleId)?.Name ?? "None";
            RebuildLabelChoices(context.Labels, task.LabelIds);
        }
        catch (Exception error)
        {
            SetSaveStatus(error.Message, error: true);
        }

        PopulateMoveLanes(session.Board, task.LaneId);
        MoveLaneBox.PlaceholderText =
            session.Board?.Lanes.FirstOrDefault(lane => lane.Id == task.LaneId)?.Name ?? "Lane";
        _loadedTaskId = task.Id;
        _dirty = false;
        Shell?.Session.SetInspectorDirty(false);
        _suppressAutosave = false;
        SaveButton.Visibility = Visibility.Collapsed;
        SetSaveStatus(string.Empty);
        if (TabHistory.IsChecked == true)
        {
            await LoadHistoryAsync(task.Id);
        }
    }

    private void WireNotesShortcuts()
    {
        var bold = new KeyboardAccelerator
        {
            Key = VirtualKey.B,
            Modifiers = VirtualKeyModifiers.Control,
        };
        bold.Invoked += (_, _) =>
        {
            NotesEditor.WrapSelection("**", "**");
            return;
        };
        KeyboardAccelerators.Add(bold);

        var italic = new KeyboardAccelerator
        {
            Key = VirtualKey.I,
            Modifiers = VirtualKeyModifiers.Control,
        };
        italic.Invoked += (_, _) =>
        {
            NotesEditor.WrapSelection("*", "*");
            return;
        };
        KeyboardAccelerators.Add(italic);
    }

    private void EnsureChoices()
    {
        if (PriorityBox.Items.Count > 0)
        {
            return;
        }

        foreach (var value in new[] { "none", "low", "medium", "high", "urgent" })
        {
            PriorityBox.Items.Add(Choice(char.ToUpperInvariant(value[0]) + value[1..], value));
        }

        foreach (var value in new[] { "task", "bug", "feature", "improvement" })
        {
            TypeBox.Items.Add(Choice(char.ToUpperInvariant(value[0]) + value[1..], value));
        }
    }

    private void PopulateMoveLanes(BoardSnapshot? board, string? selectedLaneId)
    {
        MoveLaneBox.Items.Clear();
        if (board is null)
        {
            return;
        }

        foreach (var lane in board.Lanes.OrderBy(lane => lane.SortOrder))
        {
            var item = Choice(lane.Name, lane.Id);
            MoveLaneBox.Items.Add(item);
            if (lane.Id == selectedLaneId)
            {
                MoveLaneBox.SelectedItem = item;
            }
        }
    }

    private void OnTabClick(object sender, RoutedEventArgs e)
    {
        if (sender is not ToggleButton { Tag: string tag })
        {
            return;
        }

        var history = tag == "history";
        TabDetails.IsChecked = !history;
        TabHistory.IsChecked = history;
        DetailsScroll.Visibility = history ? Visibility.Collapsed : Visibility.Visible;
        HistoryScroll.Visibility = history ? Visibility.Visible : Visibility.Collapsed;
        StyleTab(TabDetails, !history);
        StyleTab(TabHistory, history);
        if (history && Shell?.Session.SelectedTask is { } task)
        {
            _ = LoadHistoryAsync(task.Id);
        }
    }

    private static void StyleTab(ToggleButton tab, bool on)
    {
        tab.Background = on
            ? (Brush)Application.Current.Resources["OpenBoardComposerBrush"]
            : new SolidColorBrush(Windows.UI.Color.FromArgb(0, 0, 0, 0));
        tab.Foreground = (Brush)Application.Current.Resources[
            on ? "OpenBoardPageTextBrush" : "OpenBoardMutedBrush"];
        tab.FontWeight = on
            ? Microsoft.UI.Text.FontWeights.SemiBold
            : Microsoft.UI.Text.FontWeights.Normal;
    }

    private async void OnCloseClick(object sender, RoutedEventArgs e)
    {
        await FlushSaveIfNeededAsync();
        Shell?.Session.SelectTask(null);
    }

    private async void OnOpenEditorClick(object sender, RoutedEventArgs e)
    {
        if (Shell is not null)
        {
            await FlushSaveIfNeededAsync();
            await Shell.ShowTaskEditorAsync();
        }
    }

    private void OnNotesChanged(object? sender, EventArgs e) => MarkDirty();

    private void OnNotesModeClick(object sender, RoutedEventArgs e)
    {
        NotesEditor.PreviewOnly = NotesPreviewOnlyToggle.IsChecked == true;
        NotesPreviewOnlyToggle.Content = NotesEditor.PreviewOnly ? "Edit" : "Preview";
    }

    private void OnFieldChanged(object sender, TextChangedEventArgs e) => MarkDirty();

    private void OnChoiceChanged(object sender, SelectionChangedEventArgs e) => MarkDirty();

    private void MarkDirty()
    {
        if (_suppressAutosave)
        {
            return;
        }

        _dirty = true;
        Shell?.Session.SetInspectorDirty(true);
        SaveButton.Visibility = Visibility.Visible;
        SetSaveStatus("Unsaved changes");
        ScheduleAutosave();
    }

    private void ScheduleAutosave()
    {
        if (_suppressAutosave)
        {
            return;
        }

        _autosaveTimer ??= new Microsoft.UI.Xaml.DispatcherTimer();
        _autosaveTimer.Interval = TimeSpan.FromSeconds(2);
        _autosaveTimer.Tick -= OnAutosaveTick;
        _autosaveTimer.Tick += OnAutosaveTick;
        _autosaveTimer.Stop();
        _autosaveTimer.Start();
    }

    private async void OnAutosaveTick(object? sender, object e)
    {
        _autosaveTimer?.Stop();
        await AutoSaveAsync();
    }

    private async Task FlushSaveIfNeededAsync()
    {
        if (!_dirty)
        {
            Shell?.Session.FlushPendingExternalBoard();
            return;
        }

        _autosaveTimer?.Stop();
        await AutoSaveAsync();
    }

    private async Task AutoSaveAsync()
    {
        var session = Shell?.Session;
        if (session?.Project is not { } project || session.SelectedTask is not { } task)
        {
            return;
        }

        SetSaveStatus("Saving…", saving: true);
        try
        {
            var request = BuildSaveRequest(task);

            var snapshot = await Task.Run(() =>
                StoreClient.SaveTask(project.StorePath, project.Project.Id, task.Id, request));
            session.SetBoard(snapshot);
            var updated = snapshot.Tasks.FirstOrDefault(t => t.Id == task.Id) ?? task;
            _suppressAutosave = true;
            session.SelectTask(updated);
            _loadedTaskId = updated.Id;
            _suppressAutosave = false;
            _dirty = false;
            session.SetInspectorDirty(false);
            session.FlushPendingExternalBoard();
            SaveButton.Visibility = Visibility.Collapsed;
            SetSaveStatus("Saved");
        }
        catch (Exception error)
        {
            SetSaveStatus(error.Message, error: true);
        }
    }

    private async void OnPinClick(object sender, RoutedEventArgs e)
    {
        var session = Shell?.Session;
        if (session?.Project is not { } project || session.SelectedTask is not { } task)
        {
            return;
        }

        try
        {
            var pins = await Task.Run(() =>
            {
                var list = StoreClient.LoadPins(project.StorePath, project.Project.Id);
                var pinned = list.Any(pin =>
                    pin.Kind == "task" && pin.ItemId == task.Id);
                return pinned
                    ? StoreClient.UnpinItem(project.StorePath, project.Project.Id, "task", task.Id)
                    : StoreClient.PinItem(project.StorePath, project.Project.Id, "task", task.Id);
            });
            _ = pins;
            await UpdatePinButtonAsync(project, task.Id);
            await (Shell?.ReloadSidebarPinsAsync() ?? Task.CompletedTask);
        }
        catch (Exception error)
        {
            SetSaveStatus(error.Message, error: true);
        }
    }

    private async Task UpdatePinButtonAsync(ProjectNavigationArgs project, string taskId)
    {
        try
        {
            var pins = await Task.Run(() =>
                StoreClient.LoadPins(project.StorePath, project.Project.Id));
            var pinned = pins.Any(pin => pin.Kind == "task" && pin.ItemId == taskId);
            PinIcon.Glyph = pinned ? "\uE77A" : "\uE718";
            ToolTipService.SetToolTip(PinButton, pinned ? "Unpin from sidebar" : "Pin to sidebar");
        }
        catch
        {
            PinIcon.Glyph = "\uE718";
            ToolTipService.SetToolTip(PinButton, "Pin to sidebar");
        }
    }

    private async void OnSaveClick(object sender, RoutedEventArgs e) => await AutoSaveAsync();

    private async void OnDoneClick(object sender, RoutedEventArgs e)
    {
        var session = Shell?.Session;
        if (session?.Project is not { } project || session.SelectedTask is not { } task)
        {
            return;
        }

        await FlushSaveIfNeededAsync();
        try
        {
            var snapshot = await Task.Run(() =>
                StoreClient.MarkDone(project.StorePath, project.Project.Id, task.Id));
            session.SetBoard(snapshot);
            session.SelectTask(null);
        }
        catch (Exception error)
        {
            SetSaveStatus(error.Message, error: true);
        }
    }

    private async void OnArchiveClick(object sender, RoutedEventArgs e)
    {
        var session = Shell?.Session;
        if (session?.Project is not { } project || session.SelectedTask is not { } task)
        {
            return;
        }

        await FlushSaveIfNeededAsync();
        try
        {
            var snapshot = await Task.Run(() =>
                StoreClient.ArchiveTask(project.StorePath, project.Project.Id, task.Id));
            session.SetBoard(snapshot);
            session.SelectTask(null);
        }
        catch (Exception error)
        {
            SetSaveStatus(error.Message, error: true);
        }
    }

    private SaveTaskRequest BuildSaveRequest(TaskSummary task)
    {
        var title = InspectorTitleBox.Text.Trim();
        if (title.Length == 0)
        {
            throw new InvalidOperationException("Title cannot be empty.");
        }

        var moveLane = (MoveLaneBox.SelectedItem as ComboBoxItem)?.Tag as string;
        var moduleTag = SelectedComboTag(ModuleBox);
        return new SaveTaskRequest
        {
            Title = title,
            Notes = NotesEditor.Text,
            Priority = SelectedComboTag(PriorityBox) ?? task.Priority,
            Kind = SelectedComboTag(TypeBox) ?? task.Kind,
            ModuleId = string.IsNullOrEmpty(moduleTag) ? null : moduleTag,
            DueDate = string.IsNullOrWhiteSpace(DueDateBox.Text) ? null : DueDateBox.Text.Trim(),
            LabelIds = SelectedLabelIds(),
            MoveToLaneId = moveLane is not null && moveLane != task.LaneId ? moveLane : null,
        };
    }

    private async Task LoadHistoryAsync(string taskId)
    {
        if (Shell?.Session.Project is not { } project)
        {
            return;
        }

        try
        {
            var history = await Task.Run(() =>
                StoreClient.LoadTaskHistory(project.StorePath, taskId));
            HistoryHost.Children.Clear();
            var muted = (Brush)Application.Current.Resources["OpenBoardMutedBrush"];
            var text = (Brush)Application.Current.Resources["OpenBoardPageTextBrush"];
            var entries = history.OrderByDescending(entry => entry.At).ToList();
            if (entries.Count == 0)
            {
                HistoryHost.Children.Add(new TextBlock
                {
                    Text = "No history yet.",
                    Foreground = muted,
                    FontSize = 13,
                    Margin = new Thickness(4, 0, 0, 0),
                });
                return;
            }

            foreach (var entry in entries)
            {
                var when = DateTimeOffset.FromUnixTimeMilliseconds(entry.At).LocalDateTime;
                var detail = string.IsNullOrEmpty(entry.OldValue)
                    ? entry.NewValue
                    : $"{entry.OldValue} → {entry.NewValue}";
                var card = new Border { Style = (Style)Application.Current.Resources["ObPanelStyle"] };
                card.Child = new StackPanel
                {
                    Spacing = 4,
                    Children =
                    {
                        new TextBlock
                        {
                            Text = when.ToString("g"),
                            FontFamily = new FontFamily("Cascadia Mono"),
                            FontSize = 11,
                            Foreground = muted,
                        },
                        new TextBlock
                        {
                            Text = HumanizeField(entry.Field),
                            FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
                            FontSize = 13,
                            Foreground = text,
                        },
                        new TextBlock
                        {
                            Text = detail,
                            FontSize = 13,
                            Foreground = text,
                            TextWrapping = TextWrapping.WrapWholeWords,
                        },
                    },
                };
                HistoryHost.Children.Add(card);
            }
        }
        catch (Exception error)
        {
            SetSaveStatus(error.Message, error: true);
        }
    }

    private void SetSaveStatus(string message, bool saving = false, bool error = false)
    {
        PanelStatus.Text = message;
        PanelStatus.Foreground = error
            ? (Brush)Application.Current.Resources["OpenBoardErrorBrush"]
            : (Brush)Application.Current.Resources["OpenBoardMutedBrush"];
        PanelStatus.FontStyle = saving ? Windows.UI.Text.FontStyle.Italic : Windows.UI.Text.FontStyle.Normal;
        if (error || _dirty)
        {
            SaveButton.Visibility = Visibility.Visible;
        }
    }

    private static void SelectComboTag(ComboBox box, string? tag)
    {
        foreach (var item in box.Items)
        {
            if (item is ComboBoxItem combo
                && string.Equals(
                    combo.Tag as string ?? string.Empty,
                    tag ?? string.Empty,
                    StringComparison.OrdinalIgnoreCase))
            {
                box.SelectedItem = combo;
                return;
            }
        }

        if (box.Items.Count > 0)
        {
            box.SelectedIndex = 0;
        }
    }

    private static string? SelectedComboTag(ComboBox box) =>
        (box.SelectedItem as ComboBoxItem)?.Tag as string;

    private static string Humanize(string value) =>
        string.IsNullOrEmpty(value)
            ? "None"
            : char.ToUpperInvariant(value[0]) + value[1..];

    private static string HumanizeField(string field) =>
        field.Replace('_', ' ') switch
        {
            var name when name.Length == 0 => "Change",
            var name => char.ToUpperInvariant(name[0]) + name[1..],
        };

    private static ComboBoxItem Choice(string label, string tag) =>
        new()
        {
            Content = new TextBlock
            {
                Text = label,
                Foreground = (Brush)Application.Current.Resources["OpenBoardPageTextBrush"],
            },
            Tag = tag,
            Foreground = (Brush)Application.Current.Resources["OpenBoardPageTextBrush"],
        };

    private void RebuildLabelChoices(IReadOnlyList<LabelSummary> labels, IReadOnlyList<string> selected)
    {
        LabelsPanel.Children.Clear();
        if (labels.Count == 0)
        {
            LabelsPanel.Children.Add(new TextBlock
            {
                Text = "No labels in this project.",
                Foreground = (Brush)Application.Current.Resources["OpenBoardMutedBrush"],
                FontSize = 12,
            });
            return;
        }

        foreach (var label in labels.OrderBy(label => label.Name))
        {
            var box = new CheckBox
            {
                Content = label.Name,
                Tag = label.Id,
                IsChecked = selected.Contains(label.Id),
            };
            box.Checked += (_, _) => MarkDirty();
            box.Unchecked += (_, _) => MarkDirty();
            LabelsPanel.Children.Add(box);
        }
    }

    private List<string> SelectedLabelIds()
    {
        var ids = new List<string>();
        foreach (var child in LabelsPanel.Children)
        {
            if (child is CheckBox { IsChecked: true, Tag: string id })
            {
                ids.Add(id);
            }
        }

        return ids;
    }

    internal void SyncChromeFromShell(ElementTheme windowTheme)
    {
        var project = Shell?.ActiveProject;
        var pageTheme = ObTheme.PageChromeTheme(project, windowTheme);
        RequestedTheme = pageTheme;
        ObChrome.ApplyPageResources(pageTheme);
        StyleTab(TabDetails, TabDetails.IsChecked == true);
        StyleTab(TabHistory, TabHistory.IsChecked == true);
    }
}