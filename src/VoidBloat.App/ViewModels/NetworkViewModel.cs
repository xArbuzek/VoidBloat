using CommunityToolkit.Mvvm.ComponentModel;
using VoidBloat.Core.Network;
using VoidBloat.Core.Platform;

namespace VoidBloat.App.ViewModels;

public sealed partial class NetworkViewModel(NetworkService service, IPrivilegeChecker privileges) : ObservableObject
{
    [ObservableProperty] private bool _isBusy;
    [ObservableProperty] private string _statusMessage = "Ready";
    [ObservableProperty] private string _diagnosticOutput = "";
    public bool ShowAdminWarning => !privileges.IsAdministrator;

    public async Task FlushDnsAsync() => await RunNetworkTask(service.FlushDnsAsync);
    public async Task ResetNetworkAsync() => await RunNetworkTask(service.ResetNetworkAsync);
    public void RefreshDiagnostics()
    {
        var diag = service.GetDiagnostics();
        DiagnosticOutput = diag.Output;
    }

    private async Task RunNetworkTask(Func<Task<NetworkResult>> networkFunc)
    {
        if (IsBusy) return;
        IsBusy = true;
        StatusMessage = "Processing...";
        try
        {
            var result = await networkFunc();
            StatusMessage = result.Success ? result.Message : $"Error: {result.Error}";
            RefreshDiagnostics();
        }
        finally
        {
            IsBusy = false;
        }
    }
}