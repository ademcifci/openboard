using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using OpenBoard.Core;
using OpenBoard_Win.Design;

namespace OpenBoard_Win;

public sealed class NewTaskDialog : ContentDialog
{
    private readonly string _storePath;
    private readonly string _projectId;
    private readonly TaskSummary? _editing;
    private readonly TextBox _titleBox;
    private readonly TextBox _notesBox;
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
        _notesBox = new TextBox
        {
            Header = "Notes",
            AcceptsReturn = true,
            MinHeight = 96,
            Text = editing?.Notes ?? string.Empty,
            TextWrapping = TextWrapping.Wrap,
        };
        DialogChrome.StyleField(_notesBox);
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
                FontSize = 12,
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

        Content = DialogChrome.Scroll(
            new StackPanel
            {
                Spacing = 18,
                HorizontalAlignment = HorizontalAlignment.Stretch,
                Children =
                {
                    FormSection("Details", _titleBox, _notesBox),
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
                return;
            }

            try
            {
                if (_editing is null)
                {
                    var snapshot = await Task.Run(() =>
                        StoreClient.CreateTask(_storePath, laneId, title));
                    var created = snapshot.Tasks
                        .Where(task => task.LaneId == laneId && task.Title == title)
                        .OrderByDescending(task => task.SortOrder)
                        .FirstOrDefault();
                    if (created is null)
                    {
                        args.Cancel = true;
                        return;
                    }

                    SavedTask = await ApplyFieldsAsync(created, laneId);
                }
                else
                {
                    var request = BuildRequest(_editing, title, laneId);
                    var snapshot = await Task.Run(() =>
                        StoreClient.SaveTask(_storePath, _projectId, _editing.Id, request));
                    SavedTask = snapshot.Tasks.FirstOrDefault(task => task.Id == _editing.Id) ?? _editing;
                }
            }
            catch
            {
                args.Cancel = true;
            }
        };
    }

    private async Task<TaskSummary> ApplyFieldsAsync(TaskSummary task, string laneId)
    {
        var request = BuildRequest(task, task.Title, laneId);
        if (RequestIsDefault(task, request))
        {
            return task;
        }

        var snapshot = await Task.Run(() =>
            StoreClient.SaveTask(_storePath, _projectId, task.Id, request));
        return snapshot.Tasks.FirstOrDefault(t => t.Id == task.Id) ?? task;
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

    private static bool RequestIsDefault(TaskSummary task, SaveTaskRequest request) =>
        request.Title == task.Title
        && request.Notes == task.Notes
        && request.Priority == task.Priority
        && request.Kind == task.Kind
        && request.ModuleId == task.ModuleId
        && request.DueDate == task.DueDate
        && request.MoveToLaneId is null
        && LabelIdsMatch(task.LabelIds, request.LabelIds);

    private static bool LabelIdsMatch(IReadOnlyList<string> left, IReadOnlyList<string>? right)
    {
        var a = left.OrderBy(id => id).ToList();
        var b = (right ?? []).OrderBy(id => id).ToList();
        return a.SequenceEqual(b);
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