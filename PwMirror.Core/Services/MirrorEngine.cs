using PwMirror.Core.Models;

namespace PwMirror.Core.Services;

/// <summary>
/// Coordinates the global mirror circuit breaker. Input processing is added only in M5.
/// </summary>
public sealed class MirrorEngine(MirrorSession session)
{
    public MirrorSession Session { get; } = session ?? throw new ArgumentNullException(nameof(session));

    public bool CanEnable => Session.Primary is not null &&
        Session.Secondaries.Count > 0 &&
        Session.EnabledKeys.Count > 0;

    public MirrorActivationResult Enable()
    {
        if (Session.Enabled)
        {
            return MirrorActivationResult.AlreadyEnabled;
        }

        if (Session.Primary is null)
        {
            return MirrorActivationResult.MissingPrimary;
        }

        if (Session.Secondaries.Count == 0)
        {
            return MirrorActivationResult.MissingSecondaries;
        }

        if (Session.EnabledKeys.Count == 0)
        {
            return MirrorActivationResult.MissingKeys;
        }

        Session.SetEnabled(true);
        return MirrorActivationResult.Activated;
    }

    public void Disable() => Session.SetEnabled(false);
}
