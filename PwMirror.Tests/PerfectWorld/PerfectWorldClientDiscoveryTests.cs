using PwMirror.Core.Interfaces;
using PwMirror.Core.Logging;
using PwMirror.Core.Models;
using PwMirror.PerfectWorld.ClientDiscovery;

namespace PwMirror.Tests.PerfectWorld;

public sealed class PerfectWorldClientDiscoveryTests
{
    [Fact]
    public async Task RefreshAsyncMapsAndOrdersProcessSnapshots()
    {
        var catalog = new StubProcessCatalog(
            new ProcessSnapshot(42, "elementclient", (nint)0x1234, "Client B", ProcessArchitecture.X86),
            new ProcessSnapshot(7, "elementclient", (nint)0x5678, "Client A", ProcessArchitecture.X64, "partial"));
        using var discovery = new PerfectWorldClientDiscovery(catalog, ["elementclient"], new RecordingLogger());

        var clients = await discovery.RefreshAsync();

        Assert.Collection(
            clients,
            first =>
            {
                Assert.Equal(7, first.ProcessId);
                Assert.Equal("0x5678", first.WindowHandleHex);
                Assert.Equal(ClientStatus.PartialInformation, first.Status);
                Assert.Null(first.CharacterName);
            },
            second =>
            {
                Assert.Equal(42, second.ProcessId);
                Assert.Equal(ClientStatus.Detected, second.Status);
            });
    }

    [Fact]
    public async Task RefreshAsyncLogsRemovalWhenProcessDisappears()
    {
        var catalog = new SequencedProcessCatalog(
            [new ProcessSnapshot(100, "elementclient", (nint)1, null, ProcessArchitecture.X86)],
            []);
        var logger = new RecordingLogger();
        using var discovery = new PerfectWorldClientDiscovery(catalog, ["elementclient"], logger);

        await discovery.RefreshAsync();
        var secondRefresh = await discovery.RefreshAsync();

        Assert.Empty(secondRefresh);
        Assert.Contains(logger.Events, entry => entry.EventId == AppEvent.ClientDetected);
        Assert.Contains(logger.Events, entry => entry.EventId == AppEvent.ClientRemoved);
    }

    [Fact]
    public async Task RefreshAsyncEnrichesClientWithCharacterIdentity()
    {
        var catalog = new StubProcessCatalog(
            new ProcessSnapshot(31740, "elementclient_64", (nint)0x1234, "HaveaNiceDay::MetaPW", ProcessArchitecture.X64));
        var logger = new RecordingLogger();
        using var discovery = new PerfectWorldClientDiscovery(
            catalog,
            ["elementclient_64"],
            new StubCharacterReader(new CharacterIdentity("HaveaNiceDay", "MetaPW-WindowTitle-v1")),
            logger);

        var clients = await discovery.RefreshAsync();

        var client = Assert.Single(clients);
        Assert.Equal("HaveaNiceDay", client.CharacterName);
        Assert.Equal("MetaPW-WindowTitle-v1", client.IntegrationProfile);
        Assert.Contains(logger.Events, entry => entry.EventId == AppEvent.CharacterIdentified);
    }

    private sealed class StubProcessCatalog(params ProcessSnapshot[] snapshots) : IProcessCatalog
    {
        public ValueTask<IReadOnlyList<ProcessSnapshot>> FindByNamesAsync(
            IReadOnlyCollection<string> processNames,
            CancellationToken cancellationToken = default) => ValueTask.FromResult<IReadOnlyList<ProcessSnapshot>>(snapshots);
    }

    private sealed class SequencedProcessCatalog(params IReadOnlyList<ProcessSnapshot>[] sequences) : IProcessCatalog
    {
        private int _index;

        public ValueTask<IReadOnlyList<ProcessSnapshot>> FindByNamesAsync(
            IReadOnlyCollection<string> processNames,
            CancellationToken cancellationToken = default)
        {
            var result = sequences[Math.Min(_index, sequences.Length - 1)];
            _index++;
            return ValueTask.FromResult(result);
        }
    }

    private sealed class RecordingLogger : IAppLogger
    {
        public List<(AppEvent EventId, AppLogLevel Level)> Events { get; } = [];

        public void Log(
            AppEvent eventId,
            AppLogLevel level,
            string message,
            IReadOnlyDictionary<string, object?>? properties = null,
            Exception? exception = null) => Events.Add((eventId, level));
    }

    private sealed class StubCharacterReader(CharacterIdentity? identity) : ICharacterReader
    {
        public ValueTask<CharacterIdentity?> ReadAsync(
            PwClient client,
            CancellationToken cancellationToken = default) =>
            ValueTask.FromResult(identity);
    }
}
