using System.Text.Json;

namespace PwMirror.Core.Logging;

public sealed class JsonLineAppLogger(string filePath) : IAppLogger
{
    private readonly object _writeLock = new();

    public void Log(
        AppEvent eventId,
        AppLogLevel level,
        string message,
        IReadOnlyDictionary<string, object?>? properties = null,
        Exception? exception = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);

        var entry = new
        {
            TimestampUtc = DateTimeOffset.UtcNow,
            Level = level.ToString(),
            Event = eventId.ToString(),
            Message = message,
            Properties = properties,
            Exception = exception?.ToString()
        };

        var line = JsonSerializer.Serialize(entry);

        lock (_writeLock)
        {
            var directory = Path.GetDirectoryName(filePath);
            if (!string.IsNullOrWhiteSpace(directory))
            {
                Directory.CreateDirectory(directory);
            }

            File.AppendAllText(filePath, line + Environment.NewLine);
        }
    }
}
