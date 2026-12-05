using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;

namespace OpenBoard_Win;

/// <summary>Split notes editor with live Markdown preview (WinUI-native, no AppKit port).</summary>
public sealed class LiveMarkdownNotesControl : UserControl
{
    private readonly TextBox _editor;
    private readonly StackPanel _previewHost;
    private readonly Border _previewChrome;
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

        var root = new Grid
        {
            RowDefinitions =
            {
                new RowDefinition { Height = GridLength.Auto },
                new RowDefinition { Height = new GridLength(1, GridUnitType.Star) },
            },
        };
        Grid.SetRow(_editor, 0);
        Grid.SetRow(_previewChrome, 1);
        _previewChrome.Margin = new Thickness(0, 8, 0, 0);
        _previewChrome.MinHeight = 56;
        root.Children.Add(_editor);
        root.Children.Add(_previewChrome);
        Content = root;

        _editor.TextChanged += (_, _) =>
        {
            if (_suppressEvents)
            {
                return;
            }

            RefreshPreview();
            TextChanged?.Invoke(this, EventArgs.Empty);
        };
        _previewChrome.Tapped += OnPreviewTapped;
        RefreshPreview();
    }

    public event EventHandler? TextChanged;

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
            _editor.Visibility = value ? Visibility.Collapsed : Visibility.Visible;
            _previewChrome.Visibility = value ? Visibility.Visible : Visibility.Collapsed;
            _editor.MaxHeight = value ? 240 : 240;
            _previewChrome.MinHeight = value ? 120 : 56;
        }
    }

    public void FocusEditor() => _editor.Focus(FocusState.Programmatic);

    public void WrapSelection(string before, string after)
    {
        var text = _editor.Text;
        var start = Math.Min(_editor.SelectionStart, text.Length);
        var length = Math.Min(_editor.SelectionLength, text.Length - start);
        if (length == 0)
        {
            return;
        }

        var selected = text.Substring(start, length);
        var replacement = before + selected + after;
        _suppressEvents = true;
        _editor.Text = text[..start] + replacement + text[(start + length)..];
        _editor.SelectionStart = start + before.Length;
        _editor.SelectionLength = selected.Length;
        _suppressEvents = false;
        RefreshPreview();
        TextChanged?.Invoke(this, EventArgs.Empty);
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

    private void RefreshPreview() => MarkdownPreview.Populate(_previewHost, _editor.Text);
}