namespace PwMirror.Core.Models;

public sealed record ProcessSnapshot(
    int ProcessId,
    string ProcessName,
    nint WindowHandle,
    string? WindowTitle,
    ProcessArchitecture Architecture,
    string? Error = null);
