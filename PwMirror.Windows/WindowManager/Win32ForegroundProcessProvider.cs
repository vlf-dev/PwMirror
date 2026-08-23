using System.Runtime.InteropServices;
using PwMirror.Core.Interfaces;

namespace PwMirror.Windows.WindowManager;

public sealed partial class Win32ForegroundProcessProvider : IForegroundProcessProvider
{
    public int? GetForegroundProcessId()
    {
        var windowHandle = NativeMethods.GetForegroundWindow();
        if (windowHandle == nint.Zero)
        {
            return null;
        }

        NativeMethods.GetWindowThreadProcessId(windowHandle, out var processId);
        return processId == 0 ? null : checked((int)processId);
    }

    private static partial class NativeMethods
    {
        [LibraryImport("user32.dll")]
        internal static partial nint GetForegroundWindow();

        [LibraryImport("user32.dll")]
        internal static partial uint GetWindowThreadProcessId(
            nint windowHandle,
            out uint processId);
    }
}
