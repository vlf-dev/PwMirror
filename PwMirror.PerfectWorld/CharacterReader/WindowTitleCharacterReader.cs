using PwMirror.Core.Configuration;
using PwMirror.Core.Interfaces;
using PwMirror.Core.Models;

namespace PwMirror.PerfectWorld.CharacterReader;

/// <summary>
/// Resolves a character only when the raw window title matches a configured profile.
/// It never guesses a name from an unknown title.
/// </summary>
public sealed class WindowTitleCharacterReader : ICharacterReader
{
    private readonly IReadOnlyList<WindowTitleProfileSettings> _profiles;

    public WindowTitleCharacterReader(IReadOnlyCollection<WindowTitleProfileSettings> profiles)
    {
        ArgumentNullException.ThrowIfNull(profiles);

        _profiles = profiles
            .OrderByDescending(profile => profile.Suffix.Length)
            .ToArray();
    }

    public ValueTask<CharacterIdentity?> ReadAsync(
        PwClient client,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(client);
        cancellationToken.ThrowIfCancellationRequested();

        var windowTitle = client.WindowTitle;
        if (string.IsNullOrWhiteSpace(windowTitle))
        {
            return ValueTask.FromResult<CharacterIdentity?>(null);
        }

        foreach (var profile in _profiles)
        {
            if (!windowTitle.EndsWith(profile.Suffix, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var characterName = windowTitle[..^profile.Suffix.Length].Trim();
            if (!IsValidCharacterName(characterName))
            {
                return ValueTask.FromResult<CharacterIdentity?>(null);
            }

            return ValueTask.FromResult<CharacterIdentity?>(
                new CharacterIdentity(characterName, profile.Id));
        }

        return ValueTask.FromResult<CharacterIdentity?>(null);
    }

    private static bool IsValidCharacterName(string value) =>
        !string.IsNullOrWhiteSpace(value) &&
        !value.Any(char.IsControl);
}
