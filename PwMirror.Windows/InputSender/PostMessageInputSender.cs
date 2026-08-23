using System.Runtime.InteropServices;
using PwMirror.Core.Interfaces;
using PwMirror.Core.Models;

namespace PwMirror.Windows.InputSender;

/// <summary>
/// Experimental M5 sender. A successful PostMessage only confirms queueing, not game handling.
/// </summary>
public sealed partial class PostMessageInputSender : IInputSender
{
    private const uint WmKeyDown = 0x0100;
    private const uint WmKeyUp = 0x0101;
    private const uint MapVirtualKeyToScanCode = 0;

    public InputSendResult SendKeyEvent(
        nint windowHandle,
        MirrorKey key,
        KeyTransition transition)
    {
        if (windowHandle == nint.Zero)
        {
            throw new ArgumentException("O HWND de destino não pode ser zero.", nameof(windowHandle));
        }

        var message = CreateMessage(key, transition);
        return NativeMethods.PostMessage(
            windowHandle,
            message.MessageId,
            message.VirtualKeyCode,
            message.MessageParameters)
            ? InputSendResult.Success
            : InputSendResult.Failure(Marshal.GetLastWin32Error());
    }

    internal static KeyboardWindowMessage CreateMessage(
        MirrorKey key,
        KeyTransition transition)
    {
        var virtualKeyCode = ToVirtualKeyCode(key);
        var scanCode = NativeMethods.MapVirtualKey(virtualKeyCode, MapVirtualKeyToScanCode);
        var messageParameters = 1u | ((scanCode & 0xFFu) << 16);

        if (transition == KeyTransition.Up)
        {
            messageParameters |= 1u << 30;
            messageParameters |= 1u << 31;
        }

        return new KeyboardWindowMessage(
            transition == KeyTransition.Down ? WmKeyDown : WmKeyUp,
            virtualKeyCode,
            (nint)(long)messageParameters);
    }

    private static uint ToVirtualKeyCode(MirrorKey key) => key switch
    {
        MirrorKey.Space => 0x20,
        >= MirrorKey.F1 and <= MirrorKey.F8 => 0x70u + (uint)(key - MirrorKey.F1),
        >= MirrorKey.D1 and <= MirrorKey.D9 => 0x31u + (uint)(key - MirrorKey.D1),
        _ => throw new ArgumentOutOfRangeException(nameof(key), key, "Tecla não suportada.")
    };

    private static partial class NativeMethods
    {
        [LibraryImport("user32.dll", EntryPoint = "PostMessageW", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static partial bool PostMessage(
            nint windowHandle,
            uint message,
            nuint wordParameter,
            nint longParameter);

        [LibraryImport("user32.dll", EntryPoint = "MapVirtualKeyW")]
        internal static partial uint MapVirtualKey(uint code, uint mapType);
    }
}
