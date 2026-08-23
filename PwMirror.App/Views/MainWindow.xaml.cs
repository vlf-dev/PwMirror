using System.Windows;
using System.Windows.Interop;
using PwMirror.App.ViewModels;
using PwMirror.Core.Interfaces;

namespace PwMirror.App.Views;

public partial class MainWindow : Window
{
    private readonly MainViewModel _viewModel;
    private readonly IKeyboardInputSource _keyboardInputSource;

    public MainWindow(
        MainViewModel viewModel,
        IKeyboardInputSource keyboardInputSource)
    {
        _viewModel = viewModel;
        _keyboardInputSource = keyboardInputSource;
        InitializeComponent();
        DataContext = viewModel;
        SourceInitialized += OnSourceInitialized;
        Closed += OnClosed;
    }

    private void OnSourceInitialized(object? sender, EventArgs eventArgs) =>
        _keyboardInputSource.Start(new WindowInteropHelper(this).Handle);

    private void OnClosed(object? sender, EventArgs eventArgs)
    {
        _viewModel.Dispose();
        _keyboardInputSource.Dispose();
    }
}
