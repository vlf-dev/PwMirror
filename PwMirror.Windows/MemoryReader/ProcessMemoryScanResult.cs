namespace PwMirror.Windows.MemoryReader;

public sealed record ProcessMemoryScanResult
{
    public required IReadOnlyList<ProcessMemoryStringMatch> Matches { get; init; }

    public required ulong BytesRead { get; init; }

    public required int ReadFailures { get; init; }

    public required bool WasLimited { get; init; }
}
