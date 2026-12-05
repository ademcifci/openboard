using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Automation;
using Windows.System;

namespace OpenBoard_Win;

/// <summary>Split notes editor with live Markdown preview (WinUI-native, no AppKit port).</summary>
public sealed class LiveMarkdownNotesControl : UserControl
{
    private readonly TextBox _editor;
    private readonly StackPanel _previewHost;
    private readonly Border _previewChrome;
    private readonly ScrollViewer _toolbar;
    private readonly Grid _toolbarHost;
    private bool _suppressEvents;

    public LiveMarkdownNotesControl()
    {
        _editor = new TextBox
        {
            AcceptsReturn = true,
            MinHeight = 120,
            MaxHeight = 240,
            PlaceholderText = "Markdown notes (Ctrl+B bold, Ctrl+I italic)…",
            TextWrapping = TextWrapping.Wrap,
            Style = (Style)Application.Current.Resources["OpenBoardFieldStyle"],
        };
        _previewHost = new StackPanel { Spacing = 4 };
        _previewChrome = new Border
        {
            Padding = new Thickness(10),
            Background = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["OpenBoardComposerBrush"],
            BorderBrush = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["OpenBoardDividerBrush"],
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            Child = _previewHost,
            Visibility = Visibility.Collapsed,
        };

        var tools = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4 };
        AddTool(tools, "H1", "Heading 1", () => PrefixLines("# "));
        AddTool(tools, "H2", "Heading 2", () => PrefixLines("## "));
        AddTool(tools, "B", "Bold (Ctrl+B)", () => WrapSelection("**", "**"));
        AddTool(tools, "I", "Italic (Ctrl+I)", () => WrapSelection("*", "*"));
        AddTool(tools, "• List", "Bulleted list", () => PrefixLines("- "));
        AddTool(tools, "1. List", "Numbered list", () => PrefixLines("1. ", numbered: true));
        AddTool(tools, "☐ List", "Checklist", () => PrefixLines("- [ ] "));
        AddTool(tools, "Quote", "Quote", () => PrefixLines("> "));
        AddTool(tools, "Code", "Inline code", () => WrapSelection("`", "`"));
        AddTool(tools, "Link", "Link", InsertLink);
        _toolbar = new ScrollViewer
        {
            Name = "MarkdownToolbarScroll",
            Content = tools,
            HorizontalScrollMode = ScrollMode.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            VerticalScrollMode = ScrollMode.Disabled,
        };
        var more = new Button
        {
            Name = "MarkdownToolbarMore",
            Content = "More ›",
            Padding = new Thickness(9, 0, 9, 0),
            Style = (Style)Application.Current.Resources["BoardToolbarButtonStyle"],
            Visibility = Visibility.Collapsed,
            Margin = new Thickness(4, 0, 0, 0),
        };
        AutomationProperties.SetName(more, "More formatting options");
        ToolTipService.SetToolTip(more, "More formatting options");
        void UpdateMore()
        {
            var visibility = _toolbar.ScrollableWidth > 1 ? Visibility.Visible : Visibility.Collapsed;
            if (more.Visibility != visibility) more.Visibility = visibility;
            var label = _toolbar.HorizontalOffset >= _toolbar.ScrollableWidth - 1 ? "‹ Start" : "More ›";
            if (!Equals(more.Content, label)) more.Content = label;
        }
        more.Click += (_, _) => _toolbar.ChangeView(
            _toolbar.HorizontalOffset >= _toolbar.ScrollableWidth - 1 ? 0 : _toolbar.ScrollableWidth, null, null);
        _toolbar.SizeChanged += (_, _) => UpdateMore();
        _toolbar.ViewChanged += (_, _) => UpdateMore();
        _toolbar.LayoutUpdated += (_, _) => UpdateMore();
        _toolbarHost = new Grid { Margin = new Thickness(0, 0, 0, 6), ColumnDefinitions =
            { new ColumnDefinition(), new ColumnDefinition { Width = GridLength.Auto } } };
        _toolbarHost.Children.Add(_toolbar);
        Grid.SetColumn(more, 1);
        _toolbarHost.Children.Add(more);
        _editor.SizeChanged += (_, _) =>
        {
            if (_editor.ActualWidth > 0) _toolbarHost.Width = _editor.ActualWidth;
        };
        _previewChrome.Margin = new Thickness(0, 8, 0, 0);
        _previewChrome.MinHeight = 56;
        Content = new StackPanel { Children = { _toolbarHost, _editor, _previewChrome } };

