namespace PwMirror.Core.Logging;

public enum AppEvent
{
    ApplicationStarted,
    ApplicationStopped,
    DiscoveryStarted,
    DiscoveryCompleted,
    ClientDetected,
    ClientRemoved,
    CharacterIdentified,
    CharacterReadFailed,
    PrimaryChanged,
    SecondarySelected,
    SecondaryDeselected,
    MirrorEnabled,
    MirrorDisabled,
    InputCaptured,
    InputMirrored,
    InputFailed,
    ConfigurationLoaded,
    ConfigurationFailed,
    UnexpectedError
}
