using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using OpenBoard.Core;
using OpenBoard_Win.Design;

namespace OpenBoard_Win;

public sealed partial class LabelsPage : Page
{
    private static readonly string[] LabelColors = ["gray", "pink", "indigo", "blue", "green", "orange", "red"];

    private ProjectNavigationArgs? _args;
    private bool _pageLoaded;

    public LabelsPage()
    {
        InitializeComponent();
        Loaded += OnLoaded;
    }

    protected override void OnNavigatedTo(Microsoft.UI.Xaml.Navigation.NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        _args = e.Parameter as ProjectNavigationArgs;
        if (_pageLoaded && _args is not null)
        {
            _ = ReloadOnNavigateAsync();
        }
    }

    private async Task ReloadOnNavigateAsync()
    {
        try
        {
            var context = await Task.Run(() =>
                StoreClient.LoadProjectContext(_args!.StorePath, _args.Project.Id));
            BindLabels(context);
        }
        catch (Exception error)
        {
            LabelsStatus.Text = error.Message;
        }
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (_args is null)
        {
            return;
        }

        if (NewLabelColorBox.Items.Count == 0)
        {
            foreach (var color in LabelColors)
            {
                NewLabelColorBox.Items.Add(new ComboBoxItem { Content = color, Tag = color });
            }

            NewLabelColorBox.SelectedIndex = 1;
        }

        _pageLoaded = true;
        try
        {
            var context = await Task.Run(() =>
                StoreClient.LoadProjectContext(_args.StorePath, _args.Project.Id));
            BindLabels(context);
        }
        catch (Exception error)
        {
            LabelList.ItemsSource = null;
            LabelsStatus.Text = error.Message;
        }
    }

    private async void OnCreateLabelClick(object sender, RoutedEventArgs e)
    {
        if (_args is null)
        {
            return;
        }

        var name = NewLabelBox.Text.Trim();
        if (name.Length == 0)
        {
            return;
        }

        var color = (NewLabelColorBox.SelectedItem as ComboBoxItem)?.Tag as string ?? "pink";
        try
        {
            var context = await Task.Run(() =>
                StoreClient.CreateLabel(_args.StorePath, _args.Project.Id, name, color));
            NewLabelBox.Text = string.Empty;
            BindLabels(context);
            LabelsStatus.Text = string.Empty;
        }
        catch (Exception error)
        {
            LabelsStatus.Text = error.Message;
        }
    }

    private async void OnRenameLabelClick(object sender, RoutedEventArgs e)
    {
        if (_args is null || sender is not Button { Tag: LabelListRow row })
        {
            return;
        }

        var box = new TextBox { Text = row.Name, Header = "Label name" };
        DialogChrome.StyleField(box);
        var dialog = new ContentDialog
        {
            Title = "Rename label",
            Content = DialogChrome.EnsureLabeled(box),
            PrimaryButtonText = "Save",
            CloseButtonText = "Cancel",
            XamlRoot = XamlRoot,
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

        try
        {
            var context = await Task.Run(() =>
                StoreClient.UpdateLabel(_args.StorePath, _args.Project.Id, row.Id, name, row.Color));
            BindLabels(context);
        }
        catch (Exception error)
        {
            LabelsStatus.Text = error.Message;
        }
    }

    private async void OnDeleteLabelClick(object sender, RoutedEventArgs e)
    {
        if (_args is null || sender is not Button { Tag: string id })
        {
            return;
        }

        var dialog = new ContentDialog
        {
            Title = "Delete label",
            Content = "Remove this label from the project? Tasks keep their other labels.",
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
            var context = await Task.Run(() =>
                StoreClient.DeleteLabel(_args.StorePath, _args.Project.Id, id));
            BindLabels(context);
        }
        catch (Exception error)
        {
            LabelsStatus.Text = error.Message;
        }
    }

    private void BindLabels(ProjectContext context)
    {
        LabelList.ItemsSource = context.Labels
            .OrderBy(label => label.Name)
            .Select(label => new LabelListRow(
                label.Id,
                label.Name,
                label.Color,
                ObTheme.Brush(ProjectTheme.TokenColor(label.Color))))
            .ToList();
    }

    private void OnLabelClick(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string id }
            && App.MainWindowInstance is MainWindow shell)
        {
            shell.FocusBoardWithLabel(id);
        }
    }
}
