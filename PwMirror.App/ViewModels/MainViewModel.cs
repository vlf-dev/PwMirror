using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PwMirror.Core.Interfaces;
using PwMirror.Core.Logging;
using PwMirror.Core.Models;
using PwMirror.Core.Services;

namespace PwMirror.App.ViewModels;

public partial class MainViewModel : ObservableObject, IDisposable
{
    private readonly IClientDiscovery _clientDiscovery;
    private readonly IAppLogger _logger;
    private readonly MirrorEngine _mirrorEngine;
    private readonly InputMirrorService _inputMirrorService;
    private readonly IKeyboardInputSource _keyboardInputSource;
    private bool _isReconcilingSelection;

    public MainViewModel(
        IClientDiscovery clientDiscovery,
        IAppLogger logger,
        MirrorEngine mirrorEngine,
        InputMirrorService inputMirrorService,
        IKeyboardInputSource keyboardInputSource)
    {
        _clientDiscovery = clientDiscovery ?? throw new ArgumentNullException(nameof(clientDiscovery));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _mirrorEngine = mirrorEngine ?? throw new ArgumentNullException(nameof(mirrorEngine));
        _inputMirrorService = inputMirrorService ?? throw new ArgumentNullException(nameof(inputMirrorService));
        _keyboardInputSource = keyboardInputSource ?? throw new ArgumentNullException(nameof(keyboardInputSource));

        SpaceKeyOption = CreateKeyOption(MirrorKey.Space, "SpaceBar");
        FunctionKeyOptions = new ObservableCollection<MirrorKeyOptionViewModel>(
            Enumerable.Range(1, 8)
                .Select(number => CreateKeyOption(MirrorKey.F1 + (number - 1), $"F{number}")));
        NumberKeyOptions = new ObservableCollection<MirrorKeyOptionViewModel>(
            Enumerable.Range(1, 9)
                .Select(number => CreateKeyOption(
                    MirrorKey.D1 + (number - 1),
                    number.ToString(CultureInfo.InvariantCulture))));

        _keyboardInputSource.InputReceived += OnKeyboardInputReceived;
        _keyboardInputSource.EmergencyStopRequested += OnEmergencyStopRequested;
    }

    public ObservableCollection<PwClient> Clients { get; } = [];

    public ObservableCollection<PwClient> PrimaryCandidates { get; } = [];

    public ObservableCollection<SecondaryClientViewModel> SecondaryCandidates { get; } = [];

    public MirrorKeyOptionViewModel SpaceKeyOption { get; }

    public ObservableCollection<MirrorKeyOptionViewModel> FunctionKeyOptions { get; }

    public ObservableCollection<MirrorKeyOptionViewModel> NumberKeyOptions { get; }

    public MirrorSession MirrorSession => _mirrorEngine.Session;

