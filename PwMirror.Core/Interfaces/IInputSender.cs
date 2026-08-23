using PwMirror.Core.Models;

namespace PwMirror.Core.Interfaces;

public interface IInputSender
{
    InputSendResult SendKeyEvent(
        nint windowHandle,
        MirrorKey key,
        KeyTransition transition);
}
