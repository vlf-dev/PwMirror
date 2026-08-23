namespace PwMirror.Windows.InputSender;

internal readonly record struct KeyboardWindowMessage(
    uint MessageId,
    nuint VirtualKeyCode,
    nint MessageParameters);
