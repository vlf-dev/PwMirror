namespace PwMirror.Core.Configuration;

public sealed record AppSettings
{
    public ClientDiscoverySettings ClientDiscovery { get; init; } = new();

    public CharacterDiscoverySettings CharacterDiscovery { get; init; } = new();

    public static AppSettings Default { get; } = new();
}

public sealed record ClientDiscoverySettings
{
    public IReadOnlyList<string> ProcessNames { get; init; } = ["elementclient", "elementclient_64"];
}

public sealed record CharacterDiscoverySettings
{
    public IReadOnlyList<WindowTitleProfileSettings> WindowTitleProfiles { get; init; } =
    [
        new()
        {
            Id = "MetaPW-WindowTitle-v1",
            Suffix = "::MetaPW"
        }
    ];
}

public sealed record WindowTitleProfileSettings
{
    public required string Id { get; init; }

    public required string Suffix { get; init; }
}
