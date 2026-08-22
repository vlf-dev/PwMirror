using System.Runtime.InteropServices;
using PwMirror.Windows.MemoryReader;

namespace PwMirror.Tests.Windows;

public sealed class ProcessMemoryStringScannerTests
{
    [Fact]
    public void FindLocatesPinnedUtf16TextInCurrentProcess()
    {
        var value = $"PwMirrorProbe-{Guid.NewGuid():N}";
        var pinnedValue = GCHandle.Alloc(value, GCHandleType.Pinned);

        try
        {
            var result = ProcessMemoryStringScanner.Find(
                Environment.ProcessId,
                value,
                ProcessMemoryTextEncoding.Utf16LittleEndian,
                new ProcessMemoryScanOptions
                {
                    MaxBytesToScan = 1024UL * 1024 * 1024,
                    MaxMatches = 10
                });

            Assert.NotEmpty(result.Matches);
            Assert.True(result.BytesRead > 0);
        }
        finally
        {
            pinnedValue.Free();
        }
    }

    [Fact]
    public void DescribeRegionReturnsCommittedRegionForPinnedText()
    {
        var value = $"PwMirrorRegion-{Guid.NewGuid():N}";
        var pinnedValue = GCHandle.Alloc(value, GCHandleType.Pinned);

        try
        {
            var address = (nuint)pinnedValue.AddrOfPinnedObject();

            var region = ProcessMemoryStringScanner.DescribeRegion(
                Environment.ProcessId,
                address);

            Assert.True(address >= region.BaseAddress);
            Assert.True(address < region.BaseAddress + region.RegionSize);
            Assert.Equal(0x1000U, region.State);
        }
        finally
        {
            pinnedValue.Free();
        }
    }
}
