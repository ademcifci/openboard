using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using OpenBoard.Core;
using OpenBoard_Win.Design;
using Windows.System;
using Windows.UI;

namespace OpenBoard_Win;

public sealed partial class MainWindow : Window
{
    private string _storePath = string.Empty;
    private ProjectSummary? _activeProject;
    private ProjectPageTab _activeTab = ProjectPageTab.Board;
    private List<ProjectSummary> _projects = [];
    private readonly List<KeyboardAccelerator> _projectJumpAccelerators = [];
    private bool _shellStarted;
    private bool _sidebarVisible = true;
    private bool _spaceComposerOpen;
    private int _sidebarBuildSerial;
    private Microsoft.UI.Xaml.DispatcherTimer? _storePollTimer;
    private bool _storePollBusy;

    public AppSession Session { get; } = new();

    public string StorePath => _storePath;
    public ProjectSummary? ActiveProject => _activeProject;

    /// <summary>Light/dark chrome for the page card and form dialogs (matches project theme).</summary>
    public ElementTheme CurrentPageChromeTheme =>
        ObTheme.PageChromeTheme(_activeProject, ObTheme.ResolveWindowTheme(RootGrid.ActualTheme));

    public ElementTheme WindowElementTheme => RootGrid.ActualTheme;

    internal void ApplyWindowAppearance(ElementTheme elementTheme)
    {
        RootGrid.RequestedTheme = elementTheme;
        ApplyProjectTheme(_activeProject);
        RefreshNavigationChrome();
    }

    private bool _refreshingNavigationChrome;

    internal void RefreshNavigationChrome()
    {
        if (_refreshingNavigationChrome)
        {
            return;
        }

        _refreshingNavigationChrome = true;
        try
        {
            RefreshNavigationChromeCore();
        }
        finally
        {
            _refreshingNavigationChrome = false;
        }
    }

    private void RefreshNavigationChromeCore()
    {
        var windowTheme = RootGrid.ActualTheme;
        RefreshTaskPanelTheme();
        if (RootFrame.Content is MainPage home)
        {
            home.SyncChromeFromShell(windowTheme);
        }
        else if (RootFrame.Content is ProjectPage project)
        {
            project.SyncChromeFromShell(windowTheme);
        }

        if (TaskPanelFrame.Content is TaskPanelPage panel)
        {
            panel.SyncChromeFromShell(windowTheme);
        }

        ShellDialogs.RefreshOpenDialog();
    }

    internal void RefreshTaskPanelTheme()
    {
        var theme = ObTheme.PageChromeTheme(_activeProject, RootGrid.ActualTheme);
        TaskPanelHost.RequestedTheme = theme;
        TaskPanelFrame.RequestedTheme = theme;
        ObChrome.ApplyTaskPanelChrome(TaskPanelCard, _activeProject, RootGrid.ActualTheme);
    }

    public MainWindow()
    {
        InitializeComponent();
        App.MainWindowInstance = this;

        ExtendsContentIntoTitleBar = true;
        SetTitleBar(AppTitleBar);

        AppWindow.SetIcon("Assets/AppIcon.ico");
        AppWindow.Resize(new Windows.Graphics.SizeInt32(1320, 840));

        var search = new KeyboardAccelerator { Key = VirtualKey.K, Modifiers = VirtualKeyModifiers.Control };
        search.Invoked += (_, _) => { _ = ShowPaletteAsync(); return; };
        RootGrid.KeyboardAccelerators.Add(search);

        var newTask = new KeyboardAccelerator { Key = VirtualKey.N, Modifiers = VirtualKeyModifiers.Control };
        newTask.Invoked += (_, _) => { App.RequestNewTask(); return; };
        RootGrid.KeyboardAccelerators.Add(newTask);

        var projectList = new KeyboardAccelerator { Key = VirtualKey.P, Modifiers = VirtualKeyModifiers.Control };
        projectList.Invoked += (_, _) => { _ = ShowProjectPickerAsync(); return; };
        RootGrid.KeyboardAccelerators.Add(projectList);

        var escape = new KeyboardAccelerator { Key = VirtualKey.Escape };
        escape.Invoked += (_, _) =>
        {
            if (ShellDialogs.IsDialogOpen)
            {
                return;
            }

            if (_spaceComposerOpen)
            {
                HideSpaceComposer();
                return;
            }

            if (Session.SelectedTask is not null)
            {
                Session.SelectTask(null);
            }

            return;
        };
        RootGrid.KeyboardAccelerators.Add(escape);

        var openTask = new KeyboardAccelerator { Key = VirtualKey.O, Modifiers = VirtualKeyModifiers.Control };
        openTask.Invoked += (_, _) =>
        {
            _ = ShowTaskEditorAsync();
            return;
        };
        RootGrid.KeyboardAccelerators.Add(openTask);

        AddTabAccelerator(VirtualKey.Number1, ProjectPageTab.Overview);
        AddTabAccelerator(VirtualKey.Number2, ProjectPageTab.Board);
        AddTabAccelerator(VirtualKey.Number3, ProjectPageTab.Modules);
        AddTabAccelerator(VirtualKey.Number4, ProjectPageTab.Labels);

        var hideSidebar = new KeyboardAccelerator { Key = VirtualKey.S, Modifiers = VirtualKeyModifiers.Control };
        hideSidebar.Invoked += (_, _) =>
        {
            ToggleSidebar();
            return;
        };
        RootGrid.KeyboardAccelerators.Add(hideSidebar);

        var nextSpace = new KeyboardAccelerator { Key = VirtualKey.Tab, Modifiers = VirtualKeyModifiers.Control };
        nextSpace.Invoked += (_, _) =>
        {
            CycleProject(1);
            return;
        };
        RootGrid.KeyboardAccelerators.Add(nextSpace);

        var prevSpace = new KeyboardAccelerator
        {
            Key = VirtualKey.Tab,
            Modifiers = VirtualKeyModifiers.Control | VirtualKeyModifiers.Shift,
        };
        prevSpace.Invoked += (_, _) =>
        {
            CycleProject(-1);
            return;
        };
        RootGrid.KeyboardAccelerators.Add(prevSpace);

        var newProject = new KeyboardAccelerator
        {
            Key = VirtualKey.N,
            Modifiers = VirtualKeyModifiers.Control | VirtualKeyModifiers.Shift,
        };
        newProject.Invoked += (_, _) =>
        {
            FocusNewProjectComposer();
            return;
        };
        RootGrid.KeyboardAccelerators.Add(newProject);

        var homeKey = new KeyboardAccelerator { Key = VirtualKey.Number0, Modifiers = VirtualKeyModifiers.Control };
        homeKey.Invoked += (_, _) =>
        {
            ShowHome();
            return;
        };
        RootGrid.KeyboardAccelerators.Add(homeKey);

        AddShellAccelerator(VirtualKey.I, VirtualKeyModifiers.Control | VirtualKeyModifiers.Shift, () => _ = ImportDataAsync());
        AddShellAccelerator(VirtualKey.E, VirtualKeyModifiers.Control | VirtualKeyModifiers.Shift, () => _ = ExportAllDataAsync());
        AddShellAccelerator(VirtualKey.F, VirtualKeyModifiers.Control | VirtualKeyModifiers.Menu, () =>
        {
            TogglePageFrame();
            SyncPageFrameMenuLabel();
        });
        AddShellAccelerator(VirtualKey.P, VirtualKeyModifiers.Control | VirtualKeyModifiers.Menu, () => _ = ShowManageProjectsAsync());
        AddShellAccelerator(VirtualKey.T, VirtualKeyModifiers.Control | VirtualKeyModifiers.Shift, () => _ = OpenThemeEditorAsync());
        AddShellAccelerator(VirtualKey.Left, VirtualKeyModifiers.Control | VirtualKeyModifiers.Menu, () => CycleProject(-1));
        AddShellAccelerator(VirtualKey.Right, VirtualKeyModifiers.Control | VirtualKeyModifiers.Menu, () => CycleProject(1));
        AddShellAccelerator(VirtualKey.I, VirtualKeyModifiers.Control | VirtualKeyModifiers.Menu, () => _ = OpenChangeIconAsync());
        AddShellAccelerator(VirtualKey.R, VirtualKeyModifiers.Control | VirtualKeyModifiers.Menu, () => _ = BeginRenameProjectAsync());
        AddShellAccelerator((VirtualKey)0xDD, VirtualKeyModifiers.None, () =>
        {
            if (Session.SelectedTask is not null)
            {
                _ = NudgeSelectedTaskLaneAsync(1);
            }
        });
        AddShellAccelerator((VirtualKey)0xDB, VirtualKeyModifiers.None, () =>
        {
            if (Session.SelectedTask is not null)
            {
                _ = NudgeSelectedTaskLaneAsync(-1);
            }
        });

        Session.Changed += OnSessionChanged;
        RootGrid.ActualThemeChanged += (_, _) =>
        {
            ApplyProjectTheme(_activeProject);
            RebuildSidebarNav();
            RefreshSidebarProjects();
            RefreshNavigationChrome();
        };
        RootGrid.SizeChanged += (_, _) => UpdateTaskPanelWidth();
        RootGrid.Loaded += async (_, _) => await StartShellAsync();

        _storePollTimer = new Microsoft.UI.Xaml.DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _storePollTimer.Tick += OnStorePollTick;
        Closed += (_, _) =>
        {
            App.SearchRequested -= OnSearchRequested;
            App.NewTaskRequested -= OnGlobalNewTaskRequested;
        };
    }

