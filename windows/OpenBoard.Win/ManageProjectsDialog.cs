using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using OpenBoard.Core;
using OpenBoard_Win.Design;

namespace OpenBoard_Win;

public sealed class ManageProjectsDialog : ContentDialog
{
    private readonly string _storePath;
    private readonly ListView _activeList;
    private readonly ListView _archivedList;
    private List<ProjectSummary> _active = [];
    private List<ProjectSummary> _archived = [];

    public ManageProjectsDialog(string storePath)
    {
        _storePath = storePath;
        Title = "Manage projects";
        CloseButtonText = "Done";

        _activeList = new ListView
        {
            MinHeight = 120,
            SelectionMode = ListViewSelectionMode.Single,
            DisplayMemberPath = nameof(ProjectSummary.Name),
        };
        _archivedList = new ListView
        {
            MinHeight = 90,
            SelectionMode = ListViewSelectionMode.Single,
            DisplayMemberPath = nameof(ProjectSummary.Name),
        };

        var moveUp = new Button { Content = "Move up" };
        var moveDown = new Button { Content = "Move down" };
        var archive = new Button { Content = "Archive" };
        var restore = new Button { Content = "Restore" };
        void UpdateButtons()
        {
            var index = _activeList.SelectedIndex;
            moveUp.IsEnabled = index > 0;
            moveDown.IsEnabled = index >= 0 && index < _activeList.Items.Count - 1;
            archive.IsEnabled = index >= 0;
            restore.IsEnabled = _archivedList.SelectedIndex >= 0;
        }
        _activeList.SelectionChanged += (_, _) => UpdateButtons();
        _archivedList.SelectionChanged += (_, _) => UpdateButtons();
        UpdateButtons();
        moveUp.Click += async (_, _) => await MoveSelectedAsync(_activeList, -1);
        moveDown.Click += async (_, _) => await MoveSelectedAsync(_activeList, 1);
        archive.Click += async (_, _) => await ArchiveSelectedAsync();
        restore.Click += async (_, _) => await RestoreSelectedAsync();

        foreach (var button in new[] { moveUp, moveDown, archive, restore })
        {
            button.Style = (Style)Application.Current.Resources["BoardToolbarButtonStyle"];
        }

        restore.Style = (Style)Application.Current.Resources["ObAccentButtonStyle"];

        var body = new StackPanel
        {
            Spacing = 12,
            Children =
            {
                DialogChrome.Hint(
                    "Reorder active projects, archive ones you do not need in the sidebar, or restore archived projects."),
                DialogChrome.Section("Active"),
                _activeList,
                new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    Spacing = 8,
                    Children = { moveUp, moveDown, archive },
                },
                DialogChrome.Section("Archived"),
                _archivedList,
                restore,
            },
        };

        Content = DialogChrome.Scroll(DialogChrome.Panel(body), 520);

        Opened += async (_, _) => await ReloadAsync();
    }

    private async Task ReloadAsync()
    {
        try
        {
            var all = (await Task.Run(() => StoreClient.LoadAllProjects(_storePath))).ToList();
            _active = all.Where(project => !project.Archived).ToList();
            _archived = all.Where(project => project.Archived).ToList();
            _activeList.ItemsSource = _active.ToList();
            _archivedList.ItemsSource = _archived.ToList();
        }
        catch
        {
            _activeList.ItemsSource = null;
            _archivedList.ItemsSource = null;
        }
    }

    private ProjectSummary? Selected(ListView list) => list.SelectedItem as ProjectSummary;

    private async Task MoveSelectedAsync(ListView list, int delta)
    {
        if (Selected(list) is not { } project)
        {
            return;
        }

        var index = _active.FindIndex(item => item.Id == project.Id);
        if (index < 0)
        {
            return;
        }

        var target = index + delta;
        if (target < 0 || target >= _active.Count)
        {
            return;
        }

        try
        {
            _active = (await Task.Run(() =>
                StoreClient.MoveProject(_storePath, project.Id, (uint)target))).ToList();
            await ReloadAsync();
            _activeList.SelectedItem = _active.FirstOrDefault(item => item.Id == project.Id);
        }
        catch
        {
            // Ignore.
        }
    }

    private async Task ArchiveSelectedAsync()
    {
        if (Selected(_activeList) is not { } project)
        {
            return;
        }

        try
        {
            await Task.Run(() => StoreClient.SetProjectArchived(_storePath, project.Id, true));
            await ReloadAsync();
        }
        catch
        {
            // Ignore.
        }
    }

    private async Task RestoreSelectedAsync()
    {
        if (Selected(_archivedList) is not { } project)
        {
            return;
        }

        try
        {
            await Task.Run(() => StoreClient.SetProjectArchived(_storePath, project.Id, false));
            await ReloadAsync();
        }
        catch
        {
            // Ignore.
        }
    }
}
