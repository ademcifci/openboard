using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace OpenBoard_Win.Design;

internal static class PageLayout
{
    public static void FitContent(object sender, SizeChangedEventArgs e)
    {
        if (sender is ScrollViewer { Content: FrameworkElement content } scroll && e.NewSize.Width > 0)
            content.Width = Math.Max(0, Math.Min(content.MaxWidth, e.NewSize.Width - scroll.Padding.Left - scroll.Padding.Right));
    }
}
