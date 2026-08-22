namespace PwMirror.Windows.MemoryReader;

public sealed record ProcessMemoryRegionInfo
{
    public required nuint Address { get; init; }

    public required nuint BaseAddress { get; init; }

    public required nuint AllocationBase { get; init; }

    public required nuint RegionSize { get; init; }

    public required uint State { get; init; }

    public required uint Protection { get; init; }

    public required uint Type { get; init; }
}
