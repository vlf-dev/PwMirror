using PwMirror.Core.Interfaces;
using PwMirror.Core.Logging;
using PwMirror.Core.Models;

namespace PwMirror.Core.Services;

/// <summary>
/// Applies the input safety policy and forwards allowed keyboard events.
/// </summary>
public sealed class InputMirrorService(
    MirrorSession session,
    IForegroundProcessProvider foregroundProcessProvider,
    IInputSender inputSender,
    IAppLogger logger)
{
    private readonly Dictionary<MirrorKey, IReadOnlyList<nint>> _pressedTargets = [];

    public bool Handle(KeyboardInputEvent input)
    {
        if (input.Transition == KeyTransition.Up)
        {
            return Release(input.Key);
        }

        if (_pressedTargets.ContainsKey(input.Key))
        {
            return false;
        }

        if (!CanMirror(input.Key))
        {
            return false;
        }

        logger.Log(
            AppEvent.InputCaptured,
            AppLogLevel.Debug,
            "Tecla permitida capturada no personagem principal.",
            new Dictionary<string, object?>
            {
                ["Key"] = input.Key.ToString(),
                ["PrimaryProcessId"] = session.Primary?.ProcessId
            });

        var successfulTargets = new List<nint>();

        foreach (var target in session.Secondaries.Where(client => client.WindowHandle != nint.Zero))
        {
            if (TrySend(target, input.Key, KeyTransition.Down))
            {
                successfulTargets.Add(target.WindowHandle);
            }
        }

        if (successfulTargets.Count == 0)
        {
            return false;
        }

        _pressedTargets[input.Key] = successfulTargets;
        logger.Log(
            AppEvent.InputMirrored,
            AppLogLevel.Debug,
            "KeyDown enviado aos personagens secundários.",
            new Dictionary<string, object?>
            {
                ["Key"] = input.Key.ToString(),
                ["TargetCount"] = successfulTargets.Count
            });
        return true;
    }

    public void ReleaseAll()
    {
        foreach (var key in _pressedTargets.Keys.ToArray())
        {
            Release(key);
        }
    }

    private bool CanMirror(MirrorKey key)
    {
        if (!session.Enabled ||
            session.Primary is null ||
            session.Secondaries.Count == 0 ||
            !session.IsKeyEnabled(key))
        {
            return false;
        }

        return foregroundProcessProvider.GetForegroundProcessId() == session.Primary.ProcessId;
    }

    private bool Release(MirrorKey key)
    {
        if (!_pressedTargets.Remove(key, out var targets))
        {
            return false;
        }

        foreach (var windowHandle in targets)
        {
            TrySend(windowHandle, key, KeyTransition.Up);
        }

        return true;
    }

    private bool TrySend(PwClient target, MirrorKey key, KeyTransition transition)
    {
        try
        {
            var result = inputSender.SendKeyEvent(target.WindowHandle, key, transition);
            if (result.Succeeded)
            {
                return true;
            }

            LogFailure(target.ProcessId, target.WindowHandle, key, transition, result.NativeErrorCode);
            return false;
        }
        catch (Exception exception)
        {
            LogFailure(target.ProcessId, target.WindowHandle, key, transition, null, exception);
            return false;
        }
    }

    private bool TrySend(nint windowHandle, MirrorKey key, KeyTransition transition)
    {
        try
        {
            var result = inputSender.SendKeyEvent(windowHandle, key, transition);
            if (result.Succeeded)
            {
                return true;
            }

            LogFailure(null, windowHandle, key, transition, result.NativeErrorCode);
            return false;
        }
        catch (Exception exception)
        {
            LogFailure(null, windowHandle, key, transition, null, exception);
            return false;
        }
    }

    private void LogFailure(
        int? processId,
        nint windowHandle,
        MirrorKey key,
        KeyTransition transition,
        int? nativeErrorCode,
        Exception? exception = null) =>
        logger.Log(
            AppEvent.InputFailed,
            AppLogLevel.Warning,
            "Falha ao enviar evento de teclado ao personagem secundário.",
            new Dictionary<string, object?>
            {
                ["ProcessId"] = processId,
                ["WindowHandle"] = $"0x{windowHandle.ToInt64():X}",
                ["Key"] = key.ToString(),
                ["Transition"] = transition.ToString(),
                ["NativeErrorCode"] = nativeErrorCode
            },
            exception);
}
