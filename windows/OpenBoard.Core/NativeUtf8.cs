using System.Runtime.InteropServices;
using System.Text;

namespace OpenBoard.Core;

internal static class NativeUtf8
{
    public static nint Pin(string text, out GCHandle handle)
    {
        var bytes = Encoding.UTF8.GetBytes(text + "\0");
        handle = GCHandle.Alloc(bytes, GCHandleType.Pinned);
        return handle.AddrOfPinnedObject();
    }
}