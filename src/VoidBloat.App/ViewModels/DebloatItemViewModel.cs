using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.UI.Xaml.Media;
using VoidBloat.Core.Debloat;

namespace VoidBloat.App.ViewModels;

public sealed partial class DebloatItemViewModel(InstalledApp app) : ObservableObject
{
    public InstalledApp App { get; } = app;

    [ObservableProperty] private bool _isSelected;
    [ObservableProperty] private bool _isVisible = true;

    public string Name => App.Definition.DisplayName;
    public string PackageName => App.PackageName;
    public string Description => App.Definition.Description;
    public string Consequences => App.Definition.Consequences;
    public string RiskText => RiskStyle.Text(App.Definition.Risk);
    public Brush RiskBrush => RiskStyle.Brush(App.Definition.Risk);
    public bool IsSafe => App.Definition.Risk == VoidBloat.Core.Tweaks.RiskLevel.Safe;

    public bool Matches(string query) =>
        string.IsNullOrWhiteSpace(query)
        || Name.Contains(query, StringComparison.OrdinalIgnoreCase)
        || PackageName.Contains(query, StringComparison.OrdinalIgnoreCase)
        || Description.Contains(query, StringComparison.OrdinalIgnoreCase);
}

public sealed partial class DebloatGroupViewModel(string title, IReadOnlyList<DebloatItemViewModel> items) : ObservableObject
{
    public string Title { get; } = title;
    public IReadOnlyList<DebloatItemViewModel> Items { get; } = items;

    [ObservableProperty] private bool _isVisible = true;

    public void Refresh() => IsVisible = Items.Any(i => i.IsVisible);
}
