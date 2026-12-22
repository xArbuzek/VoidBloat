using System.ComponentModel;
using System.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using VoidBloat.Core.Logging;

namespace VoidBloat.App.Services;

public static class ElevationHelper
{
    /// <summary>Relaunches the app through UAC. If the user declines the prompt, nothing happens.</summary>
    public static void RestartAsAdministrator()
    {
        var exe = Environment.ProcessPath;
        if (exe is null) return;

        try
        {
            Process.Start(new ProcessStartInfo(exe) { UseShellExecute = true, Verb = "runas" });
            Application.Current.Exit();
        }
        catch (Win32Exception)
        {
            App.Services.GetRequiredService<IAppLogger>().Warn("User declined the UAC elevation prompt.");
        }
    }
}
