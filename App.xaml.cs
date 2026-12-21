using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using VoidBloat.App.ViewModels;
using VoidBloat.Core.Cleanup;
using VoidBloat.Core.Debloat;
using VoidBloat.Core.Diagnostics;
using VoidBloat.Core.Journal;
using VoidBloat.Core.Logging;
using VoidBloat.Core.Network;
using VoidBloat.Core.Platform;
using VoidBloat.Core.Reg;
using VoidBloat.Core.Startup;
using VoidBloat.Core.Tweaks;

namespace VoidBloat.App;

public partial class App : Application
{
    public static IServiceProvider Services { get; private set; } = null!;
    public static MainWindow? MainWindow { get; private set; }

    public App()
    {
        InitializeComponent();
        Services = ConfigureServices();
    }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        MainWindow = new MainWindow();
        MainWindow.Activate();
    }

    private static IServiceProvider ConfigureServices()
    {
        var services = new ServiceCollection();
        services.AddSingleton<IAppLogger>(new FileAppLogger(Path.Combine(AppPaths.DataDirectory, "logs")));
        services.AddSingleton<IRegistryAccessor, WindowsRegistryAccessor>();
        services.AddSingleton<IPrivilegeChecker, WindowsPrivilegeChecker>();
        services.AddSingleton<IPowerShellRunner, PowerShellRunner>();
        services.AddSingleton<IRestorePointService, RestorePointService>();
        services.AddSingleton(new ChangeJournal(Path.Combine(AppPaths.DataDirectory, "journal")));
        services.AddSingleton<TweakEngine>();
        services.AddSingleton<SystemInfoService>();
        services.AddSingleton<DebloatService>();
        services.AddSingleton<NetworkService>();
        services.AddSingleton<CleanupService>();
        services.AddSingleton<StartupService>();
        services.AddSingleton<DashboardViewModel>();
        services.AddSingleton<TweaksViewModel>();
        services.AddSingleton<DebloatViewModel>();
        services.AddSingleton<StartupViewModel>();
        services.AddSingleton<CleanupViewModel>();
        services.AddSingleton<NetworkViewModel>();
        return services.BuildServiceProvider();
    }
}