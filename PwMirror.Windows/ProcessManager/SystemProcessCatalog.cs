using System.ComponentModel;
using System.Diagnostics;
using PwMirror.Core.Interfaces;
using PwMirror.Core.Models;
using PwMirror.Windows.WindowManager;

namespace PwMirror.Windows.ProcessManager;

public sealed class SystemProcessCatalog : IProcessCatalog
{
    private readonly IWindowCatalog _windowCatalog;

    public SystemProcessCatalog(IWindowCatalog? windowCatalog = null)
    {
        _windowCatalog = windowCatalog ?? new Win32WindowCatalog();
    }

    public ValueTask<IReadOnlyList<ProcessSnapshot>> FindByNamesAsync(
        IReadOnlyCollection<string> processNames,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(processNames);
        cancellationToken.ThrowIfCancellationRequested();

        var snapshots = new Dictionary<int, ProcessSnapshot>();
        var windowsByProcessId = GetWindowsByProcessId(out var windowCatalogError);

        foreach (var processName in processNames.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            cancellationToken.ThrowIfCancellationRequested();

            foreach (var process in Process.GetProcessesByName(processName))
            {
                using (process)
                {
                    windowsByProcessId.TryGetValue(process.Id, out var processWindows);
                    var snapshot = TryCreateSnapshot(
                        process,
                        processName,
                        processWindows ?? [],
                        windowCatalogError);
                    if (snapshot is not null)
                    {
                        snapshots[snapshot.ProcessId] = snapshot;
                    }
                }
            }
        }

        IReadOnlyList<ProcessSnapshot> result = snapshots.Values
            .OrderBy(snapshot => snapshot.ProcessId)
            .ToArray();

        return ValueTask.FromResult(result);
    }

    private Dictionary<int, IReadOnlyList<WindowSnapshot>> GetWindowsByProcessId(
        out string? error)
    {
        try
        {
            error = null;
            return _windowCatalog
                .GetTopLevelWindows()
                .GroupBy(window => window.ProcessId)
                .ToDictionary(
                    group => group.Key,
                    group => (IReadOnlyList<WindowSnapshot>)group.ToArray());
        }
        catch (Win32Exception exception)
        {
            error = $"Enumeração de janelas indisponível: {exception.Message}";
            return new Dictionary<int, IReadOnlyList<WindowSnapshot>>();
        }
    }

    private static ProcessSnapshot? TryCreateSnapshot(
        Process process,
        string configuredProcessName,
        IReadOnlyCollection<WindowSnapshot> processWindows,
        string? windowCatalogError)
    {
        try
        {
            process.Refresh();
            if (process.HasExited)
            {
                return null;
            }

            var processId = process.Id;
            var errors = new List<string>();
            if (windowCatalogError is not null)
            {
                errors.Add(windowCatalogError);
            }

            var windowHandle = nint.Zero;
            string? windowTitle = null;
            var selectedWindow = SelectBestWindow(processWindows);

            if (selectedWindow is not null)
            {
                windowHandle = selectedWindow.WindowHandle;
                windowTitle = selectedWindow.Title;
            }
            else
            {
                try
                {
                    windowHandle = process.MainWindowHandle;
                    windowTitle = string.IsNullOrWhiteSpace(process.MainWindowTitle)
                        ? null
                        : process.MainWindowTitle;
                }
                catch (InvalidOperationException exception)
                {
                    errors.Add($"Janela indisponível: {exception.Message}");
                }
            }

            var architecture = ProcessArchitecture.Unknown;
            try
            {
                architecture = ProcessArchitectureDetector.Detect(processId);
            }
            catch (Exception exception) when (exception is Win32Exception or EntryPointNotFoundException)
            {
                errors.Add($"Arquitetura indisponível: {exception.Message}");
            }

            return new ProcessSnapshot(
                processId,
                configuredProcessName,
                windowHandle,
                windowTitle,
                architecture,
                errors.Count == 0 ? null : string.Join(" | ", errors));
        }
        catch (InvalidOperationException)
        {
            // The process exited between enumeration and inspection.
            return null;
        }
    }

    internal static WindowSnapshot? SelectBestWindow(
        IReadOnlyCollection<WindowSnapshot> windows) =>
        windows
            .OrderByDescending(window => window.IsVisible)
            .ThenByDescending(window => !string.IsNullOrWhiteSpace(window.Title))
            .ThenBy(window => window.WindowHandle)
            .FirstOrDefault();
}
