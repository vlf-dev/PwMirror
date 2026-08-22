using System.Buffers;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Text;

namespace PwMirror.Windows.MemoryReader;

/// <summary>
/// Diagnostic, read-only scanner used to validate known text values in another process.
/// Finding a value does not establish a stable game offset or integration profile.
/// </summary>
public static partial class ProcessMemoryStringScanner
{
    private const uint ProcessVmRead = 0x0010;
    private const uint ProcessQueryInformation = 0x0400;
    private const uint MemCommit = 0x1000;
    private const uint PageNoAccess = 0x01;
    private const uint PageGuard = 0x100;

    public static ProcessMemoryScanResult Find(
        int processId,
        string searchText,
        ProcessMemoryTextEncoding encoding,
        ProcessMemoryScanOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(processId);
        ArgumentException.ThrowIfNullOrWhiteSpace(searchText);

        options ??= new ProcessMemoryScanOptions();
        ValidateOptions(options);

        var pattern = GetBytes(searchText, encoding);
        var processHandle = NativeMethods.OpenProcess(
            ProcessQueryInformation | ProcessVmRead,
            inheritHandle: false,
            processId);

        if (processHandle == nint.Zero)
        {
            throw new Win32Exception(Marshal.GetLastWin32Error());
        }

        try
        {
            return ScanReadableRegions(processHandle, pattern, encoding, options, cancellationToken);
        }
        finally
        {
            _ = NativeMethods.CloseHandle(processHandle);
        }
    }

    public static ProcessMemoryRegionInfo DescribeRegion(int processId, nuint address)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(processId);

        var processHandle = NativeMethods.OpenProcess(
            ProcessQueryInformation,
            inheritHandle: false,
            processId);

        if (processHandle == nint.Zero)
        {
            throw new Win32Exception(Marshal.GetLastWin32Error());
        }

