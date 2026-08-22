using CommunityToolkit.Mvvm.ComponentModel;
using PwMirror.Core.Models;

namespace PwMirror.App.ViewModels;

public partial class SecondaryClientViewModel : ObservableObject
{
    public SecondaryClientViewModel(PwClient client, bool isSelected)
    {
        Client = client ?? throw new ArgumentNullException(nameof(client));
        _isSelected = isSelected;
    }

    public event EventHandler? SelectionChanged;

    public PwClient Client { get; }

    [ObservableProperty]
    private bool _isSelected;

    partial void OnIsSelectedChanged(bool value) =>
        SelectionChanged?.Invoke(this, EventArgs.Empty);
}
