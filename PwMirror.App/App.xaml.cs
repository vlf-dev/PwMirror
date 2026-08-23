using System.Configuration;
using System.Windows;
using System.IO;
using PwMirror.App.ViewModels;
using PwMirror.App.Views;
using PwMirror.Core.Configuration;
using PwMirror.Core.Logging;
using PwMirror.Core.Models;
using PwMirror.Core.Services;
using PwMirror.PerfectWorld.ClientDiscovery;
using PwMirror.PerfectWorld.CharacterReader;
using PwMirror.Windows.InputSender;
using PwMirror.Windows.KeyboardHook;
using PwMirror.Windows.ProcessManager;
using PwMirror.Windows.WindowManager;

namespace PwMirror.App;

public partial class App : Application, IDisposable
{
    private JsonLineAppLogger? _logger;
    private PerfectWorldClientDiscovery? _clientDiscovery;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var logDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "PwMirror",
            "logs");
        var logPath = Path.Combine(logDirectory, $"pwmirror-{DateTime.UtcNow:yyyyMMdd}.jsonl");
        _logger = new JsonLineAppLogger(logPath);

        DispatcherUnhandledException += (_, eventArgs) =>
        {
            _logger.Log(
                AppEvent.UnexpectedError,
                AppLogLevel.Error,
                "Erro não tratado na interface.",
                exception: eventArgs.Exception);
        };

        try
        {
            var settingsPath = Path.Combine(AppContext.BaseDirectory, "settings.json");
            var settings = JsonSettingsLoader.Load(settingsPath);

            _logger.Log(
                AppEvent.ConfigurationLoaded,
                AppLogLevel.Information,
                "Configuração carregada.",
                new Dictionary<string, object?>
                {
                    ["SettingsPath"] = settingsPath,
                    ["ProcessNames"] = settings.ClientDiscovery.ProcessNames,
                    ["WindowTitleProfiles"] = settings.CharacterDiscovery.WindowTitleProfiles
                        .Select(profile => profile.Id)
                        .ToArray()
                });

            _logger.Log(
                AppEvent.ApplicationStarted,
                AppLogLevel.Information,
                "PwMirror iniciado.",
                new Dictionary<string, object?> { ["Version"] = GetType().Assembly.GetName().Version?.ToString() });

            _clientDiscovery = new PerfectWorldClientDiscovery(
                new SystemProcessCatalog(),
                settings.ClientDiscovery.ProcessNames,
                new WindowTitleCharacterReader(settings.CharacterDiscovery.WindowTitleProfiles),
                _logger);

            var mirrorSession = new MirrorSession();
            var mirrorEngine = new MirrorEngine(mirrorSession);
            var keyboardInputSource = new RawInputKeyboardSource();
            var inputMirrorService = new InputMirrorService(
                mirrorSession,
                new Win32ForegroundProcessProvider(),
                new PostMessageInputSender(),
                _logger);
            var viewModel = new MainViewModel(
                _clientDiscovery,
                _logger,
                mirrorEngine,
                inputMirrorService,
                keyboardInputSource);
            var window = new MainWindow(viewModel, keyboardInputSource);
            MainWindow = window;
            window.Show();

            await viewModel.InitializeAsync();
        }
        catch (Exception exception)
        {
            _logger.Log(
                AppEvent.ConfigurationFailed,
                AppLogLevel.Error,
                "Falha ao iniciar o PwMirror.",
                exception: exception);

            MessageBox.Show(
                $"Não foi possível iniciar o PwMirror.\n\n{exception.Message}\n\nLog: {logPath}",
                "PwMirror",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            Shutdown(1);
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _logger?.Log(AppEvent.ApplicationStopped, AppLogLevel.Information, "PwMirror encerrado.");
        Dispose();
        base.OnExit(e);
    }

    public void Dispose()
    {
        _clientDiscovery?.Dispose();
        GC.SuppressFinalize(this);
    }
}

