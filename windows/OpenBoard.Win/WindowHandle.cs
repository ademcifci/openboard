using WinRT.Interop;

namespace OpenBoard_Win;

internal static class WindowHandle
{
    public static nint Get(Microsoft.UI.Xaml.Window window) =>
        WindowNative.GetWindowHandle(window);
}