        _editor.TextChanged += (_, _) =>
        {
            if (_suppressEvents)
            {
                return;
            }

            RefreshPreview();
            TextChanged?.Invoke(this, EventArgs.Empty);
        };
        var bold = new KeyboardAccelerator { Key = VirtualKey.B, Modifiers = VirtualKeyModifiers.Control };
        bold.Invoked += (_, args) => { WrapSelection("**", "**"); args.Handled = true; };
        var italic = new KeyboardAccelerator { Key = VirtualKey.I, Modifiers = VirtualKeyModifiers.Control };
        italic.Invoked += (_, args) => { WrapSelection("*", "*"); args.Handled = true; };
        _editor.KeyboardAccelerators.Add(bold);
        _editor.KeyboardAccelerators.Add(italic);
        _previewChrome.Tapped += OnPreviewTapped;
        RefreshPreview();
    }

    public event EventHandler? TextChanged;
    public event EventHandler? PreviewModeChanged;

    public string Text
    {
        get => _editor.Text;
        set
        {
            if (_editor.Text == value)
            {
                return;
            }

            _suppressEvents = true;
            _editor.Text = value;
            _suppressEvents = false;
            RefreshPreview();
        }
    }

    public bool PreviewOnly
    {
        get => _editor.Visibility == Visibility.Collapsed;
        set
        {
            var changed = PreviewOnly != value;
            _editor.Visibility = value ? Visibility.Collapsed : Visibility.Visible;
            _toolbarHost.Visibility = value ? Visibility.Collapsed : Visibility.Visible;
            _previewChrome.Visibility = value || !string.IsNullOrWhiteSpace(_editor.Text)
                ? Visibility.Visible : Visibility.Collapsed;
            _previewChrome.MinHeight = value ? 120 : 56;
            if (changed) PreviewModeChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public void FocusEditor() => _editor.Focus(FocusState.Programmatic);

    public void WrapSelection(string before, string after)
    {
        var text = _editor.Text;
        var start = Math.Min(_editor.SelectionStart, text.Length);
        var length = Math.Min(_editor.SelectionLength, text.Length - start);
        var selected = text.Substring(start, length);
        var replacement = before + selected + after;
        _editor.SelectedText = replacement;
        _editor.SelectionStart = start + before.Length;
        _editor.SelectionLength = selected.Length;
        _editor.Focus(FocusState.Programmatic);
    }

    private static void AddTool(StackPanel toolbar, string label, string description, Action action)
    {
        var button = new Button
        {
            Content = label,
            MinWidth = 36,
            Padding = new Thickness(9, 0, 9, 0),
            Style = (Style)Application.Current.Resources["BoardToolbarButtonStyle"],
        };
        AutomationProperties.SetName(button, description);
        ToolTipService.SetToolTip(button, description);
        button.Click += (_, _) => action();
        toolbar.Children.Add(button);
    }

    private void PrefixLines(string prefix, bool numbered = false)
    {
        var text = _editor.Text;
        var start = Math.Min(_editor.SelectionStart, text.Length);
        var end = Math.Min(start + _editor.SelectionLength, text.Length);
        var separators = new[] { '\r', '\n' };
        var first = start == 0 ? 0 : text.LastIndexOfAny(separators, start - 1) + 1;
        var lastSearch = end > start && (text[end - 1] == '\n' || text[end - 1] == '\r') ? end - 1 : end;
        if (lastSearch < text.Length && lastSearch > start && text[lastSearch] == '\n' && text[lastSearch - 1] == '\r') lastSearch--;
        var next = text.IndexOfAny(separators, lastSearch);
        var last = next < 0 ? text.Length : next;
        var lines = System.Text.RegularExpressions.Regex.Split(text[first..last], "(\\r\\n|\\r|\\n)");
        var replacement = string.Concat(lines.Select((line, index) => index % 2 == 1 ? line
            : (numbered ? $"{index / 2 + 1}. " : prefix) + line));
        _editor.Select(first, last - first);
        _editor.SelectedText = replacement;
        _editor.Select(first, replacement.Length);
        _editor.Focus(FocusState.Programmatic);
    }

    private void InsertLink()
    {
        var start = _editor.SelectionStart;
        var selected = _editor.SelectedText;
        var label = string.IsNullOrEmpty(selected) ? "link text" : selected;
        _editor.SelectedText = $"[{label}](https://)";
        _editor.Select(start + label.Length + 3, 8);
        _editor.Focus(FocusState.Programmatic);
    }

    private void OnPreviewTapped(object sender, TappedRoutedEventArgs e)
    {
        if (!PreviewOnly)
        {
            return;
        }

        PreviewOnly = false;
        FocusEditor();
        e.Handled = true;
    }

    private void RefreshPreview()
    {
        MarkdownPreview.Populate(_previewHost, _editor.Text);
        _previewChrome.Visibility = PreviewOnly || !string.IsNullOrWhiteSpace(_editor.Text)
            ? Visibility.Visible : Visibility.Collapsed;
    }
}
