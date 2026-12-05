using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using OpenBoard.Core;
using OpenBoard_Win.Design;
using Windows.Foundation;
using Windows.System;

namespace OpenBoard_Win;

public sealed partial class BoardPage : Page, IContentPage
{
    private ProjectNavigationArgs? _args;
    private BoardSnapshot? _board;
    private ProjectContext? _projectContext;
    private TaskSummary? _selectedTask;
    private string? _highlightedTaskId;
    private long _lastDataVersion = -1;
    private double _laneWidth = BoardMetrics.LaneWidth;
    private BoardFilterKind _filterKind = BoardFilterKind.All;
    private bool _listView;
    private ElementTheme _pageTheme = ElementTheme.Light;
    internal ElementTheme BoardChromeTheme => _pageTheme;

    internal FrameworkElement BoardPointerHost => _listView ? ListHost : LanesHost;

    private enum BoardFilterKind
    {
        All,
        HideDone,
        HighPriority,
        DueSoon,
    }

    public BoardPage()
    {
        InitializeComponent();
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    private MainWindow? Shell => App.MainWindowInstance as MainWindow;

    private void OnLoaded(object sender, Microsoft.UI.Xaml.RoutedEventArgs e)
    {
        if (_chromeAttached)
        {
            RequestBoardLoad(selectInitialTask: !string.IsNullOrEmpty(_args?.SelectedTaskId));
            return;
        }

        _chromeAttached = true;
        RefreshPageTheme();
        ActualThemeChanged += (_, _) => RefreshPageTheme();
        UpdateLaneWidthFromViewport();
        if (Shell is not null)
        {
            Shell.Session.BoardDisplayChanged += OnSessionDisplayChanged;
            Shell.Session.BoardUpdated += OnSessionBoardUpdated;
            Shell.Session.Changed += OnSessionSelectionChanged;
        }

        AppPreferences.BoardDisplayChanged += OnBoardPreferencesChanged;

        BoardScroll.Tapped += OnBoardBackgroundTapped;
        WireBoardShortcuts();
        ClearTaskSelection();
        RequestBoardLoad(selectInitialTask: true);
    }

    private void OnSessionBoardUpdated(BoardSnapshot board)
    {
        if (_args is null || board.DataVersion == _lastDataVersion)
        {
            return;
        }

        _board = board;
        _lastDataVersion = board.DataVersion;
        var selectedId = Shell?.Session.SelectedTask?.Id;
        RenderBoardView(board);
        if (!string.IsNullOrEmpty(selectedId))
        {
            var task = board.Tasks.FirstOrDefault(task => task.Id == selectedId);
            if (task is not null)
            {
                _selectedTask = task;
                _highlightedTaskId = task.Id;
                UpdateCardHighlights();
            }
        }
    }

    private void OnSessionDisplayChanged()
    {
        if (Shell?.Session is not { } session || _board is null)
        {
            return;
        }

        ApplySessionDisplay(session);
        RenderBoardView(_board);
    }

    private void ApplySessionDisplay(AppSession session)
    {
        _listView = session.BoardListView;
        _filterKind = session.BoardFilter switch
        {
            "hide-done" => BoardFilterKind.HideDone,
            "high" => BoardFilterKind.HighPriority,
            "due" => BoardFilterKind.DueSoon,
            _ => BoardFilterKind.All,
        };
        _moduleFilterId = session.ModuleFilterId;
        _labelFilterId = session.LabelFilterId;
    }

    private string? _moduleFilterId;
    private string? _labelFilterId;
    private readonly List<TaskSummary> _visibleTaskOrder = [];

    private void OnSessionSelectionChanged()
    {
        var task = Shell?.Session.SelectedTask;
        if (task?.Id == _highlightedTaskId)
        {
            return;
        }

        _selectedTask = task;
        _highlightedTaskId = task?.Id;
        UpdateCardHighlights();
    }

    private void OnBoardBackgroundTapped(object sender, TappedRoutedEventArgs e)
    {
        if (ReferenceEquals(e.OriginalSource, BoardScroll)
            || ReferenceEquals(e.OriginalSource, LanesHost)
            || ReferenceEquals(e.OriginalSource, ListHost))
        {
            ClearTaskSelection();
        }
    }

    private void WireBoardShortcuts()
    {
        var markDone = new KeyboardAccelerator
        {
            Key = VirtualKey.Enter,
            Modifiers = VirtualKeyModifiers.Control,
        };
        markDone.Invoked += (_, _) =>
        {
            if (_selectedTask is not null)
            {
                _ = MarkSelectedDoneAsync();
            }

            return;
        };
        KeyboardAccelerators.Add(markDone);

        var laneRight = new KeyboardAccelerator
        {
            Key = VirtualKey.Right,
            Modifiers = VirtualKeyModifiers.Control | VirtualKeyModifiers.Menu,
        };
        laneRight.Invoked += (_, _) =>
        {
            _ = NudgeSelectedTaskLaneAsync(1);
            return;
        };
        KeyboardAccelerators.Add(laneRight);

        var laneLeft = new KeyboardAccelerator
        {
            Key = VirtualKey.Left,
            Modifiers = VirtualKeyModifiers.Control | VirtualKeyModifiers.Menu,
        };
        laneLeft.Invoked += (_, _) =>
        {
            _ = NudgeSelectedTaskLaneAsync(-1);
            return;
        };
        KeyboardAccelerators.Add(laneLeft);

        var taskNext = new KeyboardAccelerator
        {
            Key = VirtualKey.J,
            Modifiers = VirtualKeyModifiers.Control,
        };
        taskNext.Invoked += (_, _) =>
        {
            MoveTaskSelection(1);
            return;
        };
        KeyboardAccelerators.Add(taskNext);

        var taskPrev = new KeyboardAccelerator
        {
            Key = VirtualKey.K,
            Modifiers = VirtualKeyModifiers.Control,
        };
        taskPrev.Invoked += (_, _) =>
        {
            MoveTaskSelection(-1);
            return;
        };
        KeyboardAccelerators.Add(taskPrev);
    }

    private void MoveTaskSelection(int delta)
    {
        if (_visibleTaskOrder.Count == 0)
        {
            return;
        }

        var index = _highlightedTaskId is null
            ? (delta > 0 ? 0 : _visibleTaskOrder.Count - 1)
            : _visibleTaskOrder.FindIndex(task => task.Id == _highlightedTaskId);
        if (index < 0)
        {
            index = 0;
        }

        var next = Math.Clamp(index + delta, 0, _visibleTaskOrder.Count - 1);
        var task = _visibleTaskOrder[next];
        SelectTask(task);
        FocusTaskCard(task.Id);
    }

    internal void BringTaskIntoView(string taskId) => FocusTaskCard(taskId);

    private void FocusTaskCard(string taskId)
    {
        foreach (var stack in _laneStacks.Values)
        {
            foreach (var child in stack.Children)
            {
                if (child is Border { Tag: TaskSummary task } border && task.Id == taskId)
                {
                    border.StartBringIntoView();
                    return;
                }
            }
        }
    }

    private void RebuildVisibleTaskOrder(BoardSnapshot board)
    {
        _visibleTaskOrder.Clear();
        foreach (var lane in BoardLanes(board))
        {
            foreach (var task in VisibleTasks(board)
                         .Where(item => item.LaneId == lane.Id)
                         .OrderBy(item => item.SortOrder))
            {
                _visibleTaskOrder.Add(task);
            }
        }
    }

    private async Task NudgeSelectedTaskLaneAsync(int delta)
    {
        if (_args is null || _selectedTask is null || _board is null)
        {
            return;
        }

        var lanes = _board.Lanes.OrderBy(lane => lane.SortOrder).ToList();
        var index = lanes.FindIndex(lane => lane.Id == _selectedTask.LaneId);
        if (index < 0)
        {
            return;
        }

        var target = index + delta;
        if (target < 0 || target >= lanes.Count)
        {
            return;
        }

        var laneId = lanes[target].Id;
        var taskId = _selectedTask.Id;
        try
        {
            BeginStoreMutation();
            var snapshot = await Task.Run(() =>
                StoreClient.MoveTask(_args.StorePath, taskId, laneId, 0));
            await UiThread.InvokeAsync(DispatcherQueue, () =>
            {
                ApplyBoard(snapshot, reselect: true);
                ShowBoardStatus("Moved lane.", error: false);
            });
        }
        catch (Exception error)
        {
            ShowBoardStatus(error.Message, error: true);
        }
        finally
        {
            EndStoreMutation();
        }
    }

    private async Task LoadBoardAndContextAsync(bool selectInitialTask)
    {
        if (_args is null)
        {
            return;
        }

        try
        {
            _projectContext = await Task.Run(() =>
                StoreClient.LoadProjectContext(_args.StorePath, _args.Project.Id));
            await UiThread.InvokeAsync(DispatcherQueue, () => { });
        }
        catch (Exception error)
        {
            ShowBoardStatus(error.Message, error: true);
        }

        await ReloadBoardAsync(selectInitialTask);
    }

    private void OnUnloaded(object sender, Microsoft.UI.Xaml.RoutedEventArgs e)
    {
        BoardScroll.Tapped -= OnBoardBackgroundTapped;
        if (Shell is not null)
        {
            Shell.Session.BoardDisplayChanged -= OnSessionDisplayChanged;
            Shell.Session.BoardUpdated -= OnSessionBoardUpdated;
            Shell.Session.Changed -= OnSessionSelectionChanged;
        }

        AppPreferences.BoardDisplayChanged -= OnBoardPreferencesChanged;
    }

    private void OnBoardPreferencesChanged()
    {
        if (_board is null)
        {
            return;
        }

        UpdateLaneWidthFromViewport();
        RenderBoardView(_board);
    }

    public async Task RunPaletteCommandAsync(string id) => await RunBoardPaletteCommandAsync(id);

    private void OnBoardScrollSizeChanged(object sender, SizeChangedEventArgs e) => UpdateLaneWidthFromViewport();

    private void UpdateLaneWidthFromViewport()
    {
        var viewport = BoardScroll.ViewportWidth;
        if (viewport < 100 || double.IsNaN(viewport))
        {
            return;
        }

        var lanes = Math.Max(1, _board is null ? 3 : BoardLanes(_board).Count());
        var spacing = BoardMetrics.LaneSpacing * Math.Max(0, lanes - 1);
        var candidate = (viewport - spacing - 24) / lanes;
        _laneWidth = Math.Clamp(candidate, BoardMetrics.MinLaneWidth, BoardMetrics.LaneWidth);
        if (_board is not null && !_listView)
        {
            RenderLanes(_board);
        }
    }

    private void OnEmptyAddClick(object sender, RoutedEventArgs e) => App.RequestNewTask();

    private async Task ReloadBoardAsync(bool selectInitialTask = false)
    {
        if (_args is null)
        {
            return;
        }

        ShowBoardStatus("Loading board…", error: false);
        try
        {
            var snapshot = await Task.Run(() => StoreClient.LoadBoard(_args.StorePath, _args.Project.Id));
            await UiThread.InvokeAsync(DispatcherQueue, () =>
            {
                ApplyBoard(snapshot, reselect: true);
                if (selectInitialTask && !string.IsNullOrEmpty(_args.SelectedTaskId))
                {
                    var task = snapshot.Tasks.FirstOrDefault(task => task.Id == _args.SelectedTaskId);
                    if (task is not null)
                    {
                        SelectTask(task);
                    }

                    _args = new ProjectNavigationArgs
                    {
                        Project = _args.Project,
                        StorePath = _args.StorePath,
                        Tab = ProjectPageTab.Board,
                    };
                }

            });
        }
        catch (Exception error)
        {
            ShowBoardStatus(error.Message, error: true);
        }
    }

    private void ApplyBoard(BoardSnapshot board, bool reselect)
    {
        _board = board;
        _lastDataVersion = board.DataVersion;
        if (Shell?.Session is { } session)
        {
            ApplySessionDisplay(session);
        }

        Shell?.Session.SetBoard(board);
        var selectedId = reselect ? _selectedTask?.Id : null;
        RenderBoardView(board);
        if (!string.IsNullOrEmpty(selectedId))
        {
            var task = board.Tasks.FirstOrDefault(task => task.Id == selectedId);
            if (task is not null)
            {
                SelectTask(task);
            }
        }

        MaybeApplyCapturePrep(board);
    }

    private void MaybeApplyCapturePrep(BoardSnapshot board)
    {
        if (_capturePrepApplied || !CapturePrepEnabled || Shell is null)
        {
            return;
        }

        _capturePrepApplied = true;
        Shell.Session.SetBoardDisplay(true, "all");
        ApplySessionDisplay(Shell.Session);
        RenderBoardView(board);
        var first = board.Tasks.OrderBy(task => task.SortOrder).FirstOrDefault();
        if (first is not null)
        {
            SelectTask(first);
        }
    }

    private void ResetFilterToAll() => _filterKind = BoardFilterKind.All;

    private async Task CreateTaskInLaneAsync(string laneId, string title, bool clearComposer = false, TextBox? laneComposer = null)
    {
        if (_args is null)
        {
            return;
        }

        var trimmed = title.Trim();
        if (trimmed.Length == 0)
        {
            ShowBoardStatus("Enter a task title.", error: true);
            return;
        }

        BeginStoreMutation();
        try
        {
            var snapshot = await Task.Run(() =>
                StoreClient.CreateTask(_args.StorePath, laneId, trimmed));
            await UiThread.InvokeAsync(DispatcherQueue, () =>
            {
                ResetFilterToAll();
                ApplyBoard(snapshot, reselect: false);
                var created = snapshot.Tasks
                    .Where(task => task.LaneId == laneId)
                    .OrderBy(task => task.SortOrder)
                    .FirstOrDefault();
                if (created is not null)
                {
                    SelectTask(created);
                }

                if (laneComposer is not null)
                {
                    laneComposer.Text = string.Empty;
                }

                ShowBoardStatus($"Created {created?.Label(_args.Project.Key) ?? trimmed}.", error: false);
            });
        }
        catch (Exception error)
        {
            ShowBoardStatus(error.Message, error: true);
        }
        finally
        {
            EndStoreMutation();
        }
    }

    private void RenderLanes(BoardSnapshot board)
    {
        ClearDragVisuals();
        LanesHost.Children.Clear();
        _laneStacks.Clear();
        var laneWidth = _laneWidth;
        foreach (var lane in BoardLanes(board))
        {
            var laneTasks = VisibleTasks(board)
                .Where(task => task.LaneId == lane.Id)
                .OrderBy(task => task.SortOrder)
                .ToList();
            var column = new StackPanel { Width = laneWidth, Spacing = 10 };
            var header = new Grid { ColumnDefinitions = { new ColumnDefinition(), new ColumnDefinition { Width = GridLength.Auto } } };
            var titleRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
            titleRow.Children.Add(new Border
            {
                Width = 14,
                Height = 14,
                CornerRadius = new CornerRadius(7),
                Background = LaneAccentBrush(lane.Status),
            });
            titleRow.Children.Add(new TextBlock
            {
                Text = lane.Name,
                FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
                FontSize = 14,
                VerticalAlignment = VerticalAlignment.Center,
                Foreground = TryBrush("OpenBoardPageTextBrush"),
            });
            Grid.SetColumn(titleRow, 0);
            header.Children.Add(titleRow);
            var headerActions = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Spacing = 4,
                VerticalAlignment = VerticalAlignment.Center,
            };
            var countCapsule = new Border
            {
                MinWidth = 22,
                Height = 22,
                Padding = new Thickness(6, 0, 6, 0),
                CornerRadius = new CornerRadius(10),
                Background = TryBrush("OpenBoardComposerBrush")
                    ?? ObTheme.Brush(Windows.UI.Color.FromArgb(40, 60, 50, 90)),
                VerticalAlignment = VerticalAlignment.Center,
                Child = new TextBlock
                {
                    Text = laneTasks.Count.ToString(),
                    FontFamily = new FontFamily("Cascadia Mono"),
                    FontSize = 11,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    Foreground = TryBrush("OpenBoardPageTextBrush"),
                },
            };
            headerActions.Children.Add(countCapsule);
            var menuButton = new Button
            {
                Width = 28,
                Height = 28,
                Padding = new Thickness(0),
                Content = new FontIcon { Glyph = "\uE712", FontSize = 12 },
                Style = (Style)Application.Current.Resources["ObButtonChrome"],
                CornerRadius = new CornerRadius(14),
                Foreground = TryBrush("OpenBoardMutedBrush"),
            };
            headerActions.Children.Add(menuButton);
            Grid.SetColumn(headerActions, 1);
            header.Children.Add(headerActions);
            var laneCopy = lane;
            header.DoubleTapped += async (_, _) => await RenameLaneAsync(laneCopy);
            AttachLaneHeaderMenu(header, laneCopy);
            AttachLaneHeaderMenu(menuButton, laneCopy);
            menuButton.Click += (_, _) => menuButton.ContextFlyout?.ShowAt(menuButton);
            column.Children.Add(header);

            var taskStack = new StackPanel { MinHeight = 120, Spacing = 8 };
            _laneStacks[lane.Id] = taskStack;
            if (laneTasks.Count == 0)
            {
                taskStack.Children.Add(new TextBlock
                {
                    Text = "No tasks",
                    FontSize = 12,
                    Margin = new Thickness(4, 8, 4, 8),
                    Foreground = TryBrush("OpenBoardMutedBrush"),
                });
            }

            foreach (var task in laneTasks)
            {
                taskStack.Children.Add(CreateTaskCard(task));
            }

            var hiddenDone = HiddenDoneTaskCount(board, lane);
            if (hiddenDone > 0)
            {
                taskStack.Children.Add(new TextBlock
                {
                    Text = $"{hiddenDone} older completed hidden",
                    FontSize = 11,
                    Margin = new Thickness(4, 4, 4, 0),
                    Foreground = TryBrush("OpenBoardMutedBrush"),
                    TextWrapping = TextWrapping.WrapWholeWords,
                });
            }

            var laneId = lane.Id;
            var laneInner = new StackPanel { Spacing = 0 };
            laneInner.Children.Add(taskStack);
            laneInner.Children.Add(LaneChrome.BuildComposer(
                laneId,
                async (id, box) => await CreateTaskInLaneAsync(id, box?.Text ?? string.Empty, laneComposer: box)));

            var laneSurface = ObTheme.Brush(ObTheme.LaneColor(_pageTheme));
            column.Children.Add(new Border
            {
                MinHeight = laneTasks.Count == 0 ? 140 : Math.Max(200, Math.Min(420, BoardScroll.ViewportHeight - 96)),
                Padding = new Microsoft.UI.Xaml.Thickness(10, 12, 10, 12),
                Background = laneSurface,
                BorderBrush = TryBrush("OpenBoardCardBorderBrush"),
                BorderThickness = new Microsoft.UI.Xaml.Thickness(1),
                CornerRadius = new Microsoft.UI.Xaml.CornerRadius((int)BoardMetrics.LaneCorner),
                Child = laneInner,
            });
            LanesHost.Children.Add(column);
        }

        AppendAddLaneColumn();
    }

