using System.Collections.ObjectModel;
using System.Text;
using CommunityToolkit.Mvvm.ComponentModel;
using VoidBloat.Core.Platform;
using VoidBloat.Core.Tweaks;

namespace VoidBloat.App.ViewModels;

public sealed partial class TweaksViewModel : ObservableObject
{
    private readonly TweakEngine _engine;
    private readonly IPrivilegeChecker _privileges;

    public TweaksViewModel(TweakEngine engine, IPrivilegeChecker privileges)
    {
        _engine = engine;
        _privileges = privileges;
        foreach (var tweak in TweakCatalog.All)
        {
            var item = new TweakItemViewModel(tweak);
            item.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(TweakItemViewModel.IsSelected)) OnPropertyChanged(nameof(SelectedCountText));
            };
            Items.Add(item);
        }

        foreach (var group in Items.GroupBy(i => i.Tweak.Category).OrderBy(g => g.Key))
            Groups.Add(new TweakGroupViewModel(CategoryTitle(group.Key), group.ToList()));
    }

    public ObservableCollection<TweakItemViewModel> Items { get; } = new();
    public ObservableCollection<TweakGroupViewModel> Groups { get; } = new();
    public string SelectedCountText => $"{Items.Count(i => i.IsSelected)} of {Items.Count} selected";

    private static string CategoryTitle(TweakCategory c) => c switch
    {
        TweakCategory.Privacy => "Privacy & telemetry",
        TweakCategory.Performance => "Performance & visuals",
        TweakCategory.Gaming => "Gaming",
        TweakCategory.Interface => "Interface & behavior",
        TweakCategory.Network => "Network",
        TweakCategory.Services => "Services (applied after restart)",
        _ => "Windows Update",
    };
    public IReadOnlyList<string> Profiles => TweakProfiles.Names;
    public bool ShowAdminWarning => !_privileges.IsAdministrator;
    public bool CanUndo => _engine.LatestRevertableSession() is not null;
    public bool IsNotBusy => !IsBusy;

    [ObservableProperty] private string? _selectedProfile;
    [ObservableProperty] private bool _createRestorePoint = true;
    [ObservableProperty] private string _statusMessage = "Choose a profile or tick individual tweaks, then review the changes before applying.";

    [ObservableProperty, NotifyPropertyChangedFor(nameof(IsNotBusy))]
    private bool _isBusy;

    [ObservableProperty] private string _searchText = "";

    public IReadOnlyList<string> RiskFilters { get; } = new[] { "All risk levels", "Safe", "Moderate", "Advanced" };

    [ObservableProperty] private string _selectedRiskFilter = "All risk levels";

    partial void OnSearchTextChanged(string value) => ApplyFilter();

    partial void OnSelectedRiskFilterChanged(string value) => ApplyFilter();

    private void ApplyFilter()
    {
        foreach (var item in Items)
        {
            var riskOk = SelectedRiskFilter == "All risk levels" || item.RiskText == SelectedRiskFilter;
            item.IsVisible = riskOk && item.Matches(SearchText);
        }
        foreach (var group in Groups) group.Refresh();
    }

    public void ClearSelection()
    {
        SelectedProfile = null;
        foreach (var item in Items) item.IsSelected = false;
        StatusMessage = "Selection cleared.";
    }

    partial void OnSelectedProfileChanged(string? value)
    {
        if (value is null) return;
        var ids = TweakProfiles.GetTweakIds(value);
        foreach (var item in Items) item.IsSelected = ids.Contains(item.Tweak.Id);
        StatusMessage = $"Profile '{value}' selected ({ids.Count} tweaks). You can still adjust the selection.";
    }

    public IReadOnlyList<Tweak> SelectedTweaks() => Items.Where(i => i.IsSelected).Select(i => i.Tweak).ToList();

    /// <summary>Human-readable list of exactly what Apply would change. Nothing is modified.</summary>
    public string BuildPreview()
    {
        var sb = new StringBuilder();
        var selected = SelectedTweaks();
        var advanced = selected.Where(t => t.Risk == RiskLevel.Advanced).Select(t => t.Name).ToList();
        if (advanced.Count > 0)
        {
            sb.AppendLine("WARNING: this selection includes ADVANCED tweaks that can disable features:");
            foreach (var name in advanced) sb.AppendLine("  - " + name);
            sb.AppendLine("Read their descriptions first. Undo is available, but a restart may be needed to take effect.");
            sb.AppendLine();
        }

        foreach (var group in _engine.Plan(selected).GroupBy(p => p.Tweak))
        {
            sb.AppendLine(group.Key.Name + (group.Key.RequiresAdmin && !_privileges.IsAdministrator ? "  [will be SKIPPED: needs administrator]" : ""));
            foreach (var p in group)
            {
                var line = p.Status switch
                {
                    PlanStatus.Pending => $"  {p.Change.Path}: {p.Current?.ToString() ?? "(not set)"}  →  {p.Change.Desired}",
                    PlanStatus.AlreadyApplied => $"  {p.Change.Path}: already {p.Change.Desired}",
                    _ => $"  {p.Change.Path}: not applicable on this system",
                };
                sb.AppendLine(line);
            }
            sb.AppendLine();
        }
        sb.AppendLine(CreateRestorePoint
            ? "A system restore point will be requested first (if System Protection is enabled)."
            : "No restore point will be created.");
        sb.Append("All changes are journaled and can be undone with 'Undo last apply'.");
        return sb.ToString();
    }

    public async Task ApplyAsync()
    {
        if (IsBusy) return;
        IsBusy = true;
        try
        {
            var progress = new Progress<ApplyProgress>(p => StatusMessage = $"Applying… {p.Completed}/{p.Total}: {p.Current}");
            var report = await _engine.ApplyAsync(SelectedTweaks(), new ApplyOptions(CreateRestorePoint), progress);

            int Count(TweakOutcome o) => report.Results.Count(r => r.Outcome == o);
            var summary = $"Applied {Count(TweakOutcome.Applied)}, already applied {Count(TweakOutcome.AlreadyApplied)}, " +
                          $"skipped {Count(TweakOutcome.Skipped)}, failed {Count(TweakOutcome.Failed)}.";
            if (report.RestorePointMessage is not null) summary += " " + report.RestorePointMessage;
            if (Count(TweakOutcome.Applied) > 0) summary += " Some changes take effect after you sign out or restart.";
            StatusMessage = summary;
        }
        finally
        {
            IsBusy = false;
            OnPropertyChanged(nameof(CanUndo));
        }
    }

    public string DescribeLastSession()
    {
        var s = _engine.LatestRevertableSession();
        return s is null
            ? "Nothing to undo."
            : $"Undo the apply session from {s.Timestamp:g} ({s.Entries.Count} tweak(s))? Your previous values will be restored.";
    }

    public async Task UndoLastAsync()
    {
        if (IsBusy) return;
        var session = _engine.LatestRevertableSession();
        if (session is null) return;

        IsBusy = true;
        try
        {
            var report = await _engine.RevertAsync(session.Id);
            StatusMessage = report.Message;
        }
        finally
        {
            IsBusy = false;
            OnPropertyChanged(nameof(CanUndo));
        }
    }
}
