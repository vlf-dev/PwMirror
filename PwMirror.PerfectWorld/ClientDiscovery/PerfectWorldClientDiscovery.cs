using PwMirror.Core.Interfaces;
using PwMirror.Core.Logging;
using PwMirror.Core.Models;

namespace PwMirror.PerfectWorld.ClientDiscovery;

public sealed class PerfectWorldClientDiscovery : IClientDiscovery, IDisposable
{
    private readonly IProcessCatalog _processCatalog;
    private readonly IReadOnlyCollection<string> _processNames;
    private readonly ICharacterReader? _characterReader;
    private readonly IAppLogger _logger;
    private readonly SemaphoreSlim _refreshLock = new(1, 1);
    private HashSet<int> _knownProcessIds = [];

    public PerfectWorldClientDiscovery(
        IProcessCatalog processCatalog,
        IReadOnlyCollection<string> processNames,
        IAppLogger logger)
        : this(processCatalog, processNames, characterReader: null, logger)
    {
    }

    public PerfectWorldClientDiscovery(
        IProcessCatalog processCatalog,
        IReadOnlyCollection<string> processNames,
        ICharacterReader? characterReader,
        IAppLogger logger)
    {
        ArgumentNullException.ThrowIfNull(processCatalog);
        ArgumentNullException.ThrowIfNull(processNames);
        ArgumentNullException.ThrowIfNull(logger);

        _processCatalog = processCatalog;
        _processNames = processNames;
        _characterReader = characterReader;
        _logger = logger;
    }

    public async ValueTask<IReadOnlyList<PwClient>> RefreshAsync(
        CancellationToken cancellationToken = default)
    {
        await _refreshLock.WaitAsync(cancellationToken).ConfigureAwait(false);

        try
        {
            _logger.Log(AppEvent.DiscoveryStarted, AppLogLevel.Debug, "Atualização de clientes iniciada.");

            var snapshots = await _processCatalog
                .FindByNamesAsync(_processNames, cancellationToken)
                .ConfigureAwait(false);

            var timestamp = DateTimeOffset.UtcNow;
            var clients = new List<PwClient>(snapshots.Count);

            foreach (var snapshot in snapshots)
            {
                var client = new PwClient
                {
                    ProcessId = snapshot.ProcessId,
                    ProcessName = snapshot.ProcessName,
                    WindowHandle = snapshot.WindowHandle,
                    WindowTitle = snapshot.WindowTitle,
                    Architecture = snapshot.Architecture,
                    Status = snapshot.Error is null
                        ? ClientStatus.Detected
                        : ClientStatus.PartialInformation,
                    Error = snapshot.Error,
                    LastUpdatedUtc = timestamp
                };

                client = await ReadCharacterAsync(client, cancellationToken).ConfigureAwait(false);
                clients.Add(client);
            }

            clients.Sort(static (left, right) => left.ProcessId.CompareTo(right.ProcessId));

            LogChanges(clients);

            _logger.Log(
                AppEvent.DiscoveryCompleted,
                AppLogLevel.Information,
                "Atualização de clientes concluída.",
                new Dictionary<string, object?> { ["ClientCount"] = clients.Count });

            return clients;
        }
        finally
        {
            _refreshLock.Release();
        }
    }

    private async ValueTask<PwClient> ReadCharacterAsync(
        PwClient client,
        CancellationToken cancellationToken)
    {
        if (_characterReader is null)
        {
            return client;
        }

        try
        {
            var identity = await _characterReader
                .ReadAsync(client, cancellationToken)
                .ConfigureAwait(false);

            if (identity is null)
            {
                return client;
            }

            _logger.Log(
                AppEvent.CharacterIdentified,
                AppLogLevel.Information,
                "Personagem identificado.",
                new Dictionary<string, object?>
                {
                    ["ProcessId"] = client.ProcessId,
                    ["IntegrationProfile"] = identity.IntegrationProfile
                });

            return client with
            {
                CharacterName = identity.CharacterName,
                IntegrationProfile = identity.IntegrationProfile
            };
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            _logger.Log(
                AppEvent.CharacterReadFailed,
                AppLogLevel.Warning,
                "Não foi possível identificar o personagem.",
                new Dictionary<string, object?> { ["ProcessId"] = client.ProcessId },
                exception);

            return client with
            {
                Status = ClientStatus.PartialInformation,
                Error = AppendError(client.Error, $"Personagem indisponível: {exception.Message}")
            };
        }
    }

    private static string AppendError(string? currentError, string additionalError) =>
        string.IsNullOrWhiteSpace(currentError)
            ? additionalError
            : $"{currentError} | {additionalError}";

    public void Dispose()
    {
        _refreshLock.Dispose();
    }

    private void LogChanges(IReadOnlyCollection<PwClient> clients)
    {
        var currentProcessIds = clients.Select(client => client.ProcessId).ToHashSet();

        foreach (var client in clients.Where(client => !_knownProcessIds.Contains(client.ProcessId)))
        {
            _logger.Log(
                AppEvent.ClientDetected,
                AppLogLevel.Information,
                "Cliente detectado.",
                new Dictionary<string, object?>
                {
                    ["ProcessId"] = client.ProcessId,
                    ["ProcessName"] = client.ProcessName,
                    ["WindowHandle"] = client.WindowHandleHex
                });
        }

        foreach (var processId in _knownProcessIds.Except(currentProcessIds))
        {
            _logger.Log(
                AppEvent.ClientRemoved,
                AppLogLevel.Information,
                "Cliente removido.",
                new Dictionary<string, object?> { ["ProcessId"] = processId });
        }

        _knownProcessIds = currentProcessIds;
    }
}
