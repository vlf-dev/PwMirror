using System.Text.Json;

namespace PwMirror.Core.Configuration;

public sealed class JsonSettingsLoader
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true
    };

    public static AppSettings Load(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        if (!File.Exists(path))
        {
            return AppSettings.Default;
        }

        using var stream = File.OpenRead(path);
        var settings = JsonSerializer.Deserialize<AppSettings>(stream, SerializerOptions)
            ?? throw new InvalidDataException($"O arquivo de configuração '{path}' está vazio.");

        var processNames = settings.ClientDiscovery?.ProcessNames;
        if (processNames is null ||
            processNames.Count == 0 ||
            processNames.Any(string.IsNullOrWhiteSpace))
        {
            throw new InvalidDataException("ClientDiscovery.ProcessNames deve conter ao menos um nome válido.");
        }

        var titleProfiles = settings.CharacterDiscovery?.WindowTitleProfiles;
        if (titleProfiles is null ||
            titleProfiles.Any(profile =>
                string.IsNullOrWhiteSpace(profile.Id) ||
                string.IsNullOrWhiteSpace(profile.Suffix)))
        {
            throw new InvalidDataException(
                "CharacterDiscovery.WindowTitleProfiles deve conter somente IDs e sufixos válidos.");
        }

        if (titleProfiles
            .GroupBy(profile => profile.Id, StringComparer.OrdinalIgnoreCase)
            .Any(group => group.Count() > 1))
        {
            throw new InvalidDataException(
                "CharacterDiscovery.WindowTitleProfiles não pode conter IDs duplicados.");
        }

        return settings;
    }
}
