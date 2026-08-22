using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace PwMirror.Windows.WindowManager;

/// <summary>
/// Enumerates desktop top-level windows independently of Process.MainWindowHandle heuristics.
/// </summary>
public sealed partial class Win32WindowCatalog : IWindowCatalog
{
    public unsafe IReadOnlyList<WindowSnapshot> GetTopLevelWindows()
    {
        var windows = new List<WindowSnapshot>();
        var stateHandle = GCHandle.Alloc(windows);

        try
        {
            if (!NativeMethods.EnumWindows(
                    &CollectWindow,
                    GCHandle.ToIntPtr(stateHandle)))
            {
                throw new Win32Exception(Marshal.GetLastWin32Error());
            }

            return windows;
        }
        finally
        {
            stateHandle.Free();
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int CollectWindow(nint windowHandle, nint state)
    {
        var windows = (List<WindowSnapshot>?)GCHandle.FromIntPtr(state).Target;
        if (windows is null)
        {
            return 0;
        }

        _ = NativeMethods.GetWindowThreadProcessId(windowHandle, out var processId);
        if (processId == 0 || processId > int.MaxValue)
        {
            return 1;
        }

        windows.Add(new WindowSnapshot(
            (int)processId,
            windowHandle,
            ReadWindowTitle(windowHandle),
            NativeMethods.IsWindowVisible(windowHandle)));

        return 1;
    }

    private static unsafe string? ReadWindowTitle(nint windowHandle)
    {
        var titleLength = NativeMethods.GetWindowTextLength(windowHandle);
        if (titleLength <= 0)
        {
            return null;
        }

        var buffer = new char[titleLength + 1];
        fixed (char* bufferPointer = buffer)
        {
            var copiedCharacters = NativeMethods.GetWindowText(
                windowHandle,
                bufferPointer,
                buffer.Length);

            return copiedCharacters <= 0
                ? null
                : new string(bufferPointer, 0, copiedCharacters);
        }
    }

    private static unsafe partial class NativeMethods
    {
        [LibraryImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static partial bool EnumWindows(
            delegate* unmanaged[Stdcall]<nint, nint, int> callback,
            nint parameter);

        [LibraryImport("user32.dll", SetLastError = true)]
        internal static partial uint GetWindowThreadProcessId(
            nint windowHandle,
            out uint processId);

        [LibraryImport("user32.dll", EntryPoint = "GetWindowTextLengthW", SetLastError = true)]
        internal static partial int GetWindowTextLength(nint windowHandle);

        [LibraryImport("user32.dll", EntryPoint = "GetWindowTextW", SetLastError = true)]
        internal static partial int GetWindowText(
            nint windowHandle,
            char* text,
            int maximumCount);

        [LibraryImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static partial bool IsWindowVisible(nint windowHandle);
    }
}
