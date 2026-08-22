namespace PwMirror.Core.Models;

public sealed record PwClient
{
    public required int ProcessId { get; init; }

    public required string ProcessName { get; init; }

    public required nint WindowHandle { get; init; }

    public string? WindowTitle { get; init; }

    public ProcessArchitecture Architecture { get; init; }

    public ClientStatus Status { get; init; }

    public string? Error { get; init; }

    public DateTimeOffset LastUpdatedUtc { get; init; }

    // Populated only after a future, validated Character Discovery implementation.
    public string? CharacterName { get; init; }

    public uint? CharacterId { get; init; }

    public bool? IsLoggedIn { get; init; }

    public string? IntegrationProfile { get; init; }

    public string WindowHandleHex => $"0x{WindowHandle.ToInt64():X}";

    public string DisplayName => CharacterName ?? ProcessName;

    public string IdentitySummary => CharacterName is null
        ? $"PID {ProcessId} • nome indisponível"
        : $"PID {ProcessId} • {IntegrationProfile}";
}
