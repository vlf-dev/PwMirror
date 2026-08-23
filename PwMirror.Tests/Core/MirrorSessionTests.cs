using PwMirror.Core.Models;

namespace PwMirror.Tests.Core;

public sealed class MirrorSessionTests
{
    [Fact]
    public void NewSessionIsDisabledAndHasNoAssignments()
    {
        var session = new MirrorSession();

        Assert.False(session.Enabled);
        Assert.Null(session.Primary);
        Assert.Empty(session.Secondaries);
        Assert.Empty(session.EnabledKeys);
    }

    [Fact]
    public void EnabledKeysCanBeSelectedIndependently()
    {
        var session = new MirrorSession();

        session.SetKeyEnabled(MirrorKey.F1, enabled: true);
        session.SetKeyEnabled(MirrorKey.D3, enabled: true);
        session.SetKeyEnabled(MirrorKey.F1, enabled: false);

        Assert.False(session.IsKeyEnabled(MirrorKey.F1));
        Assert.True(session.IsKeyEnabled(MirrorKey.D3));
        Assert.Equal([MirrorKey.D3], session.EnabledKeys);
    }

    [Fact]
    public void SetPrimaryRemovesSameClientFromSecondaries()
    {
        var client = CreateClient(10, "Primary");
        var session = new MirrorSession();
        session.SetSecondary(client, selected: true);

        session.SetPrimary(client);

        Assert.Equal(client, session.Primary);
        Assert.Empty(session.Secondaries);
    }

    [Fact]
    public void SetSecondaryRejectsCurrentPrimary()
    {
        var client = CreateClient(10, "Primary");
        var session = new MirrorSession();
        session.SetPrimary(client);

        var exception = Assert.Throws<InvalidOperationException>(
            () => session.SetSecondary(client, selected: true));

        Assert.Contains("principal", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ReconcileClientsPreservesAssignmentsByProcessIdAndRemovesMissingClients()
    {
        var originalPrimary = CreateClient(10, "Primary");
        var originalSecondary = CreateClient(20, "Secondary");
        var session = new MirrorSession();
        session.SetPrimary(originalPrimary);
        session.SetSecondary(originalSecondary, selected: true);
        var refreshedSecondary = CreateClient(20, "Secondary refreshed");

        session.ReconcileClients([refreshedSecondary]);

        Assert.Null(session.Primary);
        Assert.Equal(refreshedSecondary, Assert.Single(session.Secondaries));
    }

    private static PwClient CreateClient(int processId, string name) => new()
    {
        ProcessId = processId,
        ProcessName = "elementclient_64",
        WindowHandle = (nint)processId,
        CharacterName = name,
        Architecture = ProcessArchitecture.X64,
        Status = ClientStatus.Detected,
        LastUpdatedUtc = DateTimeOffset.UtcNow
    };
}