    [ObservableProperty]
    private PwClient? _selectedPrimary;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(RefreshButtonText))]
    private bool _isRefreshing;

    [ObservableProperty]
    private string _statusMessage = "Aguardando primeira atualização.";

    [ObservableProperty]
    private string _lastRefreshText = "Ainda não atualizado";

    public string ClientCountText => Clients.Count == 1
        ? "1 cliente detectado"
        : $"{Clients.Count} clientes detectados";

    public string RefreshButtonText => IsRefreshing ? "Atualizando..." : "Atualizar";

    public bool IsMirrorEnabled => MirrorSession.Enabled;

    public string MirrorStateText => IsMirrorEnabled ? "ATIVO" : "DESATIVADO";

    public string MirrorToggleText => IsMirrorEnabled ? "DESATIVAR" : "ATIVAR";

    public string MirrorReadinessText
    {
        get
        {
            if (IsMirrorEnabled)
            {
                return "Disjuntor global ativado";
            }

            if (MirrorSession.Primary is null)
            {
                return "Selecione o personagem principal";
            }

            if (MirrorSession.Secondaries.Count == 0)
            {
                return "Selecione ao menos um secundário";
            }

            return MirrorSession.EnabledKeys.Count == 0
                ? "Selecione ao menos uma tecla"
                : "Pronto para ativar • emergência: Ctrl+Shift+F12";
        }
    }

    public Task InitializeAsync() => RefreshAsync();

    partial void OnSelectedPrimaryChanged(PwClient? oldValue, PwClient? newValue)
    {
        if (_isReconcilingSelection)
        {
            return;
        }

        var wasEnabled = MirrorSession.Enabled;
        if (wasEnabled)
        {
            _inputMirrorService.ReleaseAll();
        }

        MirrorSession.SetPrimary(newValue);
        RebuildSecondaryCandidates();
        RefreshMirrorState(wasEnabled, "PrimaryChanged");

        _logger.Log(
            AppEvent.PrimaryChanged,
            AppLogLevel.Information,
            "Personagem principal alterado.",
            new Dictionary<string, object?>
            {
                ["PreviousProcessId"] = oldValue?.ProcessId,
                ["ProcessId"] = newValue?.ProcessId
            });
    }

    private bool CanToggleMirror() => MirrorSession.Enabled || _mirrorEngine.CanEnable;

    [RelayCommand(CanExecute = nameof(CanToggleMirror))]
    private void ToggleMirror()
    {
        if (MirrorSession.Enabled)
        {
            _inputMirrorService.ReleaseAll();
            _mirrorEngine.Disable();
            _logger.Log(
                AppEvent.MirrorDisabled,
                AppLogLevel.Information,
                "Espelhamento global desativado pelo usuário.");
        }
        else
        {
            var result = _mirrorEngine.Enable();
            if (result != MirrorActivationResult.Activated &&
                result != MirrorActivationResult.AlreadyEnabled)
            {
                return;
            }

            _logger.Log(
                AppEvent.MirrorEnabled,
                AppLogLevel.Information,
                "Espelhamento global ativado.",
                new Dictionary<string, object?>
                {
                    ["PrimaryProcessId"] = MirrorSession.Primary?.ProcessId,
                    ["SecondaryProcessIds"] = MirrorSession.Secondaries
                        .Select(client => client.ProcessId)
                        .ToArray()
                });
        }

        RefreshMirrorState();
    }

    [RelayCommand(AllowConcurrentExecutions = false)]
    private async Task RefreshAsync()
    {
        IsRefreshing = true;
        StatusMessage = "Procurando processos configurados...";

        try
        {
            var discoveredClients = await _clientDiscovery.RefreshAsync();

            Clients.Clear();
            foreach (var client in discoveredClients)
            {
                Clients.Add(client);
            }

            ReconcileSelection();

            OnPropertyChanged(nameof(ClientCountText));
            LastRefreshText = $"Atualizado em {DateTimeOffset.Now:dd/MM/yyyy HH:mm:ss}";
            StatusMessage = Clients.Count == 0
                ? "Nenhum cliente configurado está em execução."
                : "Descoberta concluída.";
        }
        catch (Exception exception)
        {
            StatusMessage = "Falha ao atualizar. Consulte o log para detalhes.";
            _logger.Log(
                AppEvent.UnexpectedError,
                AppLogLevel.Error,
                "Falha ao atualizar clientes pela interface.",
                exception: exception);
        }
        finally
        {
            IsRefreshing = false;
        }
    }

    private void ReconcileSelection()
    {
        var identifiedClients = Clients
            .Where(client => !string.IsNullOrWhiteSpace(client.CharacterName))
            .ToArray();
        var previousPrimaryProcessId = MirrorSession.Primary?.ProcessId;

        var wasEnabled = MirrorSession.Enabled;
        if (wasEnabled)
        {
            _inputMirrorService.ReleaseAll();
        }

        MirrorSession.ReconcileClients(identifiedClients);

        _isReconcilingSelection = true;
        try
        {
            PrimaryCandidates.Clear();
            foreach (var client in identifiedClients)
            {
                PrimaryCandidates.Add(client);
            }

            SelectedPrimary = MirrorSession.Primary;
            RebuildSecondaryCandidates();
        }
        finally
        {
            _isReconcilingSelection = false;
        }

        if (previousPrimaryProcessId is not null && MirrorSession.Primary is null)
        {
            _logger.Log(
                AppEvent.PrimaryChanged,
                AppLogLevel.Information,
                "Personagem principal deixou de estar disponível.",
                new Dictionary<string, object?>
                {
                    ["PreviousProcessId"] = previousPrimaryProcessId,
                    ["ProcessId"] = null
                });
        }

        RefreshMirrorState(wasEnabled, "ClientsReconciled");
    }

    private void RebuildSecondaryCandidates()
    {
        foreach (var candidate in SecondaryCandidates)
        {
            candidate.SelectionChanged -= OnSecondarySelectionChanged;
        }

        SecondaryCandidates.Clear();

        foreach (var client in PrimaryCandidates.Where(
                     client => client.ProcessId != MirrorSession.Primary?.ProcessId))
        {
            var candidate = new SecondaryClientViewModel(
                client,
                MirrorSession.IsSecondary(client.ProcessId));
            candidate.SelectionChanged += OnSecondarySelectionChanged;
            SecondaryCandidates.Add(candidate);
        }
    }

    private void OnSecondarySelectionChanged(object? sender, EventArgs eventArgs)
    {
        if (_isReconcilingSelection || sender is not SecondaryClientViewModel candidate)
        {
            return;
        }

        var wasEnabled = MirrorSession.Enabled;
        if (wasEnabled)
        {
            _inputMirrorService.ReleaseAll();
        }

        MirrorSession.SetSecondary(candidate.Client, candidate.IsSelected);
        RefreshMirrorState(wasEnabled, "SecondarySelectionChanged");

        _logger.Log(
            candidate.IsSelected
                ? AppEvent.SecondarySelected
                : AppEvent.SecondaryDeselected,
            AppLogLevel.Information,
            candidate.IsSelected
                ? "Personagem secundário selecionado."
                : "Personagem secundário removido da seleção.",
            new Dictionary<string, object?>
            {
                ["ProcessId"] = candidate.Client.ProcessId
            });
    }

    private void RefreshMirrorState(bool wasEnabled = false, string? disableReason = null)
    {
        OnPropertyChanged(nameof(IsMirrorEnabled));
        OnPropertyChanged(nameof(MirrorStateText));
        OnPropertyChanged(nameof(MirrorToggleText));
        OnPropertyChanged(nameof(MirrorReadinessText));
        ToggleMirrorCommand.NotifyCanExecuteChanged();

        if (wasEnabled && !MirrorSession.Enabled)
        {
            _logger.Log(
                AppEvent.MirrorDisabled,
                AppLogLevel.Information,
                "Espelhamento global desativado automaticamente por segurança.",
                new Dictionary<string, object?> { ["Reason"] = disableReason });
        }
    }

    public void Dispose()
    {
        _keyboardInputSource.InputReceived -= OnKeyboardInputReceived;
        _keyboardInputSource.EmergencyStopRequested -= OnEmergencyStopRequested;
        _inputMirrorService.ReleaseAll();

        foreach (var option in AllKeyOptions())
        {
            option.SelectionChanged -= OnKeySelectionChanged;
        }

        GC.SuppressFinalize(this);
    }

    private MirrorKeyOptionViewModel CreateKeyOption(MirrorKey key, string label)
    {
        var option = new MirrorKeyOptionViewModel(key, label, MirrorSession.IsKeyEnabled(key));
        option.SelectionChanged += OnKeySelectionChanged;
        return option;
    }

    private IEnumerable<MirrorKeyOptionViewModel> AllKeyOptions()
    {
        yield return SpaceKeyOption;

        foreach (var option in FunctionKeyOptions)
        {
            yield return option;
        }

        foreach (var option in NumberKeyOptions)
        {
            yield return option;
        }
    }

    private void OnKeySelectionChanged(object? sender, EventArgs eventArgs)
    {
        if (sender is not MirrorKeyOptionViewModel option)
        {
            return;
        }

        var wasEnabled = MirrorSession.Enabled;
        if (wasEnabled && !option.IsSelected)
        {
            _inputMirrorService.ReleaseAll();
        }

        MirrorSession.SetKeyEnabled(option.Key, option.IsSelected);
        RefreshMirrorState(wasEnabled, "EnabledKeysChanged");
    }

    private void OnKeyboardInputReceived(object? sender, KeyboardInputEvent input) =>
        _inputMirrorService.Handle(input);

    private void OnEmergencyStopRequested(object? sender, EventArgs eventArgs)
    {
        if (!MirrorSession.Enabled)
        {
            return;
        }

        _inputMirrorService.ReleaseAll();
        _mirrorEngine.Disable();
        _logger.Log(
            AppEvent.MirrorDisabled,
            AppLogLevel.Warning,
            "Espelhamento global desativado pelo atalho de emergência.",
            new Dictionary<string, object?> { ["Shortcut"] = "Ctrl+Shift+F12" });
        RefreshMirrorState();
    }
}