    private void AppendAddLaneColumn()
    {
        var column = new StackPanel { Width = _laneWidth, Spacing = 10, VerticalAlignment = VerticalAlignment.Top };
        var form = new StackPanel { Spacing = 10 };
        form.Children.Add(new TextBlock
        {
            Text = "New lane",
            FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
            FontSize = 14,
            Foreground = TryBrush("OpenBoardPageTextBrush"),
        });
        Border? formCard = null;
        Button? reveal = null;
        var nameBox = new TextBox
        {
            PlaceholderText = "Name",
            Style = (Style)Application.Current.Resources["OpenBoardFieldStyle"],
        };
        var statusBox = new ComboBox
        {
            Style = (Style)Application.Current.Resources["OpenBoardFieldComboStyle"],
            Header = "Type",
        };
        foreach (var value in new[] { ("To do", "todo"), ("In progress", "doing"), ("Done", "done") })
        {
            statusBox.Items.Add(new ComboBoxItem { Content = value.Item1, Tag = value.Item2 });
        }

        statusBox.SelectedIndex = 1;
        var add = new Button
        {
            Content = "Add lane",
            HorizontalAlignment = HorizontalAlignment.Left,
            Style = (Style)Application.Current.Resources["ObAccentButtonStyle"],
        };
        add.Click += async (_, _) =>
        {
            var status = (statusBox.SelectedItem as ComboBoxItem)?.Tag as string ?? "doing";
            await CreateLaneAsync(nameBox.Text.Trim(), status);
        };
        nameBox.KeyDown += async (_, e) =>
        {
            if (e.Key == VirtualKey.Enter)
            {
                var status = (statusBox.SelectedItem as ComboBoxItem)?.Tag as string ?? "doing";
                await CreateLaneAsync(nameBox.Text.Trim(), status);
            }
            else if (e.Key == VirtualKey.Escape)
            {
                nameBox.Text = string.Empty;
                formCard!.Visibility = Visibility.Collapsed;
                reveal!.Visibility = Visibility.Visible;
            }
        };
        form.Children.Add(nameBox);
        form.Children.Add(statusBox);
        form.Children.Add(add);
        formCard = new Border
        {
            Padding = new Thickness(14),
            Background = TryBrush("OpenBoardComposerBrush"),
            BorderBrush = TryBrush("OpenBoardDividerBrush"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius((int)BoardMetrics.LaneCorner),
            Child = form,
            Visibility = Visibility.Collapsed,
        };
        reveal = new Button
        {
            Content = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Spacing = 7,
                Children =
                {
                    new FontIcon { Glyph = "\uE710", FontSize = 12 },
                    new TextBlock { Text = "Add lane", FontWeight = Microsoft.UI.Text.FontWeights.SemiBold },
                },
            },
            Padding = new Thickness(12, 8, 12, 8),
            Style = (Style)Application.Current.Resources["ObSubtleButtonStyle"],
        };
        reveal!.Click += (_, _) =>
        {
            reveal!.Visibility = Visibility.Collapsed;
            formCard!.Visibility = Visibility.Visible;
            nameBox.Focus(FocusState.Programmatic);
        };
        column.Children.Add(reveal!);
        column.Children.Add(formCard!);
        LanesHost.Children.Add(column);
    }

