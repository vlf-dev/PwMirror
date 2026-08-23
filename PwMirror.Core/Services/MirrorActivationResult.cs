namespace PwMirror.Core.Services;

public enum MirrorActivationResult
{
    Activated,
    AlreadyEnabled,
    MissingPrimary,
    MissingSecondaries,
    MissingKeys
}
