using PwMirror.App.ViewModels;
using PwMirror.Core.Interfaces;
using PwMirror.Core.Logging;
using PwMirror.Core.Models;
using PwMirror.Core.Services;

namespace PwMirror.Tests.App;

public sealed class MainViewModelTests
{
    [Fact]
    public async Task InitializeAsyncUpdatesEmptyStateWhenNoClientsExist()
    {
        var viewModel = CreateViewModel(new EmptyDiscovery());

        await viewModel.InitializeAsync();

        Assert.Empty(viewModel.Clients);
        Assert.Equal("0 clientes detectados", viewModel.ClientCountText);
        Assert.Equal("Nenhum cliente configurado está em execução.", viewModel.StatusMessage);
        Assert.False(viewModel.IsRefreshing);
    }

    [Fact]
    public async Task SelectingPrimaryRemovesItFromSecondaryCandidates()
    {
        var clients = new[]
        {
            CreateClient(9400, "iLogUdie"),
            CreateClient(31740, "HaveaNiceDay")
        };
        var viewModel = CreateViewModel(new FixedDiscovery(clients));
        await viewModel.InitializeAsync();

        viewModel.SelectedPrimary = clients[0];

        Assert.Equal(clients[0], viewModel.MirrorSession.Primary);
        var secondary = Assert.Single(viewModel.SecondaryCandidates);
        Assert.Equal(31740, secondary.Client.ProcessId);
    }

    [Fact]
    public async Task SecondaryCheckboxUpdatesMirrorSession()
    {
        var clients = new[]
        {
            CreateClient(9400, "iLogUdie"),
            CreateClient(31740, "HaveaNiceDay")
        };
        var viewModel = CreateViewModel(new FixedDiscovery(clients));
        await viewModel.InitializeAsync();
        viewModel.SelectedPrimary = clients[0];

        viewModel.SecondaryCandidates[0].IsSelected = true;

        var secondary = Assert.Single(viewModel.MirrorSession.Secondaries);
        Assert.Equal(31740, secondary.ProcessId);
    }

    [Fact]
    public async Task MirrorToggleIsAvailableOnlyWhenAssignmentsAreReady()
    {
        var clients = new[]
        {
            CreateClient(9400, "iLogUdie"),
            CreateClient(31740, "HaveaNiceDay")
        };
        var viewModel = CreateViewModel(new FixedDiscovery(clients));
        await viewModel.InitializeAsync();

        Assert.False(viewModel.ToggleMirrorCommand.CanExecute(null));

        viewModel.SelectedPrimary = clients[0];
        Assert.False(viewModel.ToggleMirrorCommand.CanExecute(null));

        viewModel.SecondaryCandidates[0].IsSelected = true;

        Assert.False(viewModel.ToggleMirrorCommand.CanExecute(null));
        Assert.Equal("Selecione ao menos uma tecla", viewModel.MirrorReadinessText);

        viewModel.FunctionKeyOptions[0].IsSelected = true;

        Assert.True(viewModel.ToggleMirrorCommand.CanExecute(null));
        Assert.StartsWith("Pronto para ativar", viewModel.MirrorReadinessText);
    }

    [Fact]
    public async Task MirrorToggleUpdatesGlobalState()
    {
        var clients = new[]
        {
            CreateClient(9400, "iLogUdie"),
            CreateClient(31740, "HaveaNiceDay")
        };
        var viewModel = CreateViewModel(new FixedDiscovery(clients));
        await viewModel.InitializeAsync();
        viewModel.SelectedPrimary = clients[0];
        viewModel.SecondaryCandidates[0].IsSelected = true;
        viewModel.FunctionKeyOptions[0].IsSelected = true;

        viewModel.ToggleMirrorCommand.Execute(null);

        Assert.True(viewModel.MirrorSession.Enabled);
        Assert.Equal("ATIVO", viewModel.MirrorStateText);
        Assert.Equal("DESATIVAR", viewModel.MirrorToggleText);

        viewModel.ToggleMirrorCommand.Execute(null);

        Assert.False(viewModel.MirrorSession.Enabled);
        Assert.Equal("DESATIVADO", viewModel.MirrorStateText);
    }

    [Fact]
    public async Task AssignmentChangeDisablesMirrorAndWritesAuditEvents()
    {
        var clients = new[]
        {
            CreateClient(9400, "iLogUdie"),
            CreateClient(31740, "HaveaNiceDay")
        };
        var logger = new RecordingLogger();
        var viewModel = CreateViewModel(new FixedDiscovery(clients), logger);
        await viewModel.InitializeAsync();
        viewModel.SelectedPrimary = clients[0];
        viewModel.SecondaryCandidates[0].IsSelected = true;
        viewModel.FunctionKeyOptions[0].IsSelected = true;
        viewModel.ToggleMirrorCommand.Execute(null);

        viewModel.SecondaryCandidates[0].IsSelected = false;

        Assert.False(viewModel.MirrorSession.Enabled);
        Assert.Contains(AppEvent.MirrorEnabled, logger.Events);
        Assert.Contains(AppEvent.MirrorDisabled, logger.Events);
    }

    private static MainViewModel CreateViewModel(
        IClientDiscovery clientDiscovery,
        IAppLogger? logger = null)
    {
        logger ??= new NullLogger();
        var session = new MirrorSession();
        return new MainViewModel(
            clientDiscovery,
            logger,
            new MirrorEngine(session),
            new InputMirrorService(
                session,
                new FixedForegroundProcessProvider(),
                new SuccessfulInputSender(),
                logger),
            new FakeKeyboardInputSource());
    }

    private sealed class EmptyDiscovery : IClientDiscovery
    {
        public ValueTask<IReadOnlyList<PwClient>> RefreshAsync(CancellationToken cancellationToken = default) =>
            ValueTask.FromResult<IReadOnlyList<PwClient>>([]);
    }

    private sealed class FixedDiscovery(IReadOnlyList<PwClient> clients) : IClientDiscovery
    {
        public ValueTask<IReadOnlyList<PwClient>> RefreshAsync(
            CancellationToken cancellationToken = default) =>
            ValueTask.FromResult(clients);
    }

    private static PwClient CreateClient(int processId, string characterName) => new()
    {
        ProcessId = processId,
        ProcessName = "elementclient_64",
        WindowHandle = (nint)processId,
        CharacterName = characterName,
        IntegrationProfile = "MetaPW-WindowTitle-v1",
        Architecture = ProcessArchitecture.X64,
        Status = ClientStatus.Detected,
        LastUpdatedUtc = DateTimeOffset.UtcNow
    };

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

    private sealed class RecordingLogger : IAppLogger
    {
        public List<AppEvent> Events { get; } = [];

        public void Log(
            AppEvent eventId,
            AppLogLevel level,
            string message,
            IReadOnlyDictionary<string, object?>? properties = null,
            Exception? exception = null) => Events.Add(eventId);
    }

    private sealed class FixedForegroundProcessProvider : IForegroundProcessProvider
    {
        public int? GetForegroundProcessId() => 9400;
    }

    private sealed class SuccessfulInputSender : IInputSender
    {
        public InputSendResult SendKeyEvent(
            nint windowHandle,
            MirrorKey key,
            KeyTransition transition) => InputSendResult.Success;
    }

    private sealed class FakeKeyboardInputSource : IKeyboardInputSource
    {
        public event EventHandler<KeyboardInputEvent>? InputReceived
        {
            add { }
            remove { }
        }

        public event EventHandler? EmergencyStopRequested
        {
            add { }
            remove { }
        }

        public void Start(nint windowHandle)
        {
        }

        public void Dispose()
        {
        }
    }
}
