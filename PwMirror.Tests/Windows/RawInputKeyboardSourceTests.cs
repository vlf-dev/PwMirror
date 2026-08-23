using PwMirror.Core.Models;
using PwMirror.Windows.KeyboardHook;

namespace PwMirror.Tests.Windows;

public sealed class RawInputKeyboardSourceTests
{
    [Theory]
    [InlineData(0x20, MirrorKey.Space)]
    [InlineData(0x70, MirrorKey.F1)]
    [InlineData(0x77, MirrorKey.F8)]
    [InlineData(0x31, MirrorKey.D1)]
    [InlineData(0x39, MirrorKey.D9)]
    public void SupportedVirtualKeysAreMapped(ushort virtualKey, MirrorKey expected)
    {
        var mapped = RawInputKeyboardSource.TryMapVirtualKey(virtualKey, out var key);

        Assert.True(mapped);
        Assert.Equal(expected, key);
    }

    [Theory]
    [InlineData(0x30)]
    [InlineData(0x60)]
    [InlineData(0x78)]
    public void UnsupportedVirtualKeysAreRejected(ushort virtualKey)
    {
        var mapped = RawInputKeyboardSource.TryMapVirtualKey(virtualKey, out _);

        Assert.False(mapped);
    }
}