    private void AttachLaneHeaderMenu(UIElement host, LaneSummary lane)
    {
        var flyout = new MenuFlyout();
        var rename = new MenuFlyoutItem { Text = "Rename…" };
        rename.Click += async (_, _) => await RenameLaneAsync(lane);
        flyout.Items.Add(rename);
        if (!lane.Status.Equals("backlog", StringComparison.OrdinalIgnoreCase))
        {
            flyout.Items.Add(new MenuFlyoutSeparator());
            foreach (var (label, status) in new[] { ("To do", "todo"), ("In progress", "doing"), ("Done", "done") })
            {
                var item = new MenuFlyoutItem { Text = label, Tag = status };
                item.Click += async (_, _) => await SetLaneStatusAsync(lane.Id, (string)item.Tag!);
                flyout.Items.Add(item);
            }

            flyout.Items.Add(new MenuFlyoutSeparator());
            var moveLeft = new MenuFlyoutItem { Text = "Move left" };
            moveLeft.Click += async (_, _) => await MoveLaneOrderAsync(lane.Id, -1);
            var moveRight = new MenuFlyoutItem { Text = "Move right" };
            moveRight.Click += async (_, _) => await MoveLaneOrderAsync(lane.Id, 1);
            flyout.Items.Add(moveLeft);
            flyout.Items.Add(moveRight);
            var delete = new MenuFlyoutItem { Text = "Delete lane…" };
            delete.Click += async (_, _) => await DeleteLaneAsync(lane);
            flyout.Items.Add(delete);
        }

        host.ContextFlyout = flyout;
    }

