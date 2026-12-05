using Microsoft.UI.Xaml.Controls;
using OpenBoard.Core;

namespace OpenBoard_Win;

public sealed partial class BoardPage
{
    private void AttachTaskContextMenu(Border border, TaskSummary task)
    {
        var flyout = new MenuFlyout();
        var open = new MenuFlyoutItem { Text = "Open editor" };
        open.Click += async (_, _) =>
        {
            SelectTask(task);
            if (App.MainWindowInstance is MainWindow shell)
            {
                await shell.ShowTaskEditorAsync();
            }
        };
        var done = new MenuFlyoutItem { Text = "Mark done" };
        done.Click += async (_, _) =>
        {
            SelectTask(task);
            await MarkSelectedDoneAsync();
        };
        var archive = new MenuFlyoutItem { Text = "Archive" };
        archive.Click += async (_, _) =>
        {
            SelectTask(task);
            await ArchiveTaskAsync(task);
        };
        flyout.Items.Add(open);
        flyout.Items.Add(new MenuFlyoutSeparator());
        flyout.Items.Add(done);
        flyout.Items.Add(archive);
        border.ContextFlyout = flyout;
    }

    private async Task ArchiveTaskAsync(TaskSummary task)
    {
        if (_args is null)
        {
            return;
        }

        try
        {
            BeginStoreMutation();
            var snapshot = await Task.Run(() =>
                StoreClient.ArchiveTask(_args.StorePath, _args.Project.Id, task.Id));
            await UiThread.InvokeAsync(DispatcherQueue, () =>
            {
                ClearTaskSelection();
                ApplyBoard(snapshot, reselect: false);
                ShowBoardStatus($"{task.Label(_args.Project.Key)} archived.", error: false);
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
}