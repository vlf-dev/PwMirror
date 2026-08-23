using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows.Interop;
using PwMirror.Core.Interfaces;
using PwMirror.Core.Models;

namespace PwMirror.Windows.KeyboardHook;

/// <summary>
/// Receives physical keyboard input through the WPF window message pump.
/// Auto-repeat is suppressed; every emitted Down has at most one emitted Up.
/// </summary>
public sealed partial class RawInputKeyboardSource : IKeyboardInputSource
{
    private const int WmInput = 0x00FF;
    private const uint RawInputTypeKeyboard = 1;
    private const uint RawInputCommand = 0x10000003;
    private const uint RidevInputSink = 0x00000100;
    private const uint RidevRemove = 0x00000001;
    private const ushort GenericDesktopUsagePage = 0x01;
    private const ushort KeyboardUsage = 0x06;
    private const ushort RiKeyBreak = 0x0001;
    private const ushort VirtualKeyControl = 0x11;
    private const ushort VirtualKeyShift = 0x10;
    private const ushort VirtualKeyLeftShift = 0xA0;
    private const ushort VirtualKeyRightShift = 0xA1;
    private const ushort VirtualKeyLeftControl = 0xA2;
    private const ushort VirtualKeyRightControl = 0xA3;
    private const ushort VirtualKeyF12 = 0x7B;

    private readonly HashSet<ushort> _pressedVirtualKeys = [];
    private readonly HashSet<MirrorKey> _pressedMirrorKeys = [];
    private HwndSource? _windowSource;
    private bool _disposed;

    public event EventHandler<KeyboardInputEvent>? InputReceived;

    public event EventHandler? EmergencyStopRequested;

    public void Start(nint windowHandle)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        if (_windowSource is not null)
        {
            throw new InvalidOperationException("A captura de teclado já foi iniciada.");
        }

        if (windowHandle == nint.Zero)
        {
            throw new ArgumentException("O HWND do PwMirror não pode ser zero.", nameof(windowHandle));
        }

        var windowSource = HwndSource.FromHwnd(windowHandle) ??
            throw new InvalidOperationException("Não foi possível acessar a fila de mensagens do PwMirror.");

        var device = new RawInputDevice
        {
            UsagePage = GenericDesktopUsagePage,
            Usage = KeyboardUsage,
            Flags = RidevInputSink,
            TargetWindow = windowHandle
        };

        if (!NativeMethods.RegisterRawInputDevices(
                [device],
                1,
                (uint)Marshal.SizeOf<RawInputDevice>()))
        {
            throw new Win32Exception(
                Marshal.GetLastWin32Error(),
                "Não foi possível registrar a captura Raw Input.");
        }

        _windowSource = windowSource;
        _windowSource.AddHook(WindowMessageHook);
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _windowSource?.RemoveHook(WindowMessageHook);
        _windowSource = null;

        var device = new RawInputDevice
        {
            UsagePage = GenericDesktopUsagePage,
            Usage = KeyboardUsage,
            Flags = RidevRemove,
            TargetWindow = nint.Zero
        };
        NativeMethods.RegisterRawInputDevices(
            [device],
            1,
            (uint)Marshal.SizeOf<RawInputDevice>());

