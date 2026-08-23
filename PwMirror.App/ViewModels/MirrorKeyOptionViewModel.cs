using CommunityToolkit.Mvvm.ComponentModel;
using PwMirror.Core.Models;

namespace PwMirror.App.ViewModels;

public partial class MirrorKeyOptionViewModel(
    MirrorKey key,
    string label,
    bool isSelected) : ObservableObject
{
    public event EventHandler? SelectionChanged;

    public MirrorKey Key { get; } = key;

    public string Label { get; } = label;

    [ObservableProperty]
    private bool _isSelected = isSelected;

    partial void OnIsSelectedChanged(bool value) => SelectionChanged?.Invoke(this, EventArgs.Empty);
}
