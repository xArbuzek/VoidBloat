using System.Collections.ObjectModel;
using System.Text;
using CommunityToolkit.Mvvm.ComponentModel;
using VoidBloat.Core.Debloat;
using VoidBloat.Core.Platform;
using VoidBloat.Core.Tweaks;

namespace VoidBloat.App.ViewModels;

public sealed partial class DebloatViewModel(DebloatService service, IPrivilegeChecker privileges) : ObservableObject
{
    private List<DebloatItemViewModel> _items = new();

    public ObservableCollection<DebloatGroupViewModel> Groups { get; } = new();
    public bool ShowAdminWarning => !privileges.IsAdministrator;
    public bool HasScanned { get; private set; }
    public bool IsNotBusy => !IsBusy;
    public string SelectedCountText => $"{_items.Count(i => i.IsSelected)} of {_items.Count} selected";

    [ObservableProperty] private string _searchText = "";
    [ObservableProperty] private string _statusMessage = "Scanning for removable apps…";

    [ObservableProperty, NotifyPropertyChangedFor(nameof(IsNotBusy))]
    private bool _isBusy;

    partial void OnSearchTextChanged(string value)
    {
        foreach (var item in _items) item.IsVisible = item.Matches(value);
        foreach (var group in Groups) group.Refresh();
    }

    public async Task ScanAsync()
    {
        if (IsBusy) return;
        IsBusy = true;
        StatusMessage = "Scanning installed apps…";
        try
        {
            var apps = await service.ScanAsync();
            _items = apps.Select(a => new DebloatItemViewModel(a)).ToList();
            foreach (var item in _items)
                item.PropertyChanged += (_, e) =>
                {
                    if (e.PropertyName == nameof(DebloatItemViewModel.IsSelected)) OnPropertyChanged(nameof(SelectedCountText));
                };

            Groups.Clear();
            foreach (var g in _items.GroupBy(i => i.App.Definition.Category).OrderBy(g => g.Key))
                Groups.Add(new DebloatGroupViewModel(g.Key, g.ToList()));

            HasScanned = true;
            OnPropertyChanged(nameof(SelectedCountText));
            StatusMessage = _items.Count == 0
                ? "No removable preinstalled apps were found."
                : $"Found {_items.Count} removable app(s). Tick the ones you want to remove.";
        }
        catch (Exception ex)
        {
            StatusMessage = "Scan failed: " + ex.Message;
        }
        finally
        {
            IsBusy = false;
        }
    }

    public IReadOnlyList<InstalledApp> SelectedApps() => _items.Where(i => i.IsSelected).Select(i => i.App).ToList();

    public void SelectSafe()
    {
        foreach (var item in _items) item.IsSelected = item.IsVisible && item.IsSafe;
        StatusMessage = "Selected all visible apps marked Safe. Review the list before removing.";
    }

    public void ClearSelection()
    {
        foreach (var item in _items) item.IsSelected = false;
    }

    public string BuildPreview()
    {
        var sb = new StringBuilder();
        foreach (var app in SelectedApps())
            sb.AppendLine($"• {app.Definition.DisplayName}  [{RiskStyle.Text(app.Definition.Risk)}]  ({app.PackageName})");
        sb.AppendLine();
        sb.AppendLine(privileges.IsAdministrator
            ? "Apps will be removed for all users and from the provisioning list, so they do not come back for new accounts."
            : "Apps will be removed for the current user only (run as administrator to remove for all users).");
        sb.AppendLine();
        sb.Append("This cannot be undone by VoidBloat. Removed apps can normally be reinstalled from the Microsoft Store; " +
                  "System Restore does not bring them back.");
        return sb.ToString();
    }

    public async Task RemoveAsync()
    {
        var selected = SelectedApps();
        if (IsBusy || selected.Count == 0) return;

        IsBusy = true;
        try
        {
            var progress = new Progress<ApplyProgress>(p => StatusMessage = $"Removing… {p.Completed}/{p.Total}: {p.Current}");
            var results = await service.RemoveAsync(selected, progress);

            int Count(RemovalOutcome o) => results.Count(r => r.Outcome == o);
            var summary = $"Removed {Count(RemovalOutcome.Removed)}, skipped {Count(RemovalOutcome.Skipped)}, failed {Count(RemovalOutcome.Failed)}.";
            var firstFailure = results.FirstOrDefault(r => r.Outcome == RemovalOutcome.Failed);
            if (firstFailure is not null) summary += $" First error ({firstFailure.PackageName}): {firstFailure.Message}";

            IsBusy = false;
            await ScanAsync();
            StatusMessage = summary;
        }
        finally
        {
            IsBusy = false;
        }
    }
}