    private async Task SetLaneStatusAsync(string laneId, string status)
    {
        if (_args is null)
        {
            return;
        }

        try
        {
            BeginStoreMutation();
            var snapshot = await Task.Run(() =>
                StoreClient.SetLaneStatus(_args.StorePath, _args.Project.Id, laneId, status));
            await UiThread.InvokeAsync(DispatcherQueue, () => ApplyBoard(snapshot, reselect: false));
        }
        catch (Exception error)
        {
            ShowBoardStatus(error.Message, error: true);
        }
        finally
        {
            EndStoreMutation();
        }
    }

    private async Task MoveLaneOrderAsync(string laneId, int delta)
    {
        if (_args is null || _board is null)
        {
            return;
        }

        var lanes = _board.Lanes.OrderBy(item => item.SortOrder).ToList();
        var index = lanes.FindIndex(item => item.Id == laneId);
        if (index < 0)
        {
            return;
        }

        var target = index + delta;
        if (target < 0 || target >= lanes.Count)
        {
            return;
        }

        try
        {
            BeginStoreMutation();
            var snapshot = await Task.Run(() =>
                StoreClient.MoveLane(_args.StorePath, _args.Project.Id, laneId, (uint)target));
            await UiThread.InvokeAsync(DispatcherQueue, () => ApplyBoard(snapshot, reselect: false));
        }
        catch (Exception error)
        {
            ShowBoardStatus(error.Message, error: true);
        }
        finally
        {
            EndStoreMutation();
        }
    }

