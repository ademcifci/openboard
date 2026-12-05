using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using OpenBoard.Core;
using OpenBoard_Win.Design;

namespace OpenBoard_Win;

public sealed class NewTaskDialog : ContentDialog
{
    private readonly string _storePath;
    private readonly string _projectId;
    private readonly TaskSummary? _editing;
    private readonly TextBox _titleBox;
    private readonly LiveMarkdownNotesControl _notesBox;
    private readonly TextBox _dueBox;
    private readonly ComboBox _laneBox;
    private readonly ComboBox _priorityBox;
    private readonly ComboBox _typeBox;
    private readonly ComboBox _moduleBox;
    private readonly StackPanel _labelsPanel;
    private readonly IReadOnlyList<LabelSummary> _labels;

    public TaskSummary? SavedTask { get; private set; }

    public NewTaskDialog(
        string storePath,
        string projectId,
        BoardSnapshot board,
        ProjectContext context,
        TaskSummary? editing = null)
    {
        _storePath = storePath;
        _projectId = projectId;
        _editing = editing;
        Title = editing is null ? "New task" : "Edit task";
        Tag = ShellDialogs.WideDialogTag;
        PrimaryButtonText = editing is null ? "Create" : "Save";
        CloseButtonText = "Cancel";
        DefaultButton = ContentDialogButton.Primary;
        _titleBox = new TextBox
        {
            Header = "Title",
            PlaceholderText = "What needs doing?",
            Text = editing?.Title ?? string.Empty,
        };
        DialogChrome.StyleField(_titleBox);
        _notesBox = new LiveMarkdownNotesControl { Text = editing?.Notes ?? string.Empty };
        var notesMode = new ToggleButton { Content = "Preview", Style = (Style)Application.Current.Resources["InspectorTabStyle"] };
        notesMode.Click += (_, _) => _notesBox.PreviewOnly = notesMode.IsChecked == true;
        _notesBox.PreviewModeChanged += (_, _) =>
        {
            notesMode.IsChecked = _notesBox.PreviewOnly;
            notesMode.Content = _notesBox.PreviewOnly ? "Edit" : "Preview";
        };
        var notesHeader = new Grid { ColumnDefinitions = { new ColumnDefinition(), new ColumnDefinition { Width = GridLength.Auto } } };
        notesHeader.Children.Add(DialogChrome.Section("Notes"));
        Grid.SetColumn(notesMode, 1);
        notesHeader.Children.Add(notesMode);
        var notesGroup = new StackPanel { Spacing = 4, Children = { notesHeader, _notesBox } };
        _dueBox = new TextBox
        {
            Header = "Due",
            PlaceholderText = "YYYY-MM-DD",
            Text = editing?.DueDate ?? string.Empty,
        };
        DialogChrome.StyleField(_dueBox);
        _laneBox = new ComboBox { Header = "Lane" };
        DialogChrome.StyleCombo(_laneBox);
        foreach (var lane in board.Lanes.OrderBy(lane => lane.SortOrder))
        {
            _laneBox.Items.Add(new ComboBoxItem { Content = lane.Name, Tag = lane.Id });
        }

        SelectCombo(_laneBox, editing?.LaneId ?? (board.Lanes.FirstOrDefault()?.Id ?? string.Empty));

        _priorityBox = new ComboBox { Header = "Priority" };
        DialogChrome.StyleCombo(_priorityBox);
        foreach (var value in new[] { "none", "low", "medium", "high", "urgent" })
        {
            _priorityBox.Items.Add(new ComboBoxItem { Content = value, Tag = value });
        }

        SelectCombo(_priorityBox, editing?.Priority ?? "none");

        _typeBox = new ComboBox { Header = "Type" };
        DialogChrome.StyleCombo(_typeBox);
        foreach (var value in new[] { "task", "bug", "feature", "improvement" })
        {
            _typeBox.Items.Add(new ComboBoxItem { Content = value, Tag = value });
        }

        SelectCombo(_typeBox, editing?.Kind ?? "task");

        _moduleBox = new ComboBox { Header = "Module" };
        DialogChrome.StyleCombo(_moduleBox);
        _moduleBox.Items.Add(new ComboBoxItem { Content = "(none)", Tag = string.Empty });
        foreach (var module in context.Modules.OrderBy(module => module.Name))
        {
            _moduleBox.Items.Add(new ComboBoxItem { Content = module.Name, Tag = module.Id });
        }

        SelectCombo(_moduleBox, editing?.ModuleId ?? string.Empty);

        _labels = context.Labels;
        var selectedLabels = editing?.LabelIds ?? [];
        _labelsPanel = new StackPanel { Spacing = 6 };
        if (_labels.Count == 0)
        {
            _labelsPanel.Children.Add(new TextBlock
            {
                Text = "No labels in this project.",
                Foreground = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["OpenBoardMutedBrush"],
                FontSize = 14,
            });
        }
        else
        {
            foreach (var label in _labels.OrderBy(label => label.Name))
            {
                _labelsPanel.Children.Add(new CheckBox
                {
                    Content = label.Name,
                    Tag = label.Id,
                    IsChecked = selectedLabels.Contains(label.Id),
                });
            }
        }

        var labelsGroup = new StackPanel { Spacing = 6 };
        labelsGroup.Children.Add(DialogChrome.Section("Labels"));
        labelsGroup.Children.Add(_labelsPanel);

        var saveError = new InfoBar { Severity = InfoBarSeverity.Error, IsOpen = false, IsClosable = true };
        Content = DialogChrome.Scroll(
            new StackPanel
            {
                Spacing = 18,
                HorizontalAlignment = HorizontalAlignment.Stretch,
                Children =
                {
                    saveError,
                    FormSection("Details", _titleBox, notesGroup),
                    FormSection(
                        "Properties",
                        _dueBox,
                        _laneBox,
                        _priorityBox,
                        _typeBox,
                        _moduleBox,
                        labelsGroup),
                },
            },
            maxHeight: 520);

        PrimaryButtonClick += async (_, args) =>
        {
            var title = _titleBox.Text.Trim();
            var laneId = ComboTag(_laneBox);
            if (title.Length == 0 || string.IsNullOrEmpty(laneId))
            {
                args.Cancel = true;
                _titleBox.Description = "Enter a title before saving.";
                return;
            }

            _titleBox.Description = string.Empty;
            var due = _dueBox.Text.Trim();
            if (due.Length > 0 && !DateOnly.TryParseExact(due, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture,
                    System.Globalization.DateTimeStyles.None, out var parsedDate))
            {
                args.Cancel = true;
                saveError.Title = "Invalid due date";
                saveError.Message = "Enter a valid date in YYYY-MM-DD format.";
                saveError.IsOpen = true;
                return;
            }

            var deferral = args.GetDeferral();
            IsPrimaryButtonEnabled = false;
            try
            {
                if (_editing is null)
                {
                    var request = BuildRequest(new TaskSummary { LaneId = laneId }, title, laneId);
                    var atTop = AppPreferences.NewTasksAtTop;
                    SavedTask = await Task.Run(() =>
                        StoreClient.CreateTaskWithFields(_storePath, _projectId, laneId, request, atTop));
                }
                else
                {
                    var request = BuildRequest(_editing, title, laneId);
                    var snapshot = await Task.Run(() =>
                        StoreClient.SaveTask(_storePath, _projectId, _editing.Id, request));
                    SavedTask = snapshot.Tasks.FirstOrDefault(task => task.Id == _editing.Id) ?? _editing;
                }
            }
            catch (Exception error)
            {
                args.Cancel = true;
                saveError.Title = "Could not save work item";
                saveError.Message = error.Message;
                saveError.IsOpen = true;
            }
            finally
            {
                IsPrimaryButtonEnabled = true;
                deferral.Complete();
            }
        };
    }