        try
        {
            if (NativeMethods.VirtualQueryEx(
                    processHandle,
                    (nint)address,
                    out var region,
                    (nuint)Marshal.SizeOf<MemoryBasicInformation>()) == 0)
            {
                throw new Win32Exception(Marshal.GetLastWin32Error());
            }

            return new ProcessMemoryRegionInfo
            {
                Address = address,
                BaseAddress = (nuint)region.BaseAddress,
                AllocationBase = (nuint)region.AllocationBase,
                RegionSize = region.RegionSize,
                State = region.State,
                Protection = region.Protect,
                Type = region.Type
            };
        }
        finally
        {
            _ = NativeMethods.CloseHandle(processHandle);
        }
    }

    private static unsafe ProcessMemoryScanResult ScanReadableRegions(
        nint processHandle,
        byte[] pattern,
        ProcessMemoryTextEncoding encoding,
        ProcessMemoryScanOptions options,
        CancellationToken cancellationToken)
    {
        var matches = new List<ProcessMemoryStringMatch>();
        var knownAddresses = new HashSet<nuint>();
        ulong bytesReadTotal = 0;
        var readFailures = 0;
        var wasLimited = false;
        nuint queryAddress = 0;

        while (NativeMethods.VirtualQueryEx(
                   processHandle,
                   (nint)queryAddress,
                   out var region,
                   (nuint)Marshal.SizeOf<MemoryBasicInformation>()) != 0)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var baseAddress = (nuint)region.BaseAddress;
            var regionSize = region.RegionSize;
            var nextAddress = baseAddress + regionSize;

            if (nextAddress <= queryAddress)
            {
                break;
            }

            if (IsReadable(region))
            {
                ScanRegion(
                    processHandle,
                    baseAddress,
                    regionSize,
                    pattern,
                    encoding,
                    options,
                    matches,
                    knownAddresses,
                    ref bytesReadTotal,
                    ref readFailures,
                    ref wasLimited,
                    cancellationToken);

                if (wasLimited || matches.Count >= options.MaxMatches)
                {
                    wasLimited = true;
                    break;
                }
            }

            queryAddress = nextAddress;
        }

        return new ProcessMemoryScanResult
        {
            Matches = matches,
            BytesRead = bytesReadTotal,
            ReadFailures = readFailures,
            WasLimited = wasLimited
        };
    }

    private static unsafe void ScanRegion(
        nint processHandle,
        nuint regionBase,
        nuint regionSize,
        byte[] pattern,
        ProcessMemoryTextEncoding encoding,
        ProcessMemoryScanOptions options,
        List<ProcessMemoryStringMatch> matches,
        HashSet<nuint> knownAddresses,
        ref ulong bytesReadTotal,
        ref int readFailures,
        ref bool wasLimited,
        CancellationToken cancellationToken)
    {
        var overlapCapacity = pattern.Length - 1;
        var buffer = ArrayPool<byte>.Shared.Rent(options.ChunkSize + overlapCapacity);

        try
        {
            nuint offset = 0;
            var overlapLength = 0;

            while (offset < regionSize)
            {
                cancellationToken.ThrowIfCancellationRequested();

                if (bytesReadTotal >= options.MaxBytesToScan)
                {
                    wasLimited = true;
                    return;
                }

                var remainingRegionBytes = regionSize - offset;
                var remainingScanBytes = options.MaxBytesToScan - bytesReadTotal;
                var requested = (int)Math.Min(
                    (ulong)options.ChunkSize,
                    Math.Min((ulong)remainingRegionBytes, remainingScanBytes));

                if (requested == 0)
                {
                    wasLimited = true;
                    return;
                }

                nuint bytesRead;
                fixed (byte* bufferPointer = buffer)
                {
                    var succeeded = NativeMethods.ReadProcessMemory(
                        processHandle,
                        (nint)(regionBase + offset),
                        bufferPointer + overlapLength,
                        (nuint)requested,
                        out bytesRead);

                    if (!succeeded && bytesRead == 0)
                    {
                        readFailures++;
                        overlapLength = 0;
                        offset += (nuint)requested;
                        continue;
                    }
                }

                var currentLength = checked((int)bytesRead);
                bytesReadTotal += (ulong)bytesRead;
                var searchableLength = overlapLength + currentLength;
                var searchableBase = regionBase + offset - (nuint)overlapLength;

                foreach (var matchOffset in BytePatternMatcher.FindOffsets(
                             buffer.AsSpan(0, searchableLength),
                             pattern))
                {
                    var matchAddress = searchableBase + (nuint)matchOffset;
                    if (knownAddresses.Add(matchAddress))
                    {
                        matches.Add(new ProcessMemoryStringMatch(matchAddress, encoding));
                        if (matches.Count >= options.MaxMatches)
                        {
                            return;
                        }
                    }
                }

                overlapLength = Math.Min(overlapCapacity, searchableLength);
                if (overlapLength > 0)
                {
                    buffer.AsSpan(searchableLength - overlapLength, overlapLength)
                        .CopyTo(buffer);
                }

                offset += (nuint)requested;
            }
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(buffer, clearArray: true);
        }
    }

    private static bool IsReadable(MemoryBasicInformation region) =>
        region.State == MemCommit &&
        (region.Protect & (PageNoAccess | PageGuard)) == 0;

    private static byte[] GetBytes(string value, ProcessMemoryTextEncoding encoding) =>
        encoding switch
        {
            ProcessMemoryTextEncoding.Utf8 => Encoding.UTF8.GetBytes(value),
            ProcessMemoryTextEncoding.Utf16LittleEndian => Encoding.Unicode.GetBytes(value),
            _ => throw new ArgumentOutOfRangeException(nameof(encoding), encoding, null)
        };

    private static void ValidateOptions(ProcessMemoryScanOptions options)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(options.ChunkSize);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(options.MaxMatches);

        if (options.MaxBytesToScan == 0)
        {
            throw new ArgumentOutOfRangeException(nameof(options), "MaxBytesToScan must be greater than zero.");
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private readonly struct MemoryBasicInformation
    {
        public readonly nint BaseAddress;
        public readonly nint AllocationBase;
        public readonly uint AllocationProtect;
        public readonly ushort PartitionId;
        public readonly nuint RegionSize;
        public readonly uint State;
        public readonly uint Protect;
        public readonly uint Type;
    }

    private static unsafe partial class NativeMethods
    {
        [LibraryImport("kernel32.dll", SetLastError = true)]
        internal static partial nint OpenProcess(
            uint desiredAccess,
            [MarshalAs(UnmanagedType.Bool)] bool inheritHandle,
            int processId);

        [LibraryImport("kernel32.dll", SetLastError = true)]
        internal static partial nuint VirtualQueryEx(
            nint processHandle,
            nint address,
            out MemoryBasicInformation buffer,
            nuint length);

        [LibraryImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static partial bool ReadProcessMemory(
            nint processHandle,
            nint baseAddress,
            byte* buffer,
            nuint size,
            out nuint bytesRead);

        [LibraryImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static partial bool CloseHandle(nint handle);
    }
}