    private async Task DeleteLaneAsync(LaneSummary lane)
    {
        if (_args is null || _board is null)
        {
            return;
        }

        var fallback = _board.Lanes
            .Where(item => item.Id != lane.Id)
            .OrderBy(item => item.SortOrder)
            .FirstOrDefault();
        if (fallback is null)
        {
            ShowBoardStatus("Cannot delete the only lane.", error: true);
            return;
        }

        var dialog = new ContentDialog
        {
            Title = "Delete lane",
            Content = $"Move tasks from “{lane.Name}” to “{fallback.Name}” and delete the lane?",
            PrimaryButtonText = "Delete",
            CloseButtonText = "Cancel",
            DefaultButton = ContentDialogButton.Close,
            XamlRoot = XamlRoot,
        };
        if (await ShellDialogs.ShowAsync(dialog) != ContentDialogResult.Primary)
        {
            return;
        }

        try
        {
            BeginStoreMutation();
            var snapshot = await Task.Run(() =>
                StoreClient.DeleteLane(_args.StorePath, _args.Project.Id, lane.Id, fallback.Id));
            await UiThread.InvokeAsync(DispatcherQueue, () => ApplyBoard(snapshot, reselect: false));
        }
        catch (Exception error)
        {
            ShowBoardStatus(error.Message, error: true);
        }
        finally
        {
            EndStoreMutation();
        }
    }

