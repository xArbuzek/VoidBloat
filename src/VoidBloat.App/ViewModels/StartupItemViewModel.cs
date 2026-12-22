using CommunityToolkit.Mvvm.ComponentModel;
using VoidBloat.Core.Platform;
using VoidBloat.Core.Startup;

namespace VoidBloat.App.ViewModels;

public sealed partial class StartupItemViewModel : ObservableObject
{
    private readonly StartupService _service;
    private readonly IPrivilegeChecker _privileges;
    private readonly Action<string> _report;
    private bool _suppress;

    public StartupItemViewModel(StartupItem item, StartupService service, IPrivilegeChecker privileges, Action<string> report)
    {
        Item = item;
        _service = service;
        _privileges = privileges;
        _report = report;
        _isEnabled = item.IsEnabled;
    }

    public StartupItem Item { get; }

    [ObservableProperty] private bool _isEnabled;
    [ObservableProperty] private bool _isVisible = true;

    public string Name => Item.Name;
    public string Command => Item.Command;
    public string Publisher => Item.Publisher;
    public string Location => Item.Location;
    public bool RequiresAdmin => Item.RequiresAdmin;

    public bool Matches(string query) =>
        string.IsNullOrWhiteSpace(query)
        || Name.Contains(query, StringComparison.OrdinalIgnoreCase)
        || Publisher.Contains(query, StringComparison.OrdinalIgnoreCase)
        || Command.Contains(query, StringComparison.OrdinalIgnoreCase);

    partial void OnIsEnabledChanged(bool value)
    {
        if (_suppress) return;

        if (Item.RequiresAdmin && !_privileges.IsAdministrator)
        {
            Revert(value);
            _report($"'{Name}' is an all-users startup entry. Restart VoidBloat as administrator to change it.");
            return;
        }

        try
        {
            _service.SetEnabled(Item, value);
            _report($"'{Name}' will {(value ? "now" : "no longer")} start with Windows.");
        }
        catch (Exception ex)
        {
            Revert(value);
            _report($"Could not change '{Name}': {ex.Message}");
        }
    }

    private void Revert(bool attempted)
    {
        _suppress = true;
        IsEnabled = !attempted;
        _suppress = false;
    }
}
