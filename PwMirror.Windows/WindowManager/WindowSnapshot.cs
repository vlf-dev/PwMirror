namespace PwMirror.Windows.WindowManager;

public sealed record WindowSnapshot(
    int ProcessId,
    nint WindowHandle,
    string? Title,
    bool IsVisible);
