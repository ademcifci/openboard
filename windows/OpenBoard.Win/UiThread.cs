using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;

namespace OpenBoard_Win;

/// <summary>WinUI objects (brushes, bindings) must be touched on the UI thread.</summary>
internal static class UiThread
{
    public static async Task InvokeAsync(DispatcherQueue queue, Action action)
    {
        if (queue.HasThreadAccess)
        {
            action();
            return;
        }

        var tcs = new TaskCompletionSource();
        queue.TryEnqueue(DispatcherQueuePriority.Normal, () =>
        {
            try
            {
                action();
                tcs.TrySetResult();
            }
            catch (Exception error)
            {
                tcs.TrySetException(error);
            }
        });
        await tcs.Task.ConfigureAwait(false);
    }

    public static DispatcherQueue For(UIElement element) => element.DispatcherQueue;
}