        _pressedVirtualKeys.Clear();
        _pressedMirrorKeys.Clear();
        GC.SuppressFinalize(this);
    }

    internal static bool TryMapVirtualKey(ushort virtualKey, out MirrorKey key)
    {
        if (virtualKey == 0x20)
        {
            key = MirrorKey.Space;
            return true;
        }

        if (virtualKey is >= 0x70 and <= 0x77)
        {
            key = MirrorKey.F1 + (virtualKey - 0x70);
            return true;
        }

        if (virtualKey is >= 0x31 and <= 0x39)
        {
            key = MirrorKey.D1 + (virtualKey - 0x31);
            return true;
        }

        key = default;
        return false;
    }

    private nint WindowMessageHook(
        nint windowHandle,
        int message,
        nint wordParameter,
        nint longParameter,
        ref bool handled)
    {
        if (message == WmInput && TryReadKeyboard(longParameter, out var keyboard))
        {
            ProcessKeyboard(keyboard);
        }

        return nint.Zero;
    }

    private void ProcessKeyboard(RawKeyboard keyboard)
    {
        var isKeyUp = (keyboard.Flags & RiKeyBreak) != 0;
        var isFirstDown = !isKeyUp && _pressedVirtualKeys.Add(keyboard.VirtualKey);

        if (isKeyUp)
        {
            _pressedVirtualKeys.Remove(keyboard.VirtualKey);
        }

        if (isFirstDown &&
            keyboard.VirtualKey == VirtualKeyF12 &&
            IsControlPressed() &&
            IsShiftPressed())
        {
            EmergencyStopRequested?.Invoke(this, EventArgs.Empty);
            return;
        }

        if (!TryMapVirtualKey(keyboard.VirtualKey, out var key))
        {
            return;
        }

        if (!isKeyUp)
        {
            if (_pressedMirrorKeys.Add(key))
            {
                InputReceived?.Invoke(this, new KeyboardInputEvent(key, KeyTransition.Down));
            }

            return;
        }

        if (_pressedMirrorKeys.Remove(key))
        {
            InputReceived?.Invoke(this, new KeyboardInputEvent(key, KeyTransition.Up));
        }
    }

    private bool IsControlPressed() =>
        _pressedVirtualKeys.Contains(VirtualKeyControl) ||
        _pressedVirtualKeys.Contains(VirtualKeyLeftControl) ||
        _pressedVirtualKeys.Contains(VirtualKeyRightControl);

    private bool IsShiftPressed() =>
        _pressedVirtualKeys.Contains(VirtualKeyShift) ||
        _pressedVirtualKeys.Contains(VirtualKeyLeftShift) ||
        _pressedVirtualKeys.Contains(VirtualKeyRightShift);

    private static bool TryReadKeyboard(nint rawInputHandle, out RawKeyboard keyboard)
    {
        var headerSize = (uint)Marshal.SizeOf<RawInputHeader>();
        uint bufferSize = 0;
        var queryResult = NativeMethods.GetRawInputData(
            rawInputHandle,
            RawInputCommand,
            nint.Zero,
            ref bufferSize,
            headerSize);

        if (queryResult == uint.MaxValue || bufferSize < headerSize + Marshal.SizeOf<RawKeyboard>())
        {
            keyboard = default;
            return false;
        }

        var buffer = Marshal.AllocHGlobal(checked((int)bufferSize));
        try
        {
            var readSize = bufferSize;
            var bytesRead = NativeMethods.GetRawInputData(
                rawInputHandle,
                RawInputCommand,
                buffer,
                ref readSize,
                headerSize);

            if (bytesRead == uint.MaxValue || bytesRead != readSize)
            {
                keyboard = default;
                return false;
            }

            var header = Marshal.PtrToStructure<RawInputHeader>(buffer);
            if (header.Type != RawInputTypeKeyboard)
            {
                keyboard = default;
                return false;
            }

            keyboard = Marshal.PtrToStructure<RawKeyboard>(nint.Add(buffer, checked((int)headerSize)));
            return true;
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct RawInputDevice
    {
        internal ushort UsagePage;
        internal ushort Usage;
        internal uint Flags;
        internal nint TargetWindow;
    }

    [StructLayout(LayoutKind.Sequential)]
    private readonly struct RawInputHeader
    {
        internal readonly uint Type;
        internal readonly uint Size;
        internal readonly nint Device;
        internal readonly nint WordParameter;
    }

    [StructLayout(LayoutKind.Sequential)]
    private readonly struct RawKeyboard
    {
        internal readonly ushort MakeCode;
        internal readonly ushort Flags;
        internal readonly ushort Reserved;
        internal readonly ushort VirtualKey;
        internal readonly uint Message;
        internal readonly uint ExtraInformation;
    }

    private static partial class NativeMethods
    {
        [LibraryImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static partial bool RegisterRawInputDevices(
            [In] RawInputDevice[] rawInputDevices,
            uint deviceCount,
            uint deviceSize);

        [LibraryImport("user32.dll", SetLastError = true)]
        internal static partial uint GetRawInputData(
            nint rawInputHandle,
            uint command,
            nint data,
            ref uint size,
            uint headerSize);
    }
}
