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

        _list = new ListView
        {
            MinHeight = 280,
            SelectionMode = ListViewSelectionMode.Single,
            DisplayMemberPath = nameof(ArchivedRow.Label),
        };

        Content = DialogChrome.Scroll(DialogChrome.Panel(_list));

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
            _list.ItemsSource = tasks
                .OrderByDescending(task => task.Number)
                .Select(task => new ArchivedRow(_projectKey, task))
                .ToList();
        }
        catch (Exception error)
        {
            _list.ItemsSource = new[] { new ArchivedRow(_projectKey, new TaskSummary { Title = error.Message }) };
        }
    }

    private sealed record ArchivedRow(string ProjectKey, TaskSummary Task)
    {
        public string Label => $"{ProjectKey}-{Task.Number}  {Task.Title}";
    }
}