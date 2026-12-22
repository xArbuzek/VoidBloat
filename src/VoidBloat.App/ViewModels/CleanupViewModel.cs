using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using VoidBloat.Core.Cleanup;
using VoidBloat.Core.Platform;

namespace VoidBloat.App.ViewModels;

public sealed partial class CleanupViewModel(CleanupService service, IPrivilegeChecker privileges) : ObservableObject
{
    [ObservableProperty] private bool _isBusy;
    [ObservableProperty] private string _statusMessage = "Ready";
    public bool ShowAdminWarning => !privileges.IsAdministrator;

    public async Task CleanTempAsync() => await RunCleanup(service.CleanTempFilesAsync);
    public async Task CleanCacheAsync() => await RunCleanup(service.CleanAppCacheAsync);
    public async Task CleanLogsAsync() => await RunCleanup(service.CleanWindowsLogsAsync);

    private async Task RunCleanup(Func<CleanupOptions, Task<CleanupResult>> cleanupFunc)
    {
        if (IsBusy) return;
        IsBusy = true;
        StatusMessage = "Cleaning...";
        try
        {
            var result = await cleanupFunc(new CleanupOptions { DeleteTemp = true, DeleteCache = true });
            var messages = string.Join(Environment.NewLine, result.Messages);
            if (result.Warnings.Any()) messages += Environment.NewLine + "Warnings: " + string.Join(", ", result.Warnings);
            if (result.Errors.Any()) messages += Environment.NewLine + "Errors: " + string.Join(", ", result.Errors);
            StatusMessage = messages;
        }
        finally
        {
            IsBusy = false;
        }
    }
}