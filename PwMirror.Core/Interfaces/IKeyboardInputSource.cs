using PwMirror.Core.Models;

namespace PwMirror.Core.Interfaces;

public interface IKeyboardInputSource : IDisposable
{
    event EventHandler<KeyboardInputEvent>? InputReceived;

    event EventHandler? EmergencyStopRequested;

    void Start(nint windowHandle);
}
