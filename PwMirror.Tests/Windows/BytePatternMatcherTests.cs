using PwMirror.Windows.MemoryReader;

namespace PwMirror.Tests.Windows;

public sealed class BytePatternMatcherTests
{
    [Fact]
    public void FindOffsetsReturnsEveryOccurrenceIncludingOverlaps()
    {
        byte[] buffer = [1, 2, 1, 2, 1];
        byte[] pattern = [1, 2, 1];

        var offsets = BytePatternMatcher.FindOffsets(buffer, pattern).ToArray();

        Assert.Equal([0, 2], offsets);
    }

    [Fact]
    public void FindOffsetsReturnsEmptyForEmptyPattern()
    {
        byte[] buffer = [1, 2, 3];

        var offsets = BytePatternMatcher.FindOffsets(buffer, []).ToArray();

        Assert.Empty(offsets);
    }

    [Fact]
    public void FindOffsetsReturnsMatchAtLastPossiblePosition()
    {
        byte[] buffer = [9, 8, 7, 6];
        byte[] pattern = [7, 6];

        var offsets = BytePatternMatcher.FindOffsets(buffer, pattern).ToArray();

        Assert.Equal([2], offsets);
    }
}
