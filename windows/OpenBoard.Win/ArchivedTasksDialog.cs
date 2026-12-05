using Microsoft.UI.Xaml.Controls;
using OpenBoard.Core;
using OpenBoard_Win.Design;

namespace OpenBoard_Win;

public sealed class ArchivedTasksDialog : ContentDialog
{
    private readonly string _storePath;
    private readonly string _projectId;
    private readonly string _projectKey;
    private readonly ListView _list;
    private readonly TextBlock _status = DialogChrome.Hint(string.Empty);

    public string? RestoredTaskId { get; private set; }

    public ArchivedTasksDialog(string storePath, string projectId, string projectKey)
    {
        _storePath = storePath;
        _projectId = projectId;
        _projectKey = projectKey;
        Title = "Archived tasks";
        PrimaryButtonText = "Restore";
        CloseButtonText = "Close";
        DefaultButton = ContentDialogButton.Primary;
        IsPrimaryButtonEnabled = false;

        _list = new ListView
        {
            MinHeight = 180,
            SelectionMode = ListViewSelectionMode.Single,
            DisplayMemberPath = nameof(ArchivedRow.Label),
        };
        _list.SelectionChanged += (_, _) => IsPrimaryButtonEnabled = _list.SelectedItem is ArchivedRow;

        Content = DialogChrome.Scroll(DialogChrome.Panel(new StackPanel { Spacing = 8, Children = { _status, _list } }));

        PrimaryButtonClick += (_, args) =>
        {
            if (_list.SelectedItem is not ArchivedRow)
            {
                args.Cancel = true;
                return;
            }

            RestoredTaskId = (_list.SelectedItem as ArchivedRow)!.Task.Id;
        };

        Loaded += async (_, _) => await LoadAsync();
    }

    private async Task LoadAsync()
    {
        try
        {
            var tasks = await Task.Run(() => StoreClient.LoadArchivedTasks(_storePath, _projectId));
            var rows = tasks
                .OrderByDescending(task => task.Number)
                .Select(task => new ArchivedRow(_projectKey, task))
                .ToList();
            _list.ItemsSource = rows;
            _status.Text = rows.Count == 0 ? "No archived work items." : "Select a work item to restore.";
        }
        catch (Exception error)
        {
            _list.ItemsSource = null;
            _status.Text = $"Could not load archived work items: {error.Message}";
        }
    }

    private sealed record ArchivedRow(string ProjectKey, TaskSummary Task)
    {
        public string Label => $"{ProjectKey}-{Task.Number}  {Task.Title}";
    }
}