    private async Task CreateLaneAsync(string name, string status = "doing")
    {
        if (_args is null || name.Length == 0)
        {
            return;
        }

        try
        {
            BeginStoreMutation();
            var snapshot = await Task.Run(() =>
                StoreClient.CreateLane(_args.StorePath, _args.Project.Id, name, status));
            await UiThread.InvokeAsync(DispatcherQueue, () => ApplyBoard(snapshot, reselect: false));
        }
        catch (Exception error)
        {
            ShowBoardStatus(error.Message, error: true);
        }
        finally
        {
            EndStoreMutation();
        }
    }

    private async Task RenameLaneAsync(LaneSummary lane)
    {
        if (_args is null)
        {
            return;
        }

        var box = new TextBox { Text = lane.Name };
        var dialog = new ContentDialog
        {
            Title = "Rename lane",
            Content = box,
            PrimaryButtonText = "Save",
            CloseButtonText = "Cancel",
            DefaultButton = ContentDialogButton.Primary,
            XamlRoot = XamlRoot,
        };
        var result = await ShellDialogs.ShowAsync(dialog);
        if (result != ContentDialogResult.Primary)
        {
            return;
        }

        var name = box.Text.Trim();
        if (name.Length == 0)
        {
            return;
        }

        try
        {
            BeginStoreMutation();
            var snapshot = await Task.Run(() =>
                StoreClient.RenameLane(_args.StorePath, _args.Project.Id, lane.Id, name));
            await UiThread.InvokeAsync(DispatcherQueue, () => ApplyBoard(snapshot, reselect: false));
        }
        catch (Exception error)
        {
            ShowBoardStatus(error.Message, error: true);
        }
        finally
        {
            EndStoreMutation();
        }
    }

    private void SelectTask(TaskSummary task)
    {
        _selectedTask = task;
        _highlightedTaskId = task.Id;
        UpdateCardHighlights();
        Shell?.Session.SelectTask(task);
    }

    private void ClearTaskSelection()
    {
        _selectedTask = null;
        _highlightedTaskId = null;
        UpdateCardHighlights();
        Shell?.Session.SelectTask(null);
        BoardStatusText.Text = string.Empty;
    }

    private async Task MarkSelectedDoneAsync()
    {
        if (_args is null || _selectedTask is null)
        {
            return;
        }

        try
        {
            var snapshot = await Task.Run(() =>
                StoreClient.MarkDone(_args.StorePath, _args.Project.Id, _selectedTask.Id));
            await UiThread.InvokeAsync(DispatcherQueue, () =>
            {
                ClearTaskSelection();
                ApplyBoard(snapshot, reselect: false);
            });
        }
        catch (Exception error)
        {
            ShowBoardStatus(error.Message, error: true);
        }
    }

    private async Task RunBoardPaletteCommandAsync(string id)
    {
        switch (id)
        {
            case "projects":
                (App.MainWindowInstance as MainWindow)?.ShowHome();
                break;
            case "new-task":
                if (App.MainWindowInstance is MainWindow newTaskShell)
                {
                    await newTaskShell.ShowNewTaskDialogAsync();
                }

                break;
            case "archived":
                await ShowArchivedTasksAsync();
                break;
            case "refresh-board":
                await ReloadBoardAsync();
                break;
            case "project-picker":
                if (App.MainWindowInstance is MainWindow shell)
                {
                    await shell.ShowProjectPickerAsync();
                }

                break;
            case "theme":
                if (App.MainWindowInstance is MainWindow themeShell)
                {
                    await themeShell.OpenThemeEditorAsync();
                }

                break;
            case "project-settings":
                if (App.MainWindowInstance is MainWindow settingsShell)
                {
                    await settingsShell.OpenProjectSettingsAsync();
                }

                break;
        }
    }

    private async Task ShowArchivedTasksAsync()
    {
        if (_args is null)
        {
            return;
        }

        var dialog = new ArchivedTasksDialog(_args.StorePath, _args.Project.Id, _args.Project.Key)
        {
            XamlRoot = XamlRoot,
        };
        var result = await ShellDialogs.ShowAsync(dialog);
        if (result != ContentDialogResult.Primary || string.IsNullOrEmpty(dialog.RestoredTaskId))
        {
            return;
        }

        try
        {
            var snapshot = await Task.Run(() =>
                StoreClient.RestoreTask(_args.StorePath, _args.Project.Id, dialog.RestoredTaskId!));
            await UiThread.InvokeAsync(DispatcherQueue, () =>
            {
                ResetFilterToAll();
                ApplyBoard(snapshot, reselect: false);
                var task = snapshot.Tasks.FirstOrDefault(task => task.Id == dialog.RestoredTaskId);
                if (task is not null)
                {
                    SelectTask(task);
                }

                ShowBoardStatus("Task restored.", error: false);
            });
        }
        catch (Exception error)
        {
            ShowBoardStatus(error.Message, error: true);
        }
    }

    private async Task OpenSearchHitAsync(SearchHit hit)
    {
        if (_args is null)
        {
            return;
        }

        if (hit.ProjectId == _args.Project.Id)
        {
            if (hit.TaskId is not null)
            {
                var task = _board?.Tasks.FirstOrDefault(task => task.Id == hit.TaskId);
                if (task is not null)
                {
                    SelectTask(task);
                }
            }

            return;
        }

        var projects = await Task.Run(() => StoreClient.LoadProjects(_args.StorePath));
        var project = projects.FirstOrDefault(project => project.Id == hit.ProjectId);
        if (project is null)
        {
            return;
        }

        (App.MainWindowInstance as MainWindow)?.OpenProject(project, hit.TaskId);
    }

