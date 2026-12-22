using CommunityToolkit.Mvvm.ComponentModel;

namespace VoidBloat.App.ViewModels;

public sealed partial class TweakGroupViewModel(string title, IReadOnlyList<TweakItemViewModel> items) : ObservableObject
{
    public string Title { get; } = title;
    public IReadOnlyList<TweakItemViewModel> Items { get; } = items;

    [ObservableProperty] private bool _isVisible = true;

    public void Refresh() => IsVisible = Items.Any(i => i.IsVisible);
}
