using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using OpenBoard.Core;

namespace OpenBoard_Win;

public sealed partial class OverviewPage : Page
{
    private ProjectNavigationArgs? _args;

    public OverviewPage()
    {
        InitializeComponent();
        Loaded += OnLoaded;
        SizeChanged += (_, _) => UpdateStatsLayout();
    }

    protected override void OnNavigatedTo(Microsoft.UI.Xaml.Navigation.NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        _args = e.Parameter as ProjectNavigationArgs;
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (_args is null)
        {
            return;
        }

        TitleText.Text = _args.Project.Name;
        SubtitleText.Text = $"{_args.Project.Key} · space overview";
        KeyText.Text = _args.Project.Key;
        if (!string.IsNullOrWhiteSpace(_args.Project.Notes))
        {
            NotesText.Text = _args.Project.Notes;
            NotesText.Visibility = Visibility.Visible;
        }

        try
        {
            var board = await Task.Run(() =>
                StoreClient.LoadBoard(_args.StorePath, _args.Project.Id));
            var laneStatus = board.Lanes.ToDictionary(lane => lane.Id, lane => lane.Status);
            bool IsDone(TaskSummary task) =>
                laneStatus.TryGetValue(task.LaneId, out var status)
                && status.Equals("done", StringComparison.OrdinalIgnoreCase);
            bool IsDoing(TaskSummary task) =>
                laneStatus.TryGetValue(task.LaneId, out var status)
                && status.Equals("doing", StringComparison.OrdinalIgnoreCase);

            var open = board.Tasks.Where(task => !IsDone(task)).ToList();
            var done = board.Tasks.Count - open.Count;
            var overdue = open.Count(task =>
                task.DueDate is not null && IsOverdue(task.DueDate));
            var doing = open.Count(IsDoing);
            var percent = board.Tasks.Count == 0 ? 0 : (int)Math.Round(100.0 * done / board.Tasks.Count);

            OpenCountText.Text = open.Count.ToString();
            DoingCountText.Text = doing.ToString();
            OverdueCountText.Text = overdue.ToString();
            DoneCountText.Text = done.ToString();
            DoneProgress.Value = percent;
            ProgressCaption.Text = $"{percent}% complete · {board.Tasks.Count} total";
        }
        catch
        {
            OpenCountText.Text = "—";
            DoingCountText.Text = "—";
            OverdueCountText.Text = "—";
            DoneCountText.Text = "—";
            ProgressCaption.Text = "Could not load board.";
        }

        UpdateStatsLayout();
    }

    private void UpdateStatsLayout()
    {
        var narrow = ActualWidth < 720;
        StatsGrid.ColumnDefinitions.Clear();
        StatsGrid.RowDefinitions.Clear();
        if (narrow)
        {
            StatsGrid.RowDefinitions.Add(new RowDefinition());
            StatsGrid.RowDefinitions.Add(new RowDefinition());
            StatsGrid.ColumnDefinitions.Add(new ColumnDefinition());
            StatsGrid.ColumnDefinitions.Add(new ColumnDefinition());
            for (var i = 0; i < StatsGrid.Children.Count; i++)
            {
                var child = StatsGrid.Children[i] as FrameworkElement;
                if (child is null)
                {
                    continue;
                }

                Grid.SetColumn(child, i % 2);
                Grid.SetRow(child, i / 2);
                child.Margin = i < StatsGrid.Children.Count - 2 ? new Thickness(0, 0, 0, 10) : new Thickness(0);
            }

            return;
        }

        StatsGrid.ColumnDefinitions.Add(new ColumnDefinition());
        StatsGrid.ColumnDefinitions.Add(new ColumnDefinition());
        StatsGrid.ColumnDefinitions.Add(new ColumnDefinition());
        StatsGrid.ColumnDefinitions.Add(new ColumnDefinition());
        for (var i = 0; i < StatsGrid.Children.Count; i++)
        {
            if (StatsGrid.Children[i] is FrameworkElement child)
            {
                Grid.SetColumn(child, i);
                Grid.SetRow(child, 0);
                child.Margin = new Thickness(0);
            }
        }
    }

    private void OnOpenBoardClick(object sender, RoutedEventArgs e)
    {
        if (_args is null || App.MainWindowInstance is not MainWindow shell)
        {
            return;
        }

        shell.OpenProject(_args.Project, tab: ProjectPageTab.Board);
    }

    private void OnOpenModulesClick(object sender, RoutedEventArgs e)
    {
        if (_args is null || App.MainWindowInstance is not MainWindow shell)
        {
            return;
        }

        shell.OpenProject(_args.Project, tab: ProjectPageTab.Modules);
    }

    private static bool IsOverdue(string due) =>
        DateOnly.TryParse(due, out var date) && date < DateOnly.FromDateTime(DateTime.Today);
}