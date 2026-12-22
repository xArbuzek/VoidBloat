using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.UI.Xaml.Media;
using VoidBloat.Core.Tweaks;

namespace VoidBloat.App.ViewModels;

public sealed partial class TweakItemViewModel(Tweak tweak) : ObservableObject
{
    public Tweak Tweak { get; } = tweak;

    [ObservableProperty] private bool _isSelected;
    [ObservableProperty] private bool _isVisible = true;

    public string RiskText => RiskStyle.Text(Tweak.Risk);
    public Brush RiskBrush => RiskStyle.Brush(Tweak.Risk);
    public string RegistryText => string.Join(Environment.NewLine, Tweak.Changes.Select(c => $"{c.Path} = {c.Desired}"));

    public bool Matches(string query) =>
        string.IsNullOrWhiteSpace(query)
        || Tweak.Name.Contains(query, StringComparison.OrdinalIgnoreCase)
        || Tweak.Description.Contains(query, StringComparison.OrdinalIgnoreCase)
        || Tweak.Category.ToString().Contains(query, StringComparison.OrdinalIgnoreCase);
}