    private string? _inspectorReturnTaskId;

    private void OnSessionChanged()
    {
        var open = Session.SelectedTask is not null && Session.Project is not null;
        if (open)
        {
            _inspectorReturnTaskId = Session.SelectedTask?.Id;
        }

        TaskPanelHost.Visibility = open ? Visibility.Visible : Visibility.Collapsed;
        TaskPanelHost.RequestedTheme = ObTheme.PageChromeTheme(_activeProject, RootGrid.ActualTheme);
        TaskPanelFrame.RequestedTheme = TaskPanelHost.RequestedTheme;
        if (open)
        {
            UpdateTaskPanelWidth();
        }
        else
        {
            TaskPanelColumn.Width = new GridLength(0);
            TaskPanelColumn.MinWidth = 0;
            InspectorScrim.Visibility = Visibility.Collapsed;
            RestoreDockedInspectorLayout();
            SetContentHostColumnSpan(dockedInspector: false);
            var returnId = _inspectorReturnTaskId;
            _inspectorReturnTaskId = null;
            if (!string.IsNullOrEmpty(returnId) && TryGetBoardPage(out var boardPage))
            {
                boardPage.BringTaskIntoView(returnId);
            }
        }

        ApplyTaskPanelChrome();
        if (!open)
        {
            return;
        }

        if (TaskPanelFrame.Content is TaskPanelPage panel)
        {
            panel.ReloadFromSession();
            return;
        }

        TaskPanelFrame.Navigate(typeof(TaskPanelPage));
    }

    public void FocusNewProjectComposer()
    {
        if (!_sidebarVisible)
        {
            ToggleSidebar();
        }

        ShowSpaceComposer();
        NewProjectBox.Focus(FocusState.Programmatic);
    }

    private void OnNewSpaceRevealClick(object sender, RoutedEventArgs e) => ShowSpaceComposer();

    private void ShowSpaceComposer()
    {
        _spaceComposerOpen = true;
        NewSpaceRevealButton.Visibility = Visibility.Collapsed;
        SpacesComposerRow.Visibility = Visibility.Visible;
    }

    private void HideSpaceComposer()
    {
        _spaceComposerOpen = false;
        NewProjectBox.Text = string.Empty;
        if (_activeProject is null)
        {
            NewSpaceRevealButton.Visibility = Visibility.Visible;
        }

        SpacesComposerRow.Visibility = Visibility.Collapsed;
    }

    private void ToggleSidebar()
    {
        _sidebarVisible = !_sidebarVisible;
        if (_sidebarVisible)
        {
            SidebarColumn.Width = new GridLength((double)Application.Current.Resources["ShellSidebarWidth"]);
            SidebarColumn.MinWidth = 0;
            SidebarHost.Visibility = Visibility.Visible;
            SidebarEdge.Visibility = Visibility.Visible;
        }
        else
        {
            SidebarColumn.Width = new GridLength(0);
            SidebarColumn.MinWidth = 0;
            SidebarHost.Visibility = Visibility.Collapsed;
            SidebarEdge.Visibility = Visibility.Collapsed;
        }

        UpdateTaskPanelWidth();
    }

    private void OnInspectorScrimTapped(object sender, TappedRoutedEventArgs e) =>
        Session.SelectTask(null);

    private void RestoreDockedInspectorLayout()
    {
        TaskPanelHost.ClearValue(FrameworkElement.WidthProperty);
        TaskPanelHost.HorizontalAlignment = HorizontalAlignment.Stretch;
        Grid.SetColumn(TaskPanelHost, 2);
        Grid.SetColumnSpan(TaskPanelHost, 1);
        TaskPanelHost.Margin = new Thickness(0, 6, 12, 12);
    }

    private void UpdateTaskPanelWidth()
    {
        if (Session.SelectedTask is null || Session.Project is null)
        {
            return;
        }

        var total = RootGrid.ActualWidth;
        if (total < 100)
        {
            return;
        }

        var sidebar = _sidebarVisible ? 248.0 : 0.0;
        var content = Math.Max(360, total - sidebar);
        var panel = Math.Clamp(content * 0.3, 280, 380);
        var overlay = content < 720 || content - panel < 420;
        if (overlay)
        {
            TaskPanelColumn.Width = new GridLength(0);
            TaskPanelColumn.MinWidth = 0;
            SetContentHostColumnSpan(dockedInspector: false);
            InspectorScrim.Visibility = Visibility.Visible;
            Grid.SetColumn(TaskPanelHost, 1);
            Grid.SetColumnSpan(TaskPanelHost, 1);
            TaskPanelHost.HorizontalAlignment = HorizontalAlignment.Right;
            TaskPanelHost.Width = Math.Clamp(Math.Min(380, content - 24), 280, 380);
            TaskPanelHost.Margin = new Thickness(0, 6, 16, 12);
            TaskPanelCard.Margin = new Thickness(0, 0, 0, 0);
            return;
        }

        InspectorScrim.Visibility = Visibility.Collapsed;
        RestoreDockedInspectorLayout();
        TaskPanelColumn.Width = new GridLength(panel);
        TaskPanelColumn.MinWidth = 260;
        SetContentHostColumnSpan(dockedInspector: true);
    }

    private void SetContentHostColumnSpan(bool dockedInspector) =>
        Grid.SetColumnSpan(ContentHost, dockedInspector ? 1 : 2);

    private async void OnStorePollTick(object? sender, object e)
    {
        if (_activeProject is null || string.IsNullOrEmpty(_storePath) || _storePollBusy)
        {
            return;
        }

        if (Session.ShouldDeferExternalRefresh())
        {
            return;
        }

        _storePollBusy = true;
        try
        {
            var projectId = _activeProject.Id;
            var path = _storePath;
            var snapshot = await Task.Run(() => StoreClient.LoadBoard(path, projectId));
            await UiThread.InvokeAsync(DispatcherQueue, () =>
            {
                if (_activeProject?.Id != projectId)
                {
                    return;
                }

                Session.TryApplyExternalBoard(snapshot);
            });
        }
        catch
        {
            // Transient poll errors are ignored.
        }
        finally
        {
            _storePollBusy = false;
        }
    }

    private void StartStorePoll() => _storePollTimer?.Start();

    private void StopStorePoll() => _storePollTimer?.Stop();

    private void CycleProject(int delta)
    {
        if (_projects.Count == 0)
        {
            return;
        }

        if (_activeProject is null)
        {
            OpenProject(_projects[0]);
            return;
        }

        var index = _projects.FindIndex(project => project.Id == _activeProject.Id);
        if (index < 0)
        {
            return;
        }

        var next = (index + delta + _projects.Count) % _projects.Count;
        OpenProject(_projects[next], tab: _activeTab);
    }

    private void SetSpacesChromeVisible(bool home)
    {
        SpacesHeaderRow.Visibility = home ? Visibility.Visible : Visibility.Collapsed;
        SidebarProjects.Visibility = home ? Visibility.Visible : Visibility.Collapsed;
        if (home)
        {
            SpacesComposerRow.Visibility = _spaceComposerOpen ? Visibility.Visible : Visibility.Collapsed;
            NewSpaceRevealButton.Visibility = _spaceComposerOpen ? Visibility.Collapsed : Visibility.Visible;
        }
        else
        {
            SpacesComposerRow.Visibility = Visibility.Collapsed;
            NewSpaceRevealButton.Visibility = Visibility.Collapsed;
            _spaceComposerOpen = false;
        }
        ProjectNavHost.Visibility = home ? Visibility.Collapsed : Visibility.Visible;
        SpaceDotsHost.Visibility = home ? Visibility.Collapsed : Visibility.Visible;
    }

    private void ApplyTaskPanelChrome() =>
        ObChrome.ApplyTaskPanelChrome(TaskPanelCard, _activeProject, RootGrid.ActualTheme);

