using PwMirror.Core.Configuration;
using PwMirror.Core.Models;
using PwMirror.PerfectWorld.CharacterReader;

namespace PwMirror.Tests.PerfectWorld;

public sealed class WindowTitleCharacterReaderTests
{
    private static readonly WindowTitleCharacterReader Reader = new(
        [new WindowTitleProfileSettings { Id = "MetaPW-WindowTitle-v1", Suffix = "::MetaPW" }]);

    [Fact]
    public async Task ReadAsyncExtractsCharacterFromMatchingTitle()
    {
        var client = CreateClient("HaveaNiceDay::MetaPW");

        var identity = await Reader.ReadAsync(client);

        Assert.NotNull(identity);
        Assert.Equal("HaveaNiceDay", identity.CharacterName);
        Assert.Equal("MetaPW-WindowTitle-v1", identity.IntegrationProfile);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Perfect World")]
    [InlineData("::MetaPW")]
    public async Task ReadAsyncRejectsUnknownOrEmptyCharacterTitles(string? title)
    {
        var identity = await Reader.ReadAsync(CreateClient(title));

        Assert.Null(identity);
    }

    [Fact]
    public async Task ReadAsyncMatchesSuffixCaseInsensitivelyAndPreservesNickCase()
    {
        var identity = await Reader.ReadAsync(CreateClient("iLogUdie::metapw"));

        Assert.NotNull(identity);
        Assert.Equal("iLogUdie", identity.CharacterName);
    }

    private static PwClient CreateClient(string? title) => new()
    {
        ProcessId = 123,
        ProcessName = "elementclient_64",
        WindowHandle = (nint)0x1234,
        WindowTitle = title,
        Architecture = ProcessArchitecture.X64,
        Status = ClientStatus.Detected,
        LastUpdatedUtc = DateTimeOffset.UtcNow
    };
}
