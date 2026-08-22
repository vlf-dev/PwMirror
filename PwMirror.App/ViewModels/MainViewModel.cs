using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PwMirror.Core.Interfaces;
using PwMirror.Core.Logging;
using PwMirror.Core.Models;
using PwMirror.Core.Services;

namespace PwMirror.App.ViewModels;

public partial class MainViewModel(
    IClientDiscovery clientDiscovery,
    IAppLogger logger,
    MirrorEngine mirrorEngine) : ObservableObject
{
    private bool _isReconcilingSelection;

    public ObservableCollection<PwClient> Clients { get; } = [];

    public ObservableCollection<PwClient> PrimaryCandidates { get; } = [];

    public ObservableCollection<SecondaryClientViewModel> SecondaryCandidates { get; } = [];

    public MirrorSession MirrorSession => mirrorEngine.Session;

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

            return MirrorSession.Secondaries.Count == 0
                ? "Selecione ao menos um secundário"
                : "Pronto para ativar";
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
        MirrorSession.SetPrimary(newValue);
        RebuildSecondaryCandidates();
        RefreshMirrorState(wasEnabled, "PrimaryChanged");

        logger.Log(
            AppEvent.PrimaryChanged,
            AppLogLevel.Information,
            "Personagem principal alterado.",
            new Dictionary<string, object?>
            {
                ["PreviousProcessId"] = oldValue?.ProcessId,
                ["ProcessId"] = newValue?.ProcessId
            });
    }

    private bool CanToggleMirror() => MirrorSession.Enabled || mirrorEngine.CanEnable;

    [RelayCommand(CanExecute = nameof(CanToggleMirror))]
    private void ToggleMirror()
    {
        if (MirrorSession.Enabled)
        {
            mirrorEngine.Disable();
            logger.Log(
                AppEvent.MirrorDisabled,
                AppLogLevel.Information,
                "Espelhamento global desativado pelo usuário.");
        }
        else
        {
            var result = mirrorEngine.Enable();
            if (result != MirrorActivationResult.Activated &&
                result != MirrorActivationResult.AlreadyEnabled)
            {
                return;
            }

            logger.Log(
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
            var discoveredClients = await clientDiscovery.RefreshAsync();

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
            logger.Log(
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
            logger.Log(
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
        MirrorSession.SetSecondary(candidate.Client, candidate.IsSelected);
        RefreshMirrorState(wasEnabled, "SecondarySelectionChanged");

        logger.Log(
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
            logger.Log(
                AppEvent.MirrorDisabled,
                AppLogLevel.Information,
                "Espelhamento global desativado automaticamente por segurança.",
                new Dictionary<string, object?> { ["Reason"] = disableReason });
        }
    }
}