    public void SyncChromeFromShell(ElementTheme windowTheme) => RefreshPageTheme();

    private void RefreshPageTheme()
    {
        if (_args is null)
        {
            return;
        }

        var windowTheme = Shell?.WindowElementTheme ?? ActualTheme;
        _pageTheme = ObTheme.PageChromeTheme(_args.Project, windowTheme);
        RequestedTheme = _pageTheme;
        ObChrome.ApplyPageResources(_pageTheme);
        if (_board is not null)
        {
            RenderBoardView(_board);
        }
    }

    private IEnumerable<TaskSummary> VisibleTasks(BoardSnapshot board)
    {
        var doneLanes = board.Lanes
            .Where(lane => lane.Status.Equals("done", StringComparison.OrdinalIgnoreCase))
            .Select(lane => lane.Id)
            .ToHashSet();
        IEnumerable<TaskSummary> tasks = _filterKind switch
        {
            BoardFilterKind.HideDone => board.Tasks.Where(task => !doneLanes.Contains(task.LaneId)),
            BoardFilterKind.HighPriority => board.Tasks.Where(task =>
                task.Priority.Equals("high", StringComparison.OrdinalIgnoreCase)
                || task.Priority.Equals("urgent", StringComparison.OrdinalIgnoreCase)),
            BoardFilterKind.DueSoon => board.Tasks.Where(IsDueWithinWeek),
            _ => board.Tasks,
        };
        if (!string.IsNullOrEmpty(_moduleFilterId))
        {
            tasks = tasks.Where(task => task.ModuleId == _moduleFilterId);
        }

        if (!string.IsNullOrEmpty(_labelFilterId))
        {
            tasks = tasks.Where(task => task.LabelIds.Contains(_labelFilterId));
        }

        return tasks.Where(task => PassesDoneWindow(board, task));
    }

    private static IEnumerable<LaneSummary> BoardLanes(BoardSnapshot board)
    {
        var lanes = board.Lanes.OrderBy(lane => lane.SortOrder);
        if (AppPreferences.ShowBacklogColumn)
        {
            return lanes;
        }

        return lanes.Where(lane => !lane.Status.Equals("backlog", StringComparison.OrdinalIgnoreCase));
    }

    private static int HiddenDoneTaskCount(BoardSnapshot board, LaneSummary lane)
    {
        if (!lane.Status.Equals("done", StringComparison.OrdinalIgnoreCase))
        {
            return 0;
        }

        var cutoff = AppPreferences.DoneCutoffUtcMillis();
        if (cutoff is null)
        {
            return 0;
        }

        return board.Tasks.Count(task =>
            task.LaneId == lane.Id
            && task.CompletedAt is not null
            && task.CompletedAt < cutoff);
    }

