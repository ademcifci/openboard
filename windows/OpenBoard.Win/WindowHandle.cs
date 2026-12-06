using WinRT.Interop;

namespace OpenBoard_Win;

internal static class WindowHandle
{
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern uint GetDpiForWindow(nint hwnd);

    /// <summary>DPI scale of the monitor the window is on (1.0 at 96 dpi).</summary>
    public static double Scale(Microsoft.UI.Xaml.Window window)
    {
        var dpi = GetDpiForWindow(Get(window));
        return dpi == 0 ? 1.0 : dpi / 96.0;
    }

    public const int MinWidth = 800;
    public const int MinHeight = 600;

    public static Windows.Graphics.SizeInt32 MinimumSize(Microsoft.UI.Xaml.Window window)
    {
        var scale = Scale(window);
        return new((int)Math.Round(MinWidth * scale), (int)Math.Round(MinHeight * scale));
    }

    public static nint Get(Microsoft.UI.Xaml.Window window) =>
        WindowNative.GetWindowHandle(window);
}