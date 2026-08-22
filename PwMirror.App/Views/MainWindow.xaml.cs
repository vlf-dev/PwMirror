using System.Windows;
using PwMirror.App.ViewModels;

namespace PwMirror.App.Views;

public partial class MainWindow : Window
{
    public MainWindow(MainViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
    }
}