    private static bool PassesDoneWindow(BoardSnapshot board, TaskSummary task)
    {
        var lane = board.Lanes.FirstOrDefault(lane => lane.Id == task.LaneId);
        if (lane is null || !lane.Status.Equals("done", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        var cutoff = AppPreferences.DoneCutoffUtcMillis();
        if (cutoff is null)
        {
            return true;
        }

        if (task.CompletedAt is null)
        {
            return true;
        }

        return task.CompletedAt >= cutoff;
    }

    private static bool IsDueWithinWeek(TaskSummary task)
    {
        if (string.IsNullOrEmpty(task.DueDate) || !DateOnly.TryParse(task.DueDate, out var due))
        {
            return false;
        }

        var today = DateOnly.FromDateTime(DateTime.Today);
        return due >= today && due <= today.AddDays(7);
    }

    private void RenderBoardView(BoardSnapshot board)
    {
        ShowScopeFilterStatus();
        var visibleCount = VisibleTasks(board).Count();
        UpdateEmptyState(board, visibleCount);
        if (_listView)
        {
            LanesHost.Visibility = Visibility.Collapsed;
            ListHost.Visibility = Visibility.Visible;
            BoardScroll.HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;
            RenderList(board);
        }
        else
        {
            LanesHost.Visibility = Visibility.Visible;
            ListHost.Visibility = Visibility.Collapsed;
            BoardScroll.HorizontalScrollBarVisibility = ScrollBarVisibility.Auto;
            RenderLanes(board);
        }

        RebuildVisibleTaskOrder(board);

        var scoped = !string.IsNullOrEmpty(_moduleFilterId) || !string.IsNullOrEmpty(_labelFilterId);
        if (scoped)
        {
            ShowBoardStatus(
                visibleCount == 0
                    ? "No tasks in this scope"
                    : $"{visibleCount} task{(visibleCount == 1 ? "" : "s")} in scope",
                error: false);
        }
        else
        {
            ShowBoardStatus($"{visibleCount} on board · {board.Tasks.Count} total", error: false);
        }
    }

    private void UpdateEmptyState(BoardSnapshot board, int visibleCount)
    {
        if (visibleCount > 0)
        {
            EmptyState.Visibility = Visibility.Collapsed;
            BoardScroll.Visibility = Visibility.Visible;
            BoardStatusText.Visibility = Visibility.Visible;
            return;
        }

        BoardScroll.Visibility = Visibility.Collapsed;
        EmptyState.Visibility = Visibility.Visible;
        if (board.Tasks.Count == 0)
        {
            EmptyStateTitle.Text = "No work items yet";
            EmptyStateMessage.Text = "Create your first task on this board. You can drag it between lanes later.";
            EmptyStateAddButton.Visibility = Visibility.Visible;
            return;
        }

        var filtered = _filterKind != BoardFilterKind.All
            || !string.IsNullOrEmpty(_moduleFilterId)
            || !string.IsNullOrEmpty(_labelFilterId);
        EmptyStateTitle.Text = filtered ? "No tasks match" : "Nothing in view";
        EmptyStateMessage.Text = filtered
            ? "Try a different filter or clear the module/label scope."
            : "All tasks are hidden by the current filter.";
        EmptyStateAddButton.Visibility = filtered ? Visibility.Collapsed : Visibility.Visible;
        BoardStatusText.Visibility = Visibility.Collapsed;
    }

    private void RenderList(BoardSnapshot board)
    {
        ClearDragVisuals();
        ListHost.Children.Clear();
        _laneStacks.Clear();
        foreach (var lane in BoardLanes(board))
        {
            var laneTasks = VisibleTasks(board)
                .Where(task => task.LaneId == lane.Id)
                .OrderBy(task => task.SortOrder)
                .ToList();
            if (laneTasks.Count == 0)
            {
                continue;
            }

            var taskStack = new StackPanel { Spacing = 8, Margin = new Thickness(0, 0, 0, 4) };
            _laneStacks[lane.Id] = taskStack;

            var laneHeader = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Margin = new Thickness(0, 12, 0, 6) };
            laneHeader.Children.Add(new Border
            {
                Width = 3,
                Height = 14,
                CornerRadius = new CornerRadius(2),
                Background = LaneAccentBrush(lane.Status),
                VerticalAlignment = VerticalAlignment.Center,
            });
            laneHeader.Children.Add(new TextBlock
            {
                Text = lane.Name,
                FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
                Foreground = TryBrush("OpenBoardPageTextBrush"),
                VerticalAlignment = VerticalAlignment.Center,
            });
            laneHeader.Children.Add(new TextBlock
            {
                Text = laneTasks.Count.ToString(),
                FontFamily = new FontFamily("Cascadia Mono"),
                FontSize = 11,
                Foreground = TryBrush("OpenBoardMutedBrush"),
                VerticalAlignment = VerticalAlignment.Center,
            });
            ListHost.Children.Add(laneHeader);
            foreach (var task in laneTasks)
            {
                taskStack.Children.Add(CreateListRow(task));
            }

            ListHost.Children.Add(taskStack);
        }
    }

    private void UpdateCardHighlights()
    {
        foreach (var stack in _laneStacks.Values)
        {
            foreach (var child in stack.Children)
            {
                if (child is Border card && card.Tag is TaskSummary task)
                {
                    StyleTaskCard(card, task.Id == _highlightedTaskId);
                }
            }
        }
    }

    private static Brush? TryBrush(string key) =>
        Application.Current.Resources.TryGetValue(key, out var value) ? value as Brush : null;

    private static Brush LaneAccentBrush(string status)
    {
        var key = status.ToLowerInvariant() switch
        {
            "backlog" => "LaneAccentBacklogBrush",
            "todo" => "LaneAccentTodoBrush",
            "doing" => "LaneAccentDoingBrush",
            "done" => "LaneAccentDoneBrush",
            _ => "LaneAccentTodoBrush",
        };
        return TryBrush(key) ?? new SolidColorBrush(Colors.SteelBlue);
    }

    private void ShowScopeFilterStatus()
    {
        var visibleCount = _board is null ? 0 : VisibleTasks(_board).Count();
        if (!string.IsNullOrEmpty(_moduleFilterId) && _projectContext is not null)
        {
            var name = _projectContext.Modules.FirstOrDefault(m => m.Id == _moduleFilterId)?.Name ?? "module";
            ScopeBannerText.Text = visibleCount == 0
                ? $"Module · {name}"
                : $"Module · {name} · {visibleCount} task{(visibleCount == 1 ? "" : "s")}";
            ScopeBanner.Visibility = Visibility.Visible;
            return;
        }

        if (!string.IsNullOrEmpty(_labelFilterId) && _projectContext is not null)
        {
            var name = _projectContext.Labels.FirstOrDefault(l => l.Id == _labelFilterId)?.Name ?? "label";
            ScopeBannerText.Text = visibleCount == 0
                ? $"Label · {name}"
                : $"Label · {name} · {visibleCount} task{(visibleCount == 1 ? "" : "s")}";
            ScopeBanner.Visibility = Visibility.Visible;
            return;
        }

        ScopeBanner.Visibility = Visibility.Collapsed;
    }

    private void OnClearScopeClick(object sender, RoutedEventArgs e)
    {
        Shell?.Session.ClearBoardScope();
        _ = Shell?.ReloadSidebarPinsAsync();
        _moduleFilterId = null;
        _labelFilterId = null;
        if (_board is not null)
        {
            RenderBoardView(_board);
        }
    }

    private void ShowBoardStatus(string message, bool error)
    {
        BoardStatusText.Text = message;
        BoardStatusText.Foreground = error
            ? new SolidColorBrush(Microsoft.UI.Colors.IndianRed)
            : (TryBrush("OpenBoardMutedBrush") ?? new SolidColorBrush(Microsoft.UI.Colors.Gray));
    }

    private void BeginStoreMutation() => Shell?.Session.PushDeferRefresh();

    private void EndStoreMutation() => Shell?.Session.PopDeferRefresh();

}