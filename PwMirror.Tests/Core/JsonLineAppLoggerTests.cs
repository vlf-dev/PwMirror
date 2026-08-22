using System.Text.Json;
using PwMirror.Core.Logging;

namespace PwMirror.Tests.Core;

public sealed class JsonLineAppLoggerTests
{
    [Fact]
    public void LogWritesStructuredJsonLine()
    {
        var path = Path.Combine(Path.GetTempPath(), $"pwmirror-{Guid.NewGuid():N}.jsonl");
        try
        {
            var logger = new JsonLineAppLogger(path);

            logger.Log(
                AppEvent.ClientDetected,
                AppLogLevel.Information,
                "Cliente detectado.",
                new Dictionary<string, object?> { ["ProcessId"] = 123 });

            using var document = JsonDocument.Parse(File.ReadAllText(path));
            Assert.Equal("ClientDetected", document.RootElement.GetProperty("Event").GetString());
            Assert.Equal(123, document.RootElement.GetProperty("Properties").GetProperty("ProcessId").GetInt32());
        }
        finally
        {
            File.Delete(path);
        }
    }
}