    private SaveTaskRequest BuildRequest(TaskSummary task, string title, string laneId)
    {
        var moduleTag = ComboTag(_moduleBox);
        var due = _dueBox.Text.Trim();
        return new SaveTaskRequest
        {
            Title = title,
            Notes = _notesBox.Text,
            Priority = ComboTag(_priorityBox) ?? task.Priority,
            Kind = ComboTag(_typeBox) ?? task.Kind,
            ModuleId = string.IsNullOrEmpty(moduleTag) ? null : moduleTag,
            DueDate = string.IsNullOrEmpty(due) ? null : due,
            LabelIds = SelectedLabelIds(),
            MoveToLaneId = laneId != task.LaneId ? laneId : null,
            Expected = _editing,
        };
    }

    private List<string> SelectedLabelIds()
    {
        var ids = new List<string>();
        foreach (var child in _labelsPanel.Children)
        {
            if (child is CheckBox { IsChecked: true, Tag: string id })
            {
                ids.Add(id);
            }
        }

        return ids;
    }

    private static StackPanel FormSection(string title, params UIElement[] children)
    {
        var stack = new StackPanel { Spacing = 10, HorizontalAlignment = HorizontalAlignment.Stretch };
        stack.Children.Add(DialogChrome.Section(title));
        foreach (var child in children)
        {
            stack.Children.Add(DialogChrome.EnsureLabeled(child));
        }

        return stack;
    }

    private static string? ComboTag(ComboBox box) =>
        (box.SelectedItem as ComboBoxItem)?.Tag as string;

    private static void SelectCombo(ComboBox box, string? tag)
    {
        foreach (var item in box.Items)
        {
            if (item is ComboBoxItem combo && (combo.Tag as string ?? string.Empty) == (tag ?? string.Empty))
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
}
