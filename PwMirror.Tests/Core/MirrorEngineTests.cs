using PwMirror.Core.Models;
using PwMirror.Core.Services;

namespace PwMirror.Tests.Core;

public sealed class MirrorEngineTests
{
    [Fact]
    public void EnableRequiresPrimary()
    {
        var engine = new MirrorEngine(new MirrorSession());

        var result = engine.Enable();

        Assert.Equal(MirrorActivationResult.MissingPrimary, result);
        Assert.False(engine.Session.Enabled);
    }

    [Fact]
    public void EnableRequiresAtLeastOneSecondary()
    {
        var session = new MirrorSession();
        session.SetPrimary(CreateClient(10));
        session.SetKeyEnabled(MirrorKey.F1, enabled: true);
        var engine = new MirrorEngine(session);

        var result = engine.Enable();

        Assert.Equal(MirrorActivationResult.MissingSecondaries, result);
        Assert.False(session.Enabled);
    }

    [Fact]
    public void EnableRequiresAtLeastOneKey()
    {
        var session = new MirrorSession();
        session.SetPrimary(CreateClient(10));
        session.SetSecondary(CreateClient(20), selected: true);
        var engine = new MirrorEngine(session);

        var result = engine.Enable();

        Assert.Equal(MirrorActivationResult.MissingKeys, result);
        Assert.False(session.Enabled);
    }

    [Fact]
    public void EnableAndDisableControlCircuitBreaker()
    {
        var session = CreateReadySession();
        var engine = new MirrorEngine(session);

        var result = engine.Enable();

        Assert.Equal(MirrorActivationResult.Activated, result);
        Assert.True(session.Enabled);

        engine.Disable();

        Assert.False(session.Enabled);
    }

    [Fact]
    public void AssignmentChangeDisablesActiveSession()
    {
        var session = CreateReadySession();
        var engine = new MirrorEngine(session);
        engine.Enable();

        session.SetSecondary(CreateClient(30), selected: true);

        Assert.False(session.Enabled);
    }

    [Fact]
    public void RefreshWithSameProcessIdsKeepsActiveSession()
    {
        var session = CreateReadySession();
        var engine = new MirrorEngine(session);
        engine.Enable();

        session.ReconcileClients([CreateClient(10), CreateClient(20)]);

        Assert.True(session.Enabled);
    }

    [Fact]
    public void MissingAssignedClientDuringRefreshDisablesActiveSession()
    {
        var session = CreateReadySession();
        var engine = new MirrorEngine(session);
        engine.Enable();

        session.ReconcileClients([CreateClient(10)]);

        Assert.False(session.Enabled);
    }

    private static MirrorSession CreateReadySession()
    {
        var session = new MirrorSession();
        session.SetPrimary(CreateClient(10));
        session.SetSecondary(CreateClient(20), selected: true);
        session.SetKeyEnabled(MirrorKey.F1, enabled: true);
        return session;
    }

    private static PwClient CreateClient(int processId) => new()
    {
        ProcessId = processId,
        ProcessName = "elementclient_64",
        WindowHandle = (nint)processId,
        CharacterName = $"Character {processId}",
        Architecture = ProcessArchitecture.X64,
        Status = ClientStatus.Detected,
        LastUpdatedUtc = DateTimeOffset.UtcNow
    };
}
