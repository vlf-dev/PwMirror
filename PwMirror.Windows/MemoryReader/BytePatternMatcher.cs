namespace PwMirror.Windows.MemoryReader;

internal static class BytePatternMatcher
{
    public static IReadOnlyList<int> FindOffsets(ReadOnlySpan<byte> buffer, ReadOnlySpan<byte> pattern)
    {
        var offsets = new List<int>();

        if (pattern.IsEmpty || pattern.Length > buffer.Length)
        {
            return offsets;
        }

        var lastStart = buffer.Length - pattern.Length;

        for (var offset = 0; offset <= lastStart; offset++)
        {
            if (buffer.Slice(offset, pattern.Length).SequenceEqual(pattern))
            {
                offsets.Add(offset);
            }
        }

        return offsets;
    }
}
