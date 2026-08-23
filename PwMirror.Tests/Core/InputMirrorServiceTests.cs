using PwMirror.Core.Interfaces;
using PwMirror.Core.Logging;
using PwMirror.Core.Models;
using PwMirror.Core.Services;

namespace PwMirror.Tests.Core;

public sealed class InputMirrorServiceTests
{
    [Fact]
    public void DisabledSessionDoesNotSendInput()
    {
        var context = CreateContext();

        var mirrored = context.Service.Handle(new KeyboardInputEvent(MirrorKey.F1, KeyTransition.Down));

        Assert.False(mirrored);
        Assert.Empty(context.Sender.Events);
    }

    [Fact]
    public void InputFromAnotherForegroundProcessIsRejected()
    {
        var context = CreateContext(foregroundProcessId: 999);
        context.Engine.Enable();

        var mirrored = context.Service.Handle(new KeyboardInputEvent(MirrorKey.F1, KeyTransition.Down));

        Assert.False(mirrored);
        Assert.Empty(context.Sender.Events);
    }

    [Fact]
    public void DisabledKeyIsRejected()
    {
        var context = CreateContext();
        context.Session.SetKeyEnabled(MirrorKey.F2, enabled: true);
        context.Session.SetKeyEnabled(MirrorKey.F1, enabled: false);
        context.Engine.Enable();

        var mirrored = context.Service.Handle(new KeyboardInputEvent(MirrorKey.F1, KeyTransition.Down));

        Assert.False(mirrored);
        Assert.Empty(context.Sender.Events);
    }

    [Fact]
    public void EnabledKeyIsSentToEverySecondary()
    {
        var context = CreateContext(secondSecondary: true);
        context.Engine.Enable();

        context.Service.Handle(new KeyboardInputEvent(MirrorKey.F1, KeyTransition.Down));
        context.Service.Handle(new KeyboardInputEvent(MirrorKey.F1, KeyTransition.Up));

        Assert.Equal(
            [
                new SentInput((nint)20, MirrorKey.F1, KeyTransition.Down),
                new SentInput((nint)30, MirrorKey.F1, KeyTransition.Down),
                new SentInput((nint)20, MirrorKey.F1, KeyTransition.Up),
                new SentInput((nint)30, MirrorKey.F1, KeyTransition.Up)
            ],
            context.Sender.Events);
    }

    [Fact]
    public void KeyUpIsSentAfterSessionWasDisabled()
    {
        var context = CreateContext();
        context.Engine.Enable();
        context.Service.Handle(new KeyboardInputEvent(MirrorKey.F1, KeyTransition.Down));

        context.Engine.Disable();
        var released = context.Service.Handle(new KeyboardInputEvent(MirrorKey.F1, KeyTransition.Up));

        Assert.True(released);
        Assert.Equal(KeyTransition.Up, context.Sender.Events[^1].Transition);
    }

    [Fact]
    public void ReleaseAllReleasesEveryPressedKey()
    {
        var context = CreateContext();
        context.Session.SetKeyEnabled(MirrorKey.D1, enabled: true);
        context.Engine.Enable();
        context.Service.Handle(new KeyboardInputEvent(MirrorKey.F1, KeyTransition.Down));
        context.Service.Handle(new KeyboardInputEvent(MirrorKey.D1, KeyTransition.Down));

        context.Service.ReleaseAll();

        Assert.Equal(4, context.Sender.Events.Count);
        Assert.Equal(2, context.Sender.Events.Count(input => input.Transition == KeyTransition.Up));
    }

    private static TestContext CreateContext(
        int foregroundProcessId = 10,
        bool secondSecondary = false)
    {
        var session = new MirrorSession();
        session.SetPrimary(CreateClient(10));
        session.SetSecondary(CreateClient(20), selected: true);
        if (secondSecondary)
        {
            session.SetSecondary(CreateClient(30), selected: true);
        }

        session.SetKeyEnabled(MirrorKey.F1, enabled: true);
        var sender = new RecordingInputSender();
        var engine = new MirrorEngine(session);
        var service = new InputMirrorService(
            session,
            new FixedForegroundProcessProvider(foregroundProcessId),
            sender,
            new NullLogger());
        return new TestContext(session, engine, service, sender);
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

    private sealed record TestContext(
        MirrorSession Session,
        MirrorEngine Engine,
        InputMirrorService Service,
        RecordingInputSender Sender);

    private sealed class FixedForegroundProcessProvider(int processId) : IForegroundProcessProvider
    {
        public int? GetForegroundProcessId() => processId;
    }

    private sealed class RecordingInputSender : IInputSender
    {
        public List<SentInput> Events { get; } = [];

        public InputSendResult SendKeyEvent(
            nint windowHandle,
            MirrorKey key,
            KeyTransition transition)
        {
            Events.Add(new SentInput(windowHandle, key, transition));
            return InputSendResult.Success;
        }
    }

    private sealed class NullLogger : IAppLogger
    {
        public void Log(
            AppEvent eventId,
            AppLogLevel level,
            string message,
            IReadOnlyDictionary<string, object?>? properties = null,
            Exception? exception = null)
        {
        }
    }

    private sealed record SentInput(
        nint WindowHandle,
        MirrorKey Key,
        KeyTransition Transition);
}
