namespace PwMirror.Windows.WindowManager;

public interface IWindowCatalog
{
    IReadOnlyList<WindowSnapshot> GetTopLevelWindows();
}