    private async Task StartShellAsync()
    {
        if (_shellStarted)
        {
            return;
        }

        _shellStarted = true;
        App.SearchRequested += OnSearchRequested;
        App.NewTaskRequested += OnGlobalNewTaskRequested;
        try
        {
            _storePath = StoreClient.DefaultStorePath();
            ApplyProjectTheme(null);
            SyncPageFrameMenuLabel();
            SetSpacesChromeVisible(home: true);
            await ReloadProjectsAsync();
            RebuildGoToProjectMenu();
            RebuildSidebarNav();
            if (NavigationSelfTestEnabled)
            {
                await RunNavigationSelfTestAsync();
                return;
            }

            NavigateAfterProjectsLoaded();
        }
        catch (Exception error)
        {
            try
            {
                var log = global::System.IO.Path.Combine(global::System.IO.Path.GetTempPath(), "OpenBoard-win-crash.log");
                global::System.IO.File.AppendAllText(log, $"{DateTimeOffset.Now:u} StartShellAsync: {error}\n\n");
            }
            catch
            {
                // Best-effort only.
            }

            RootFrame.Navigate(typeof(MainPage));
        }
    }

    private void NavigateAfterProjectsLoaded()
    {
        if (AppPreferences.LaunchPage == AppPreferences.LaunchLastProject)
        {
            var lastId = AppPreferences.LastProjectId;
            var project = _projects.FirstOrDefault(project => project.Id == lastId);
            if (project is not null)
            {
                OpenProject(project);
                return;
            }
        }

        RootFrame.Navigate(typeof(MainPage));
    }

    private void OnSearchRequested() => _ = ShowPaletteAsync();

    public async Task ReloadProjectsAsync()
    {
        if (string.IsNullOrEmpty(_storePath))
        {
            try
            {
                _storePath = StoreClient.DefaultStorePath();
            }
            catch
            {
                return;
            }
        }

        try
        {
            var loaded = (await Task.Run(() => StoreClient.LoadProjects(_storePath))).ToList();
            await UiThread.InvokeAsync(DispatcherQueue, () =>
            {
                _projects = loaded;
                RefreshSidebarProjects();
                RebuildSpaceDots();
                HighlightActiveProject();
                RebuildGoToProjectMenu();
            });
        }
        catch
        {
            await UiThread.InvokeAsync(DispatcherQueue, () =>
            {
                SidebarProjects.ItemsSource = null;
                SpaceDotsHost.Children.Clear();
                RebuildGoToProjectMenu();
            });
        }
    }

    private void AddShellAccelerator(VirtualKey key, VirtualKeyModifiers modifiers, Action action)
    {
        var accel = new KeyboardAccelerator { Key = key, Modifiers = modifiers };
        accel.Invoked += (_, _) =>
        {
            action();
            return;
        };
        RootGrid.KeyboardAccelerators.Add(accel);
    }

    private void RebuildGoToProjectMenu()
    {
        if (GoToProjectSubItem is null)
        {
            return;
        }

        GoToProjectSubItem.Items.Clear();
        var index = 0;
        foreach (var project in _projects.Take(9))
        {
            var copy = project;
            var item = new MenuFlyoutItem
            {
                Text = string.IsNullOrEmpty(copy.Icon)
                    ? copy.Name
                    : $"{copy.Icon}  {copy.Name}",
            };
            item.Click += (_, _) => OpenProject(copy, tab: ProjectPageTab.Board);
            GoToProjectSubItem.Items.Add(item);
            index++;
        }

        if (GoToProjectSubItem.Items.Count == 0)
        {
            GoToProjectSubItem.Items.Add(new MenuFlyoutItem { Text = "(No projects)", IsEnabled = false });
        }

        foreach (var accel in _projectJumpAccelerators)
        {
            RootGrid.KeyboardAccelerators.Remove(accel);
        }

        _projectJumpAccelerators.Clear();
        index = 0;
        foreach (var project in _projects.Take(9))
        {
            var copy = project;
            var accel = new KeyboardAccelerator
            {
                Key = (VirtualKey)((int)VirtualKey.Number1 + index),
                Modifiers = VirtualKeyModifiers.Control | VirtualKeyModifiers.Menu,
            };
            accel.Invoked += (_, _) =>
            {
                OpenProject(copy, tab: ProjectPageTab.Board);
                return;
            };
            RootGrid.KeyboardAccelerators.Add(accel);
            _projectJumpAccelerators.Add(accel);
            index++;
        }
    }

    private void RefreshSidebarProjects() =>
        SidebarProjects.ItemsSource = _projects.Select(MakeSidebarRow).ToList();

    private bool DarkSidebar(ProjectSummary? project) =>
        ObChrome.ResolveDarkSidebar(project, RootGrid.ActualTheme);

    private SidebarProjectRow MakeSidebarRow(ProjectSummary project) =>
        new(
            project.Id,
            project.Key,
            project.Name,
            project.Icon,
            ProjectTheme.ProjectDotBrush(project),
            project.Id == _activeProject?.Id,
            DarkSidebar(_activeProject ?? project));

    public void OpenProjectById(string projectId, string? selectedTaskId = null)
    {
        var project = _projects.FirstOrDefault(project => project.Id == projectId);
        if (project is not null)
        {
            OpenProject(project, selectedTaskId);
        }
    }

    public void ShowHome()
    {
        _activeProject = null;
        _activeTab = ProjectPageTab.Board;
        Session.SetProject(null);
        TaskPanelColumn.Width = new GridLength(0);
        TaskPanelColumn.MinWidth = 0;
        TaskPanelHost.Visibility = Visibility.Collapsed;
        InspectorScrim.Visibility = Visibility.Collapsed;
        RestoreDockedInspectorLayout();
        SetContentHostColumnSpan(dockedInspector: false);
        StopStorePoll();
        HideSpaceComposer();
        Title = "OpenBoard";
        SetSpacesChromeVisible(home: true);
        ApplyProjectTheme(null);
        RefreshSidebarProjects();
        HighlightActiveProject();
        RebuildSidebarNav();
        RootFrame.Navigate(typeof(MainPage));
    }

    public void OpenProject(
        ProjectSummary project,
        string? selectedTaskId = null,
        ProjectPageTab tab = ProjectPageTab.Board)
    {
        if (_activeProject?.Id == project.Id
            && _activeTab == tab
            && RootFrame.CurrentSourcePageType == typeof(ProjectPage))
        {
            if (!string.IsNullOrEmpty(selectedTaskId))
            {
                NavigateProjectTab(selectedTaskId);
            }

            return;
        }

        var newProject = _activeProject?.Id != project.Id;
        _activeProject = project;
        _activeTab = tab;
        AppPreferences.LastProjectId = project.Id;
        if (newProject)
        {
            Session.ClearBoardScope();
            Session.SetBoardDisplay(AppPreferences.DefaultBoardListView, "all");
        }

        Title = $"{project.Name} — OpenBoard";
        SetSpacesChromeVisible(home: false);
        StartStorePoll();
        ActiveProjectName.Text = project.Name;
        ApplyProjectTheme(project);
        ApplyTaskPanelChrome();
        RebuildSidebarNav();
        RefreshSidebarProjects();
        HighlightActiveProject();
        SyncNavTabs();
        NavigateProjectTab(selectedTaskId);
    }

    private void NavigateProjectTab(string? selectedTaskId = null)
    {
        if (_activeProject is null)
        {
            return;
        }

        var args = new ProjectNavigationArgs
        {
            Project = _activeProject,
            StorePath = _storePath,
            SelectedTaskId = selectedTaskId,
            Tab = _activeTab,
        };

        if (RootFrame.Content is ProjectPage projectPage)
        {
            projectPage.NavigateTab(args);
            return;
        }

        RootFrame.Navigate(typeof(ProjectPage), args);
    }

    public void ApplyProjectTheme(ProjectSummary? project)
    {
        ObChrome.ApplyWindowShell(
            RootGrid.ActualTheme,
            project,
            SidebarHost,
            ContentHost,
            PageCard,
            SidebarGradient,
            SidebarGrain,
            RootGrid);
        ApplyPageFrame();
    }

    public void TogglePageFrame()
    {
        AppPreferences.ShowsPageFrame = !AppPreferences.ShowsPageFrame;
        ApplyPageFrame();
    }

    private void ApplyPageFrame()
    {
        var inset = AppPreferences.PageFrameInset;
        if (AppPreferences.ShowsPageFrame)
        {
            ContentHost.Padding = new Thickness(inset, inset * 0.8, inset * 1.1, inset * 1.1);
            PageCardShadow.Visibility = Visibility.Visible;
            PageCard.CornerRadius = (CornerRadius)Application.Current.Resources["PageCornerRadius"];
            PageCard.Translation = new System.Numerics.Vector3(0, 0, 4);
        }
        else
        {
            ContentHost.Padding = new Thickness(0);
            PageCardShadow.Visibility = Visibility.Collapsed;
            PageCard.CornerRadius = new CornerRadius(0);
            PageCard.Translation = new System.Numerics.Vector3(0, 0, 0);
        }
    }

    public void PreviewProjectTheme(ProjectSummary project) =>
        ObChrome.ApplyWindowShell(
            RootGrid.ActualTheme,
            project,
            SidebarHost,
            ContentHost,
            PageCard,
            SidebarGradient,
            SidebarGrain,
            RootGrid,
            refreshPageTextBrushes: false);

