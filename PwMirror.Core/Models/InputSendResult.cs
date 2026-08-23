namespace PwMirror.Core.Models;

public readonly record struct InputSendResult(bool Succeeded, int NativeErrorCode)
{
    public static InputSendResult Success { get; } = new(true, 0);

    public static InputSendResult Failure(int nativeErrorCode) => new(false, nativeErrorCode);
}
