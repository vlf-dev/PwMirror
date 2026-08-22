using System.Diagnostics;
using PwMirror.Windows.ProcessManager;
using PwMirror.Windows.WindowManager;

namespace PwMirror.Tests.Windows;

public sealed class SystemProcessCatalogTests
{
    [Fact]
    public async Task FindByNamesAsyncFindsCurrentProcessWithoutFailing()
    {
        using var currentProcess = Process.GetCurrentProcess();
        var catalog = new SystemProcessCatalog();

        var snapshots = await catalog.FindByNamesAsync([currentProcess.ProcessName]);

        Assert.Contains(snapshots, snapshot => snapshot.ProcessId == currentProcess.Id);
    }

    [Fact]
    public async Task FindByNamesAsyncUsesEnumeratedTopLevelWindowForProcess()
    {
        using var currentProcess = Process.GetCurrentProcess();
        var expectedHandle = (nint)0x1234;
        var windowCatalog = new StubWindowCatalog(
            [new WindowSnapshot(currentProcess.Id, expectedHandle, "KnownCharacter::MetaPW", true)]);
        var catalog = new SystemProcessCatalog(windowCatalog);

        var snapshots = await catalog.FindByNamesAsync([currentProcess.ProcessName]);

        var snapshot = Assert.Single(
            snapshots,
            candidate => candidate.ProcessId == currentProcess.Id);
        Assert.Equal(expectedHandle, snapshot.WindowHandle);
        Assert.Equal("KnownCharacter::MetaPW", snapshot.WindowTitle);
    }

    [Fact]
    public void SelectBestWindowPrefersVisibleWindowBeforeHiddenTitledWindow()
    {
        WindowSnapshot[] windows =
        [
            new(1, (nint)0x20, "Hidden title", false),
            new(1, (nint)0x10, "Visible title", true)
        ];

        var selected = SystemProcessCatalog.SelectBestWindow(windows);

        Assert.NotNull(selected);
        Assert.Equal((nint)0x10, selected.WindowHandle);
    }

    private sealed class StubWindowCatalog(IReadOnlyList<WindowSnapshot> windows) : IWindowCatalog
    {
        public IReadOnlyList<WindowSnapshot> GetTopLevelWindows() => windows;
    }
}
