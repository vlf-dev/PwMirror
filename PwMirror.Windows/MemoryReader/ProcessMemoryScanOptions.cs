namespace PwMirror.Windows.MemoryReader;

public sealed record ProcessMemoryScanOptions
{
    public const int DefaultChunkSize = 1024 * 1024;
    public const int DefaultMaxMatches = 100;
    public const ulong DefaultMaxBytesToScan = 4UL * 1024 * 1024 * 1024;

    public int ChunkSize { get; init; } = DefaultChunkSize;

    public int MaxMatches { get; init; } = DefaultMaxMatches;

    public ulong MaxBytesToScan { get; init; } = DefaultMaxBytesToScan;
}