    public async Task OpenThemeEditorAsync()
    {
        if (_activeProject is null || string.IsNullOrEmpty(_storePath))
        {
            return;
        }

        var dialog = new ThemeEditorDialog(_storePath, _activeProject) { XamlRoot = Content.XamlRoot };
        await ShellDialogs.ShowAsync(dialog);
        var refreshed = _projects.FirstOrDefault(project => project.Id == _activeProject.Id);
        if (refreshed is not null)
        {
            _activeProject = refreshed;
            ApplyProjectTheme(_activeProject);
            RefreshSidebarProjects();
            RebuildSpaceDots();
        }
    }

    private void HighlightActiveProject()
    {
        if (_activeProject is null)
        {
            SidebarProjects.SelectedItem = null;
            return;
        }

        var rows = SidebarProjects.ItemsSource as IEnumerable<SidebarProjectRow>;
        SidebarProjects.SelectedItem = rows?.FirstOrDefault(row => row.Id == _activeProject.Id);
    }

    private void RebuildSpaceDots()
    {
        SpaceDotsHost.Children.Clear();
        foreach (var project in _projects)
        {
            var active = _activeProject?.Id == project.Id;
            var dot = new Button
            {
                Width = active ? 12 : 9,
                Height = active ? 12 : 9,
                Padding = new Thickness(0),
                MinWidth = 0,
                MinHeight = 0,
                CornerRadius = new CornerRadius(99),
                Background = ProjectTheme.ProjectDotBrush(project),
                BorderThickness = new Thickness(active ? 2 : 0),
                BorderBrush = new SolidColorBrush(Color.FromArgb(220, 255, 255, 255)),
                Opacity = active ? 1 : 0.72,
                Tag = project,
            };
            ToolTipService.SetToolTip(dot, $"{project.Key} · {project.Name}");
            dot.Click += (_, _) => OpenProject(project);
            SpaceDotsHost.Children.Add(dot);
        }
    }

    internal void NotifyProjectChanged(ProjectSummary? project, ProjectPageTab tab)
    {
        _activeProject = project;
        _activeTab = tab;
        if (project is null)
        {
            SetSpacesChromeVisible(home: true);
        }
        else
        {
            SetSpacesChromeVisible(home: false);
            ActiveProjectName.Text = project.Name;
        }

        ApplyProjectTheme(project);
        ApplyTaskPanelChrome();
        RefreshSidebarProjects();
        HighlightActiveProject();
        RebuildSpaceDots();
        RebuildSidebarNav();
    }

    private void SyncNavTabs() => RebuildSidebarNav();

    private void RebuildSidebarNav()
    {
        var serial = Interlocked.Increment(ref _sidebarBuildSerial);
        SidebarNavList.Children.Clear();
        AddSidebarNavRow("Home", Symbol.Home, _activeProject is null, () => ShowHome());
        if (_activeProject is null)
        {
            return;
        }

        AddSidebarNavRow("Overview", Symbol.View, _activeTab == ProjectPageTab.Overview, () => SwitchTab(ProjectPageTab.Overview));
        AddSidebarNavRow("Board", Symbol.ViewAll, _activeTab == ProjectPageTab.Board, () => SwitchTab(ProjectPageTab.Board));
        AddSidebarNavRow("Modules", Symbol.Library, _activeTab == ProjectPageTab.Modules, () => SwitchTab(ProjectPageTab.Modules));
        AddSidebarNavRow("Labels", Symbol.Tag, _activeTab == ProjectPageTab.Labels, () => SwitchTab(ProjectPageTab.Labels));
        _ = FinishSidebarNavAsync(serial);
    }

    public async Task ReloadSidebarPinsAsync()
    {
        var serial = Interlocked.Increment(ref _sidebarBuildSerial);
        await FinishSidebarNavAsync(serial);
    }

    private async Task FinishSidebarNavAsync(int serial)
    {
        var project = _activeProject;
        var pins = new List<PinSummary>();
        BoardSnapshot? board = null;
        ProjectContext? context = null;

        if (project is not null && !string.IsNullOrEmpty(_storePath))
        {
            try
            {
                var projectId = project.Id;
                pins = (await Task.Run(() => StoreClient.LoadPins(_storePath, projectId)))
                    .OrderBy(pin => pin.SortOrder)
                    .ToList();
                board = await Task.Run(() => StoreClient.LoadBoard(_storePath, projectId));
                context = await Task.Run(() => StoreClient.LoadProjectContext(_storePath, projectId));
            }
            catch
            {
                // Best-effort pins.
            }
        }

        if (serial != _sidebarBuildSerial || _activeProject?.Id != project?.Id)
        {
            return;
        }

        var baseCount = project is null ? 1 : 5;
        while (SidebarNavList.Children.Count > baseCount)
        {
            SidebarNavList.Children.RemoveAt(baseCount);
        }

        if (pins.Count > 0 && board is not null && context is not null)
        {
            AddSidebarPinsSection(pins, board, context);
        }

        if (context is not null)
        {
            var modules = context.Modules.OrderBy(module => module.Name).Take(12).ToList();
            if (modules.Count > 0)
            {
                AddSidebarFoldableScopeSection(
                    "MODULES",
                    modules.Count,
                    AppPreferences.SidebarModulesExpanded,
                    () =>
                    {
                        AppPreferences.SidebarModulesExpanded = !AppPreferences.SidebarModulesExpanded;
                        RebuildSidebarNav();
                    },
                    modules.Select(module => (module.Name, module.Id)),
                    id => FocusBoardWithModule(id),
                    Session.ModuleFilterId);
            }

            var labels = context.Labels.OrderBy(label => label.Name).Take(12).ToList();
            if (labels.Count > 0)
            {
                AddSidebarFoldableScopeSection(
                    "LABELS",
                    labels.Count,
                    AppPreferences.SidebarLabelsExpanded,
                    () =>
                    {
                        AppPreferences.SidebarLabelsExpanded = !AppPreferences.SidebarLabelsExpanded;
                        RebuildSidebarNav();
                    },
                    labels.Select(label => (label.Name, label.Id)),
                    id => FocusBoardWithLabel(id),
                    Session.LabelFilterId);
            }
        }

        AddSidebarUtilityButton("Theme…", async () => await OpenThemeEditorAsync());
        if (project is not null)
        {
            AddSidebarUtilityButton("Settings…", async () => await OpenProjectSettingsAsync());
        }
    }

    private void OpenPinnedItem(PinSummary pin)
    {
        if (_activeProject is null)
        {
            return;
        }

        if (pin.Kind.Equals("module", StringComparison.OrdinalIgnoreCase))
        {
            FocusBoardWithModule(pin.ItemId);
            return;
        }

        OpenProject(_activeProject, pin.ItemId, _activeTab);
    }

