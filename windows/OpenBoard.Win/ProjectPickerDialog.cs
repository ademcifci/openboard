using Microsoft.UI.Xaml.Controls;
using OpenBoard.Core;
using OpenBoard_Win.Design;

namespace OpenBoard_Win;

public sealed class ProjectPickerDialog : ContentDialog
{
    public ProjectSummary? PickedProject { get; private set; }

    public ProjectPickerDialog(IReadOnlyList<ProjectSummary> projects)
    {
        Title = "All projects";
        PrimaryButtonText = "Open";
        CloseButtonText = "Cancel";
        DefaultButton = ContentDialogButton.Primary;

        var list = new ListView
        {
            MinHeight = 220,
            SelectionMode = ListViewSelectionMode.Single,
            ItemsSource = projects,
            DisplayMemberPath = nameof(ProjectSummary.Name),
        };
        list.DoubleTapped += (_, _) =>
        {
            if (list.SelectedItem is ProjectSummary project)
            {
                PickedProject = project;
                Hide();
            }
        };

        var body = new StackPanel
        {
            Spacing = 10,
            Children =
            {
                DialogChrome.Hint("Jump to a project. Ctrl+Shift+P anytime."),
                list,
            },
        };

        Content = DialogChrome.Scroll(DialogChrome.Panel(body));

        PrimaryButtonClick += (_, args) =>
        {
            if (list.SelectedItem is ProjectSummary project)
            {
                PickedProject = project;
                return;
            }

            args.Cancel = true;
        };

        Opened += (_, _) =>
        {
            if (list.Items.Count > 0)
            {
                list.SelectedIndex = 0;
            }
        };
    }
}
