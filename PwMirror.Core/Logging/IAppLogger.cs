namespace PwMirror.Core.Logging;

public interface IAppLogger
{
    void Log(
        AppEvent eventId,
        AppLogLevel level,
        string message,
        IReadOnlyDictionary<string, object?>? properties = null,
        Exception? exception = null);
}