    private void AddSidebarUtilityButton(string title, Func<Task> action)
    {
        var symbol = title.StartsWith("Theme", StringComparison.Ordinal)
            ? Symbol.Edit
            : Symbol.Setting;
        var button = new Button
        {
            Tag = title,
            Content = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Spacing = 8,
                Children =
                {
                    new SymbolIcon(symbol),
                    new TextBlock { Text = title.TrimEnd('…') },
                },
            },
            HorizontalAlignment = HorizontalAlignment.Stretch,
            HorizontalContentAlignment = HorizontalAlignment.Left,
            Style = (Style)Application.Current.Resources["SidebarNavRowStyle"],
            Margin = new Thickness(0, 2, 0, 0),
        };
        button.Click += async (_, _) => await action();
        SidebarNavList.Children.Add(button);
    }

    public async Task OpenProjectSettingsAsync()
    {
        if (_activeProject is null || string.IsNullOrEmpty(_storePath))
        {
            return;
        }

        var dialog = new ProjectSettingsDialog(_storePath, _activeProject) { XamlRoot = Content.XamlRoot };
        await ShellDialogs.ShowAsync(dialog);
        if (dialog.SavedProject is not { } saved)
        {
            return;
        }

        _activeProject = saved;
        ActiveProjectName.Text = saved.Name;
        await ReloadProjectsAsync();
        ApplyProjectTheme(_activeProject);
        RebuildSidebarNav();
    }

    private void AddSidebarFoldableScopeSection(
        string title,
        int count,
        bool expanded,
        Action toggle,
        IEnumerable<(string Label, string Id)> items,
        Action<string> activate,
        string? activeId)
    {
        SidebarNavList.Children.Add(BuildSidebarFoldHeader(title, count, expanded, toggle));
        if (!expanded)
        {
            return;
        }

        foreach (var (label, id) in items)
        {
            var display = label.Length > 26 ? label[..26] + "…" : label;
            var selected = !string.IsNullOrEmpty(activeId) && activeId == id;
            var row = new Button
            {
                Tag = id,
                Margin = new Thickness(8, 0, 0, 0),
                Style = (Style)Application.Current.Resources["SidebarNavRowStyle"],
                Foreground = (Brush)Application.Current.Resources[
                    selected ? "SidebarPrimaryBrush" : "SidebarSecondaryBrush"],
                FontWeight = selected
                    ? Microsoft.UI.Text.FontWeights.SemiBold
                    : Microsoft.UI.Text.FontWeights.Normal,
                Background = selected
                    ? (Brush)Application.Current.Resources["SidebarSelectionBrush"]
                    : new SolidColorBrush(Color.FromArgb(0, 0, 0, 0)),
                HorizontalAlignment = HorizontalAlignment.Stretch,
                HorizontalContentAlignment = HorizontalAlignment.Left,
                Content = new TextBlock
                {
                    Text = display,
                    VerticalAlignment = VerticalAlignment.Center,
                    TextTrimming = TextTrimming.CharacterEllipsis,
                },
            };
            var itemId = id;
            row.Click += (_, _) => activate(itemId);
            SidebarNavList.Children.Add(row);
        }
    }

    private Button BuildSidebarFoldHeader(string title, int count, bool expanded, Action toggle)
    {
        var chevron = new FontIcon
        {
            Glyph = expanded ? "\uE70D" : "\uE76C",
            FontSize = 10,
            Margin = new Thickness(0, 0, 6, 0),
            Foreground = (Brush)Application.Current.Resources["SidebarSecondaryBrush"],
        };
        var sectionTitle = new TextBlock
        {
            Text = title,
            FontSize = 11,
            FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
            Foreground = (Brush)Application.Current.Resources["SidebarSecondaryBrush"],
            VerticalAlignment = VerticalAlignment.Center,
        };
        var sectionCount = new TextBlock
        {
            Text = count.ToString(),
            FontFamily = new FontFamily("Cascadia Mono"),
            FontSize = 11,
            Foreground = (Brush)Application.Current.Resources["SidebarSecondaryBrush"],
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Right,
        };
        var headerGrid = new Grid
        {
            ColumnDefinitions =
            {
                new ColumnDefinition { Width = GridLength.Auto },
                new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) },
                new ColumnDefinition { Width = GridLength.Auto },
            },
        };
        headerGrid.Children.Add(chevron);
        headerGrid.Children.Add(sectionTitle);
        headerGrid.Children.Add(sectionCount);
        Grid.SetColumn(chevron, 0);
        Grid.SetColumn(sectionTitle, 1);
        Grid.SetColumn(sectionCount, 2);
        var header = new Button
        {
            Margin = new Thickness(0, 10, 0, 2),
            HorizontalAlignment = HorizontalAlignment.Stretch,
            HorizontalContentAlignment = HorizontalAlignment.Stretch,
            Background = new SolidColorBrush(Color.FromArgb(0, 0, 0, 0)),
            BorderThickness = new Thickness(0),
            Padding = new Thickness(6, 4, 6, 4),
            Content = headerGrid,
        };
        header.Click += (_, _) => toggle();
        return header;
    }

    private void AddSidebarPinsSection(
        IReadOnlyList<PinSummary> pins,
        BoardSnapshot board,
        ProjectContext context)
    {
        var expanded = AppPreferences.SidebarPinsExpanded;
        SidebarNavList.Children.Add(BuildSidebarFoldHeader(
            "PINS",
            pins.Count,
            expanded,
            () =>
            {
                AppPreferences.SidebarPinsExpanded = !AppPreferences.SidebarPinsExpanded;
                RebuildSidebarNav();
            }));

        if (!expanded)
        {
            return;
        }

        foreach (var pin in pins)
        {
            var title = pin.Kind.Equals("module", StringComparison.OrdinalIgnoreCase)
                ? context.Modules.FirstOrDefault(module => module.Id == pin.ItemId)?.Name ?? "Module"
                : board.Tasks.FirstOrDefault(task => task.Id == pin.ItemId)?.Title ?? "Task";
            var pinTitle = title.Length > 22 ? title[..22] + "…" : title;
            AddSidebarPinRow(pinTitle, pin, pins);
        }
    }

    private void AddSidebarPinRow(string title, PinSummary pin, IReadOnlyList<PinSummary> allPins)
    {
        var icon = new SymbolIcon(Symbol.Pin) { Margin = new Thickness(0, 0, 8, 0) };
        var row = new Button
        {
            Tag = pin,
            Style = (Style)Application.Current.Resources["SidebarNavRowStyle"],
            Foreground = (Brush)Application.Current.Resources["SidebarSecondaryBrush"],
            Content = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Children = { icon, new TextBlock { Text = title, VerticalAlignment = VerticalAlignment.Center } },
            },
        };
        row.Click += (_, _) => OpenPinnedItem(pin);
        var flyout = new MenuFlyout();
        var up = new MenuFlyoutItem { Text = "Move up" };
        up.Click += async (_, _) => await MovePinAsync(pin, allPins, -1);
        var down = new MenuFlyoutItem { Text = "Move down" };
        down.Click += async (_, _) => await MovePinAsync(pin, allPins, 1);
        var unpin = new MenuFlyoutItem { Text = "Unpin" };
        unpin.Click += async (_, _) => await UnpinFromSidebarAsync(pin);
        flyout.Items.Add(up);
        flyout.Items.Add(down);
        flyout.Items.Add(new MenuFlyoutSeparator());
        flyout.Items.Add(unpin);
        row.ContextFlyout = flyout;
        SidebarNavList.Children.Add(row);
    }

    private async Task MovePinAsync(PinSummary pin, IReadOnlyList<PinSummary> allPins, int delta)
    {
        if (_activeProject is null || string.IsNullOrEmpty(_storePath))
        {
            return;
        }

        var ordered = allPins.OrderBy(item => item.SortOrder).ToList();
        var index = ordered.FindIndex(item => item.Id == pin.Id);
        if (index < 0)
        {
            return;
        }

        var target = index + delta;
        if (target < 0 || target >= ordered.Count)
        {
            return;
        }

        try
        {
            await Task.Run(() =>
                StoreClient.MovePin(_storePath, _activeProject.Id, pin.Id, (uint)target));
            await ReloadSidebarPinsAsync();
        }
        catch
        {
            // Best-effort.
        }
    }

    private async Task UnpinFromSidebarAsync(PinSummary pin)
    {
        if (_activeProject is null || string.IsNullOrEmpty(_storePath))
        {
            return;
        }

        try
        {
            await Task.Run(() =>
                StoreClient.UnpinItem(_storePath, _activeProject.Id, pin.Kind, pin.ItemId));
            await ReloadSidebarPinsAsync();
        }
        catch
        {
            // Best-effort.
        }
    }

    private void AddSidebarNavRow(string title, Symbol symbol, bool selected, Action action)
    {
        var icon = new SymbolIcon(symbol) { Margin = new Thickness(0, 0, 8, 0) };
        var row = new Button
        {
            Tag = title,
            Style = (Style)Application.Current.Resources["SidebarNavRowStyle"],
            Foreground = (Brush)Application.Current.Resources[
                selected ? "SidebarPrimaryBrush" : "SidebarSecondaryBrush"],
            FontWeight = selected
                ? Microsoft.UI.Text.FontWeights.SemiBold
                : Microsoft.UI.Text.FontWeights.Normal,
            Background = selected
                ? (Brush)Application.Current.Resources["SidebarSelectionBrush"]
                : new SolidColorBrush(Color.FromArgb(0, 0, 0, 0)),
            Content = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Children = { icon, new TextBlock { Text = title, VerticalAlignment = VerticalAlignment.Center } },
            },
        };
        row.Click += (_, _) => action();
        SidebarNavList.Children.Add(row);
    }

    public void FocusBoardWithModule(string moduleId)
    {
        if (_activeProject is null)
        {
            return;
        }

        _activeTab = ProjectPageTab.Board;
        Session.SetBoardScope(moduleId, null);
        RebuildSidebarNav();
        NavigateProjectTab();
    }

    public void FocusBoardWithLabel(string labelId)
    {
        if (_activeProject is null)
        {
            return;
        }

        _activeTab = ProjectPageTab.Board;
        Session.SetBoardScope(null, labelId);
        RebuildSidebarNav();
        NavigateProjectTab();
    }

    private void AddTabAccelerator(VirtualKey key, ProjectPageTab tab)
    {
        var accel = new KeyboardAccelerator
        {
            Key = key,
            Modifiers = VirtualKeyModifiers.Control,
        };
        accel.Invoked += (_, _) =>
        {
            if (_activeProject is null)
            {
                return;
            }

            SwitchTab(tab);
        };
        RootGrid.KeyboardAccelerators.Add(accel);
    }

    private void SwitchTab(ProjectPageTab tab)
    {
        if (_activeProject is null)
        {
            return;
        }

        _activeTab = tab;
        RebuildSidebarNav();
        NavigateProjectTab();
    }

    private void OnSidebarProjectItemClick(object sender, ItemClickEventArgs e)
    {
        if (e.ClickedItem is not SidebarProjectRow row)
        {
            return;
        }

        OpenSidebarProject(row.Id);
    }

    private void OnSidebarProjectSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        // ItemClick opens the space; selection is for highlight only.
    }

    private void OpenSidebarProject(string projectId)
    {
        var project = _projects.FirstOrDefault(project => project.Id == projectId);
        if (project is null)
        {
            return;
        }

        OpenProject(project, tab: ProjectPageTab.Board);
    }

    private static bool NavigationSelfTestEnabled =>
        string.Equals(
            Environment.GetEnvironmentVariable("OPENBOARD_NAV_SELFTEST"),
            "1",
            StringComparison.Ordinal);

    private async Task RunNavigationSelfTestAsync()
    {
        var logPath = global::System.IO.Path.Combine(global::System.IO.Path.GetTempPath(), "OpenBoard-nav-selftest.log");
        if (_projects.Count == 0)
        {
            global::System.IO.File.WriteAllText(logPath, "failed: no projects\n");
            Environment.Exit(2);
            return;
        }

        await UiThread.InvokeAsync(DispatcherQueue, () => OpenProject(_projects[0], tab: ProjectPageTab.Board));

        for (var attempt = 0; attempt < 80; attempt++)
        {
            await Task.Delay(125);
            var snapshot = string.Empty;
            var passed = false;
            await UiThread.InvokeAsync(DispatcherQueue, () =>
            {
                var root = RootFrame.Content?.GetType().Name ?? "null";
                var inner = RootFrame.Content is ProjectPage projectPage
                    ? projectPage.TryGetBoardPage(out var peek) && peek is not null
                        ? $"BoardPage loaded={peek.HasLoadedBoard}"
                        : "no BoardPage"
                    : "no ProjectPage";
                snapshot = $"attempt {attempt}: root={root}; {inner}";
                passed = RootFrame.Content is ProjectPage readyPage
                    && readyPage.TryGetBoardPage(out var board)
                    && board is not null
                    && board.HasLoadedBoard;
            });

            if (attempt % 8 == 0)
            {
                global::System.IO.File.WriteAllText(logPath, snapshot + "\n");
            }

            if (passed)
            {
                global::System.IO.File.WriteAllText(logPath, snapshot + "\n");
                Environment.Exit(0);
                return;
            }
        }

        global::System.IO.File.WriteAllText(logPath, "failed: board never loaded\n");
        Environment.Exit(1);
    }

    private async void OnCreateProjectClick(object sender, RoutedEventArgs e) => await CreateProjectAsync();

    private async void OnNewProjectKeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key == VirtualKey.Enter)
        {
            await CreateProjectAsync();
            e.Handled = true;
        }
    }

    private async void OnGlobalNewTaskRequested() => await ShowNewTaskDialogAsync();

    public async Task ShowTaskEditorAsync()
    {
        if (_activeProject is null || string.IsNullOrEmpty(_storePath) || Session.SelectedTask is not { } task)
        {
            return;
        }

        try
        {
            var board = Session.Board ?? await Task.Run(() =>
                StoreClient.LoadBoard(_storePath, _activeProject.Id));
            var context = await Task.Run(() =>
                StoreClient.LoadProjectContext(_storePath, _activeProject.Id));
            var taskId = task.Id;
            Session.SelectTask(null);
            var dialog = new NewTaskDialog(_storePath, _activeProject.Id, board, context, task)
            {
                XamlRoot = Content.XamlRoot,
            };
            await ShellDialogs.ShowAsync(dialog);
            if (dialog.SavedTask is not { } saved)
            {
                var restore = board.Tasks.FirstOrDefault(t => t.Id == taskId);
                if (restore is not null)
                {
                    Session.SelectTask(restore);
                }

                return;
            }

            var snapshot = await Task.Run(() => StoreClient.LoadBoard(_storePath, _activeProject.Id));
            Session.SetBoard(snapshot);
            var updated = snapshot.Tasks.FirstOrDefault(t => t.Id == saved.Id) ?? saved;
            Session.SelectTask(updated);
        }
        catch
        {
            // Best-effort.
        }
    }

    public async Task ShowNewTaskDialogAsync()
    {
        if (_activeProject is null || string.IsNullOrEmpty(_storePath))
        {
            return;
        }

        if (_activeTab != ProjectPageTab.Board)
        {
            SwitchTab(ProjectPageTab.Board);
        }

        try
        {
            var board = await Task.Run(() => StoreClient.LoadBoard(_storePath, _activeProject.Id));
            if (board.Lanes.Count == 0)
            {
                return;
            }

            var context = await Task.Run(() =>
                StoreClient.LoadProjectContext(_storePath, _activeProject.Id));
            var dialog = new NewTaskDialog(_storePath, _activeProject.Id, board, context)
            {
                XamlRoot = Content.XamlRoot,
            };
            await ShellDialogs.ShowAsync(dialog);
            if (dialog.SavedTask is not { } saved)
            {
                return;
            }

            var snapshot = await Task.Run(() => StoreClient.LoadBoard(_storePath, _activeProject.Id));
            Session.SetBoard(snapshot);
            var task = snapshot.Tasks.FirstOrDefault(t => t.Id == saved.Id) ?? saved;
            Session.SelectTask(task);
        }
        catch (Exception error)
        {
            try
            {
                var log = global::System.IO.Path.Combine(global::System.IO.Path.GetTempPath(), "OpenBoard-win-crash.log");
                global::System.IO.File.AppendAllText(log, $"{DateTimeOffset.Now:u} ShowNewTaskDialog: {error}\n\n");
            }
            catch
            {
                // Best-effort only.
            }
        }
    }

    private async Task CreateProjectAsync()
    {
        var name = NewProjectBox.Text.Trim();
        if (string.IsNullOrEmpty(name))
        {
            return;
        }

        if (string.IsNullOrEmpty(_storePath))
        {
            _storePath = StoreClient.DefaultStorePath();
        }

        CreateProjectButton.IsEnabled = false;
        try
        {
            var createdList = (await Task.Run(() => StoreClient.CreateProject(_storePath, name))).ToList();
            await UiThread.InvokeAsync(DispatcherQueue, () =>
            {
                _projects = createdList;
                NewProjectBox.Text = string.Empty;
                HideSpaceComposer();
                var created = _projects.FirstOrDefault(project =>
                    project.Name.Equals(name, StringComparison.OrdinalIgnoreCase))
                    ?? _projects.LastOrDefault();
                if (created is not null)
                {
                    OpenProject(created);
                }
                else
                {
                    RefreshSidebarProjects();
                    RebuildSpaceDots();
                }
            });
        }
        finally
        {
            CreateProjectButton.IsEnabled = true;
        }
    }

    private async void OnPaletteShortcutClick(object sender, RoutedEventArgs e) =>
        await ShowPaletteAsync();

    private async void OnAllSpacesClick(object sender, RoutedEventArgs e) =>
        await ShowProjectPickerAsync();

    private async void OnManageSpacesClick(object sender, RoutedEventArgs e) =>
        await ShowManageProjectsAsync();

    public async Task ShowPaletteAsync()
    {
        if (string.IsNullOrEmpty(_storePath))
        {
            try
            {
                _storePath = StoreClient.DefaultStorePath();
            }
            catch
            {
                return;
            }
        }

        var onBoard = _activeProject is not null;
        var dialog = new CommandPaletteDialog(_storePath, onBoard) { XamlRoot = Content.XamlRoot };
        var result = await ShellDialogs.ShowAsync(dialog);
        if (result != ContentDialogResult.Primary || dialog.Selection is null)
        {
            return;
        }

        await RoutePaletteSelectionAsync(dialog.Selection, onBoard);
    }

    private async Task RoutePaletteSelectionAsync(PaletteSelection selection, bool onBoard)
    {
        switch (selection)
        {
            case PaletteSelection.Command command:
                if (command.Id is "project-picker")
                {
                    await ShowProjectPickerAsync();
                }
                else if (command.Id is "settings")
                {
                    await ShowSettingsAsync();
                }
                else if (command.Id is "manage-projects")
                {
                    await ShowManageProjectsAsync();
                }
                else if (command.Id is "frame")
                {
                    TogglePageFrame();
                    SyncPageFrameMenuLabel();
                }
                else if (onBoard)
                {
                    if (command.Id is "new-task")
                    {
                        await ShowNewTaskDialogAsync();
                    }
                    else if (command.Id is "theme")
                    {
                        await OpenThemeEditorAsync();
                    }
                    else if (command.Id is "project-settings")
                    {
                        await OpenProjectSettingsAsync();
                    }
                    else if (command.Id is "change-icon")
                    {
                        await OpenChangeIconAsync();
                    }
                    else if (command.Id is "rename-project")
                    {
                        await BeginRenameProjectAsync();
                    }
                    else if (command.Id is "export-project")
                    {
                        await ExportActiveProjectAsync();
                    }
                    else
                    {
                        if (_activeTab != ProjectPageTab.Board)
                        {
                            SwitchTab(ProjectPageTab.Board);
                        }

                        if (TryGetBoardPage(out var boardPage))
                        {
                            await boardPage.RunPaletteCommandAsync(command.Id);
                        }
                    }
                }
                else
                {
                    await RunHomePaletteCommandAsync(command.Id);
                }

                break;
            case PaletteSelection.Search search:
                var projects = await Task.Run(() => StoreClient.LoadProjects(_storePath));
                var project = projects.FirstOrDefault(project => project.Id == search.ProjectId);
                if (project is null)
                {
                    return;
                }

                OpenProject(project, search.TaskId);
                break;
        }
    }

    private async Task RunHomePaletteCommandAsync(string id)
    {
        if (id == "project-picker")
        {
            await ShowProjectPickerAsync();
            return;
        }

        if (RootFrame.Content is MainPage home)
        {
            await home.RunPaletteCommandAsync(id);
        }
    }

    public async Task ShowProjectPickerAsync()
    {
        await ReloadProjectsAsync();
        if (_projects.Count == 0)
        {
            return;
        }

        var dialog = new ProjectPickerDialog(_projects) { XamlRoot = Content.XamlRoot };
        var result = await ShellDialogs.ShowAsync(dialog);
        if (result == ContentDialogResult.Primary && dialog.PickedProject is { } project)
        {
            OpenProject(project);
        }
    }

    public async Task ShowManageProjectsAsync()
    {
        if (string.IsNullOrEmpty(_storePath))
        {
            _storePath = StoreClient.DefaultStorePath();
        }

        var dialog = new ManageProjectsDialog(_storePath) { XamlRoot = Content.XamlRoot };
        await ShellDialogs.ShowAsync(dialog);
        var activeId = _activeProject?.Id;
        await ReloadProjectsAsync();
        if (activeId is not null && _projects.All(project => project.Id != activeId))
        {
            ShowHome();
        }
    }

    public async Task ShowSettingsAsync()
    {
        if (string.IsNullOrEmpty(_storePath))
        {
            try
            {
                _storePath = StoreClient.DefaultStorePath();
            }
            catch
            {
                return;
            }
        }

        var dialog = new AppSettingsDialog(_storePath) { XamlRoot = Content.XamlRoot };
        await ShellDialogs.ShowAsync(dialog);
    }

    private bool TryGetBoardPage(out BoardPage page)
    {
        page = null!;
        if (RootFrame.Content is not ProjectPage projectPage)
        {
            return false;
        }

        if (!projectPage.TryGetBoardPage(out var boardPage) || boardPage is null)
        {
            return false;
        }

        page = boardPage;
        return true;
    }

    private void EnsureStorePath()
    {
        if (string.IsNullOrEmpty(_storePath))
        {
            _storePath = StoreClient.DefaultStorePath();
        }
    }

    public async Task ExportAllDataAsync()
    {
        EnsureStorePath();
        var json = await Task.Run(() => StoreClient.ExportJson(_storePath));
        var path = await DataTransferHelper.ExportJsonAsync(this, json);
        if (path is not null)
        {
            ShowShellNotice("Export saved", path);
        }
    }

    public async Task ImportDataAsync()
    {
        EnsureStorePath();
        var json = await DataTransferHelper.PickImportJsonAsync(this);
        if (json is null)
        {
            return;
        }

        var modeDialog = new ImportJsonDialog { XamlRoot = Content.XamlRoot };
        if (await ShellDialogs.ShowAsync(modeDialog) != ContentDialogResult.Primary)
        {
            return;
        }

        if (modeDialog.Mode == "replace")
        {
            var confirm = DialogChrome.Confirm(
                "Replace all data?",
                "Every project and task in this store will be deleted before import. This cannot be undone.",
                "Replace everything",
                destructive: true);
            confirm.XamlRoot = Content.XamlRoot;
            if (await ShellDialogs.ShowAsync(confirm) != ContentDialogResult.Primary)
            {
                return;
            }
        }

        var summary = await Task.Run(() => StoreClient.ImportJson(_storePath, json, modeDialog.Mode));
        await ReloadProjectsAsync();
        if (RootFrame.Content is MainPage home)
        {
            await home.RefreshAfterImportAsync(summary);
        }
    }

    public async Task ExportActiveProjectAsync()
    {
        if (_activeProject is null)
        {
            return;
        }

        EnsureStorePath();
        var json = await Task.Run(() => StoreClient.ExportProjectJson(_storePath, _activeProject.Id));
        var path = await DataTransferHelper.ExportJsonAsync(this, json);
        if (path is not null)
        {
            ShowShellNotice("Project export saved", path);
        }
    }

    public async Task ArchiveActiveProjectAsync()
    {
        if (_activeProject is null)
        {
            return;
        }

        EnsureStorePath();
        var id = _activeProject.Id;
        await Task.Run(() => StoreClient.SetProjectArchived(_storePath, id, true));
        await ReloadProjectsAsync();
        ShowHome();
    }

    public async Task DeleteActiveProjectAsync()
    {
        if (_activeProject is null)
        {
            return;
        }

        var dialog = DialogChrome.Confirm(
            "Delete project",
            $"Delete “{_activeProject.Name}” and all of its work items? This cannot be undone.",
            "Delete",
            destructive: true);
        dialog.XamlRoot = Content.XamlRoot;
        if (await ShellDialogs.ShowAsync(dialog) != ContentDialogResult.Primary)
        {
            return;
        }

        EnsureStorePath();
        await Task.Run(() => StoreClient.DeleteProject(_storePath, _activeProject.Id));
        await ReloadProjectsAsync();
        ShowHome();
    }

    public async Task ShowArchivedTasksForActiveProjectAsync()
    {
        if (_activeProject is null)
        {
            return;
        }

        EnsureStorePath();
        var dialog = new ArchivedTasksDialog(_storePath, _activeProject.Id, _activeProject.Key)
        {
            XamlRoot = Content.XamlRoot,
        };
        await ShellDialogs.ShowAsync(dialog);
    }

    private void OnMenuNewTaskClick(object sender, RoutedEventArgs e) => App.RequestNewTask();

    private void OnMenuNewProjectClick(object sender, RoutedEventArgs e) => FocusNewProjectComposer();

    private async void OnMenuImportClick(object sender, RoutedEventArgs e)
    {
        try
        {
            await ImportDataAsync();
        }
        catch (Exception error)
        {
            await ShowMenuErrorAsync(error.Message);
        }
    }

    private async void OnMenuExportClick(object sender, RoutedEventArgs e)
    {
        try
        {
            await ExportAllDataAsync();
        }
        catch (Exception error)
        {
            await ShowMenuErrorAsync(error.Message);
        }
    }

    private async void OnMenuSettingsClick(object sender, RoutedEventArgs e) => await ShowSettingsAsync();

    private async void OnMenuChangeIconClick(object sender, RoutedEventArgs e) => await OpenChangeIconAsync();

    private async void OnMenuRenameProjectClick(object sender, RoutedEventArgs e) => await BeginRenameProjectAsync();

    private async void OnMenuProjectSettingsClick(object sender, RoutedEventArgs e) => await OpenProjectSettingsAsync();

    public async Task OpenChangeIconAsync()
    {
        if (_activeProject is null || string.IsNullOrEmpty(_storePath))
        {
            return;
        }

        var picker = new IconPickerDialog { XamlRoot = Content.XamlRoot };
        await ShellDialogs.ShowAsync(picker);
        if (picker.PickedIcon is not { } icon)
        {
            return;
        }

        var request = ProjectUpdateRequest(_activeProject, icon: icon);
        var projects = await Task.Run(() => StoreClient.UpdateProject(_storePath, request));
        _activeProject = projects.FirstOrDefault(project => project.Id == request.ProjectId) ?? _activeProject;
        await ReloadProjectsAsync();
        ApplyProjectTheme(_activeProject);
        RebuildSidebarNav();
    }

    public async Task BeginRenameProjectAsync()
    {
        if (_activeProject is null || string.IsNullOrEmpty(_storePath))
        {
            return;
        }

        var box = new TextBox
        {
            Text = _activeProject.Name,
            Style = (Style)Application.Current.Resources["OpenBoardFieldStyle"],
        };
        var dialog = new ContentDialog
        {
            Title = "Rename project",
            PrimaryButtonText = "Save",
            CloseButtonText = "Cancel",
            XamlRoot = Content.XamlRoot,
            Content = DialogChrome.Panel(box),
        };
        if (await ShellDialogs.ShowAsync(dialog) != ContentDialogResult.Primary)
        {
            return;
        }

        var name = box.Text.Trim();
        if (name.Length == 0)
        {
            return;
        }

        var request = ProjectUpdateRequest(_activeProject, name: name);
        var projects = await Task.Run(() => StoreClient.UpdateProject(_storePath, request));
        _activeProject = projects.FirstOrDefault(project => project.Id == request.ProjectId) ?? _activeProject;
        ActiveProjectName.Text = _activeProject.Name;
        Title = $"{_activeProject.Name} — OpenBoard";
        await ReloadProjectsAsync();
        RebuildSidebarNav();
    }

    private static UpdateProjectThemeRequest ProjectUpdateRequest(
        ProjectSummary project,
        string? name = null,
        string? icon = null) =>
        new()
        {
            ProjectId = project.Id,
            Name = name ?? project.Name,
            Key = project.Key,
            Icon = icon ?? project.Icon,
            Notes = project.Notes,
            ThemeColors = project.ThemeColors,
            ThemeIntensity = project.ThemeIntensity,
            ThemeGrain = project.ThemeGrain,
            ThemeMode = project.ThemeMode,
        };

    private async void OnMenuEditThemeClick(object sender, RoutedEventArgs e) => await OpenThemeEditorAsync();

    private void OnMenuNewModuleClick(object sender, RoutedEventArgs e) => SwitchTab(ProjectPageTab.Modules);

    private async void OnMenuExportProjectClick(object sender, RoutedEventArgs e)
    {
        try
        {
            await ExportActiveProjectAsync();
        }
        catch (Exception error)
        {
            await ShowMenuErrorAsync(error.Message);
        }
    }

    private async void OnMenuArchivedTasksClick(object sender, RoutedEventArgs e) =>
        await ShowArchivedTasksForActiveProjectAsync();

    private async void OnMenuManageProjectsClick(object sender, RoutedEventArgs e) => await ShowManageProjectsAsync();

    private async void OnMenuArchiveProjectClick(object sender, RoutedEventArgs e)
    {
        if (_activeProject is null)
        {
            return;
        }

        var dialog = DialogChrome.Confirm(
            "Archive project",
            $"Archive “{_activeProject.Name}”? You can restore it from Manage projects.",
            "Archive");
        dialog.XamlRoot = Content.XamlRoot;
        if (await ShellDialogs.ShowAsync(dialog) != ContentDialogResult.Primary)
        {
            return;
        }

        try
        {
            await ArchiveActiveProjectAsync();
        }
        catch (Exception error)
        {
            await ShowMenuErrorAsync(error.Message);
        }
    }

    private async void OnMenuDeleteProjectClick(object sender, RoutedEventArgs e)
    {
        try
        {
            await DeleteActiveProjectAsync();
        }
        catch (Exception error)
        {
            await ShowMenuErrorAsync(error.Message);
        }
    }

    private async void OnMenuSearchClick(object sender, RoutedEventArgs e) => await ShowPaletteAsync();

    private void OnMenuHomeClick(object sender, RoutedEventArgs e) => ShowHome();

    private void OnMenuOverviewClick(object sender, RoutedEventArgs e) => SwitchTab(ProjectPageTab.Overview);

    private void OnMenuBoardClick(object sender, RoutedEventArgs e) => SwitchTab(ProjectPageTab.Board);

    private void OnMenuModulesClick(object sender, RoutedEventArgs e) => SwitchTab(ProjectPageTab.Modules);

    private void OnMenuLabelsClick(object sender, RoutedEventArgs e) => SwitchTab(ProjectPageTab.Labels);

    private void OnMenuNextProjectClick(object sender, RoutedEventArgs e) => CycleProject(1);

    private void OnMenuPrevProjectClick(object sender, RoutedEventArgs e) => CycleProject(-1);

    private void OnMenuToggleSidebarClick(object sender, RoutedEventArgs e) => ToggleSidebar();

    private void OnMenuTogglePageFrameClick(object sender, RoutedEventArgs e)
    {
        TogglePageFrame();
        SyncPageFrameMenuLabel();
    }

    public void SyncPageFrameMenuLabel()
    {
        if (MenuTogglePageFrameItem is not null)
        {
            MenuTogglePageFrameItem.Text = AppPreferences.ShowsPageFrame
                ? "Hide page frame"
                : "Show page frame";
        }
    }

    private void OnMenuTaskOpenClick(object sender, RoutedEventArgs e) => _ = ShowTaskEditorAsync();

    private void OnMenuTaskRenameClick(object sender, RoutedEventArgs e)
    {
        if (TaskPanelFrame.Content is TaskPanelPage panel)
        {
            panel.FocusTitleField();
        }
    }

    private void OnMenuTaskNextLaneClick(object sender, RoutedEventArgs e) => _ = NudgeSelectedTaskLaneAsync(1);

    private void OnMenuTaskPrevLaneClick(object sender, RoutedEventArgs e) => _ = NudgeSelectedTaskLaneAsync(-1);

    private void OnMenuTaskDoneClick(object sender, RoutedEventArgs e) => _ = MarkSelectedTaskDoneAsync();

    private void OnMenuTaskArchiveClick(object sender, RoutedEventArgs e) => _ = ArchiveSelectedTaskAsync();

    private async void OnMenuTaskDeleteClick(object sender, RoutedEventArgs e) => await DeleteSelectedTaskAsync();

    private async Task NudgeSelectedTaskLaneAsync(int delta)
    {
        if (Session.Project is not { } project || Session.SelectedTask is not { } task || Session.Board is not { } board)
        {
            return;
        }

        var lanes = board.Lanes.OrderBy(lane => lane.SortOrder).ToList();
        var index = lanes.FindIndex(lane => lane.Id == task.LaneId);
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
            var snapshot = await Task.Run(() =>
                StoreClient.MoveTask(project.StorePath, task.Id, lanes[target].Id, 0));
            Session.SetBoard(snapshot);
            var updated = snapshot.Tasks.FirstOrDefault(t => t.Id == task.Id);
            if (updated is not null)
            {
                Session.SelectTask(updated);
            }
        }
        catch (Exception error)
        {
            await ShowMenuErrorAsync(error.Message);
        }
    }

    private async Task MarkSelectedTaskDoneAsync()
    {
        if (Session.Project is not { } project || Session.SelectedTask is not { } task)
        {
            return;
        }

        try
        {
            var snapshot = await Task.Run(() =>
                StoreClient.MarkDone(project.StorePath, project.Project.Id, task.Id));
            Session.SetBoard(snapshot);
            Session.SelectTask(null);
        }
        catch (Exception error)
        {
            await ShowMenuErrorAsync(error.Message);
        }
    }

    private async Task ArchiveSelectedTaskAsync()
    {
        if (Session.Project is not { } project || Session.SelectedTask is not { } task)
        {
            return;
        }

        try
        {
            var snapshot = await Task.Run(() =>
                StoreClient.ArchiveTask(project.StorePath, project.Project.Id, task.Id));
            Session.SetBoard(snapshot);
            Session.SelectTask(null);
        }
        catch (Exception error)
        {
            await ShowMenuErrorAsync(error.Message);
        }
    }

    private async Task DeleteSelectedTaskAsync()
    {
        if (Session.Project is not { } project || Session.SelectedTask is not { } task)
        {
            return;
        }

        if (AppPreferences.ConfirmDeletes)
        {
            var dialog = DialogChrome.Confirm(
                "Delete task",
                $"Delete “{task.Title}” permanently? This cannot be undone.",
                "Delete",
                destructive: true);
            dialog.XamlRoot = Content.XamlRoot;
            if (await ShellDialogs.ShowAsync(dialog) != ContentDialogResult.Primary)
            {
                return;
            }
        }

        try
        {
            var snapshot = await Task.Run(() =>
                StoreClient.DeleteTask(project.StorePath, project.Project.Id, task.Id));
            Session.SetBoard(snapshot);
            Session.SelectTask(null);
        }
        catch (Exception error)
        {
            await ShowMenuErrorAsync(error.Message);
        }
    }

    private async Task ShowMenuErrorAsync(string message)
    {
        var dialog = DialogChrome.Alert("OpenBoard", message);
        dialog.XamlRoot = Content.XamlRoot;
        await ShellDialogs.ShowAsync(dialog);
    }

    private Microsoft.UI.Xaml.DispatcherTimer? _noticeTimer;

    private void ShowShellNotice(string title, string message)
    {
        ShellNotice.Title = title;
        ShellNotice.Message = message;
        ShellNotice.Severity = Microsoft.UI.Xaml.Controls.InfoBarSeverity.Success;
        ShellNotice.IsOpen = true;
        _noticeTimer?.Stop();
        _noticeTimer = new Microsoft.UI.Xaml.DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(6),
        };
        _noticeTimer.Tick += (_, _) =>
        {
            ShellNotice.IsOpen = false;
            _noticeTimer?.Stop();
        };
        _noticeTimer.Start();
    }
}