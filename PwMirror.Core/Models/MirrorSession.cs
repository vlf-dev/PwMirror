namespace PwMirror.Core.Models;

/// <summary>
/// Owns the assignment invariants for one primary and zero or more secondaries.
/// </summary>
public sealed class MirrorSession
{
    private readonly Dictionary<int, PwClient> _secondaries = [];
    private readonly HashSet<MirrorKey> _enabledKeys = [];

    public PwClient? Primary { get; private set; }

    public IReadOnlyList<PwClient> Secondaries => _secondaries.Values
        .OrderBy(client => client.ProcessId)
        .ToArray();

    public bool Enabled { get; private set; }

    public IReadOnlyList<MirrorKey> EnabledKeys => _enabledKeys
        .OrderBy(key => key)
        .ToArray();

    public bool IsKeyEnabled(MirrorKey key) => _enabledKeys.Contains(key);

    public void SetKeyEnabled(MirrorKey key, bool enabled)
    {
        if (!Enum.IsDefined(key))
        {
            throw new ArgumentOutOfRangeException(nameof(key), key, "Tecla não suportada.");
        }

        if (enabled)
        {
            _enabledKeys.Add(key);
        }
        else
        {
            _enabledKeys.Remove(key);
        }

        EnsureSafeEnabledState();
    }

    public void SetPrimary(PwClient? client)
    {
        var assignmentChanged = Primary?.ProcessId != client?.ProcessId;
        Primary = client;

        if (client is not null)
        {
            _secondaries.Remove(client.ProcessId);
        }

        if (assignmentChanged)
        {
            Enabled = false;
        }

        EnsureSafeEnabledState();
    }

    public void SetSecondary(PwClient client, bool selected)
    {
        ArgumentNullException.ThrowIfNull(client);

        if (selected && Primary?.ProcessId == client.ProcessId)
        {
            throw new InvalidOperationException(
                "O personagem principal não pode ser selecionado como secundário.");
        }

        var assignmentChanged = selected != _secondaries.ContainsKey(client.ProcessId);

        if (selected)
        {
            _secondaries[client.ProcessId] = client;
        }
        else
        {
            _secondaries.Remove(client.ProcessId);
        }

        if (assignmentChanged)
        {
            Enabled = false;
        }

        EnsureSafeEnabledState();
    }

    public bool IsSecondary(int processId) => _secondaries.ContainsKey(processId);

    public void ReconcileClients(IReadOnlyCollection<PwClient> availableClients)
    {
        ArgumentNullException.ThrowIfNull(availableClients);

        var clientsByProcessId = availableClients.ToDictionary(client => client.ProcessId);
        var previousPrimaryProcessId = Primary?.ProcessId;
        var previousSecondaryProcessIds = _secondaries.Keys.ToHashSet();

        if (Primary is not null)
        {
            Primary = clientsByProcessId.GetValueOrDefault(Primary.ProcessId);
        }

        foreach (var processId in _secondaries.Keys.ToArray())
        {
            if (clientsByProcessId.TryGetValue(processId, out var currentClient) &&
                Primary?.ProcessId != processId)
            {
                _secondaries[processId] = currentClient;
            }
            else
            {
                _secondaries.Remove(processId);
            }
        }

        var assignmentsChanged = previousPrimaryProcessId != Primary?.ProcessId ||
            !previousSecondaryProcessIds.SetEquals(_secondaries.Keys);

        if (assignmentsChanged)
        {
            Enabled = false;
        }

        EnsureSafeEnabledState();
    }

    internal void SetEnabled(bool enabled)
    {
        if (enabled && (Primary is null || _secondaries.Count == 0 || _enabledKeys.Count == 0))
        {
            throw new InvalidOperationException(
                "A sessão exige um personagem principal, ao menos um secundário e uma tecla habilitada para ser ativada.");
        }

        Enabled = enabled;
    }

    private void EnsureSafeEnabledState()
    {
        if (Primary is null || _secondaries.Count == 0 || _enabledKeys.Count == 0)
        {
            Enabled = false;
        }
    }
}
