using System.ComponentModel;
using System.Runtime.InteropServices;
using PwMirror.Core.Models;

namespace PwMirror.Windows.ProcessManager;

internal static partial class ProcessArchitectureDetector
{
    private const uint ProcessQueryLimitedInformation = 0x1000;
    private const ushort ImageFileMachineUnknown = 0x0000;
    private const ushort ImageFileMachineI386 = 0x014C;
    private const ushort ImageFileMachineAmd64 = 0x8664;
    private const ushort ImageFileMachineArm64 = 0xAA64;

    public static ProcessArchitecture Detect(int processId)
    {
        var processHandle = NativeMethods.OpenProcess(
            ProcessQueryLimitedInformation,
            inheritHandle: false,
            processId);

        if (processHandle == nint.Zero)
        {
            throw new Win32Exception(Marshal.GetLastWin32Error());
        }

        try
        {
            if (!NativeMethods.IsWow64Process2(processHandle, out var processMachine, out var nativeMachine))
            {
                throw new Win32Exception(Marshal.GetLastWin32Error());
            }

            var effectiveMachine = processMachine == ImageFileMachineUnknown
                ? nativeMachine
                : processMachine;

            return effectiveMachine switch
            {
                ImageFileMachineI386 => ProcessArchitecture.X86,
                ImageFileMachineAmd64 => ProcessArchitecture.X64,
                ImageFileMachineArm64 => ProcessArchitecture.Arm64,
                _ => ProcessArchitecture.Unknown
            };
        }
        finally
        {
            _ = NativeMethods.CloseHandle(processHandle);
        }
    }

    private static partial class NativeMethods
    {
        [LibraryImport("kernel32.dll", SetLastError = true)]
        internal static partial nint OpenProcess(
            uint desiredAccess,
            [MarshalAs(UnmanagedType.Bool)] bool inheritHandle,
            int processId);

        [LibraryImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static partial bool IsWow64Process2(
            nint processHandle,
            out ushort processMachine,
            out ushort nativeMachine);

        [LibraryImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static partial bool CloseHandle(nint handle);
    }
}
