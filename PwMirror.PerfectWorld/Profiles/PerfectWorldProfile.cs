using PwMirror.Core.Models;

namespace PwMirror.PerfectWorld.Profiles;

/// <summary>
/// Versioned container for integration metadata. No concrete profile or offset is supplied in M0/M1.
/// </summary>
public sealed record PerfectWorldProfile
{
    public required string Id { get; init; }

    public required string ClientVersion { get; init; }

    public required ProcessArchitecture Architecture { get; init; }

    public PerfectWorldOffsets Offsets { get; init; } = new();
}

public sealed record PerfectWorldOffsets
{
    public nuint? CharacterBase { get; init; }

    public nuint? CharacterName { get; init; }

    public nuint? CharacterId { get; init; }

    public nuint? TargetId { get; init; }

    public nuint? ActionStructure { get; init; }
}
