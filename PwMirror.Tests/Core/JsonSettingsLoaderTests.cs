using PwMirror.Core.Configuration;

namespace PwMirror.Tests.Core;

public sealed class JsonSettingsLoaderTests
{
    [Fact]
    public void LoadReturnsDefaultsWhenFileDoesNotExist()
    {
        var path = Path.Combine(Path.GetTempPath(), $"pwmirror-{Guid.NewGuid():N}.json");

        var settings = JsonSettingsLoader.Load(path);

        Assert.Equal(["elementclient", "elementclient_64"], settings.ClientDiscovery.ProcessNames);
        var profile = Assert.Single(settings.CharacterDiscovery.WindowTitleProfiles);
        Assert.Equal("::MetaPW", profile.Suffix);
    }

    [Fact]
    public void LoadThrowsWhenProcessNamesAreEmpty()
    {
        var path = Path.GetTempFileName();
        try
        {
            File.WriteAllText(path, """{"clientDiscovery":{"processNames":[]}}""");
            Assert.Throws<InvalidDataException>(() => JsonSettingsLoader.Load(path));
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void LoadThrowsWhenWindowTitleProfileIsInvalid()
    {
        var path = Path.GetTempFileName();
        try
        {
            File.WriteAllText(
                path,
                """{"clientDiscovery":{"processNames":["elementclient_64"]},"characterDiscovery":{"windowTitleProfiles":[{"id":"","suffix":"::MetaPW"}]}}""");

            Assert.Throws<InvalidDataException>(() => JsonSettingsLoader.Load(path));
        }
        finally
        {
            File.Delete(path);
        }
    }
}
