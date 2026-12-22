using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using VoidBloat.Core.Platform;
using VoidBloat.Core.Startup;

namespace VoidBloat.App.ViewModels;

public sealed partial class StartupViewModel(StartupService service, IPrivilegeChecker privileges) : ObservableObject
{
    public ObservableCollection<StartupItemViewModel> Items { get; } = new();
    public bool ShowAdminWarning => !privileges.IsAdministrator;

    [ObservableProperty] private string _searchText = "";
    [ObservableProperty] private string _statusMessage = "Loading startup programs…";
    [ObservableProperty] private bool _isBusy;

    partial void OnSearchTextChanged(string value)
    {
        foreach (var item in Items) item.IsVisible = item.Matches(value);
    }

    public async Task RefreshAsync()
    {
        if (IsBusy) return;
        IsBusy = true;
        try
        {
            var list = await Task.Run(service.GetItems);
            Items.Clear();
            foreach (var item in list)
                Items.Add(new StartupItemViewModel(item, service, privileges, message => StatusMessage = message));
            OnSearchTextChanged(SearchText);
            StatusMessage = $"{Items.Count} startup program(s) found. Use the switches to enable or disable them.";
        }
        catch (Exception ex)
        {
            StatusMessage = "Could not load startup programs: " + ex.Message;
        }
        finally
        {
            IsBusy = false;
        }
    }
}
