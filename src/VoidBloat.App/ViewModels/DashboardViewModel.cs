using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.UI.Dispatching;
using VoidBloat.Core.Diagnostics;
using VoidBloat.Core.Platform;

namespace VoidBloat.App.ViewModels;

public sealed partial class DashboardViewModel(SystemInfoService info, IPrivilegeChecker privileges) : ObservableObject
{
    private DispatcherQueueTimer? _timer;
    private bool _loaded;

    [ObservableProperty] private string _osName = "Loading…";
    [ObservableProperty] private string _osVersion = "";
    [ObservableProperty] private string _cpuName = "";
    [ObservableProperty] private string _gpuName = "";
    [ObservableProperty] private string _machine = "";
    [ObservableProperty] private string _ramTotalText = "";
    [ObservableProperty] private double _cpuPercent;
    [ObservableProperty] private double _ramPercent;
    [ObservableProperty] private double _diskPercent;
    [ObservableProperty] private string _cpuText = "";
    [ObservableProperty] private string _ramText = "";
    [ObservableProperty] private string _diskText = "";

    public string AdminStatus => privileges.IsAdministrator
        ? "Running as administrator – all optimizations are available."
        : "Running without administrator rights – machine-wide tweaks will be skipped.";

    public async Task StartAsync(DispatcherQueue dispatcher)
    {
        if (!_loaded)
        {
            _loaded = true;
            var summary = await Task.Run(info.GetSummary);
            OsName = summary.OsName;
            OsVersion = $"{summary.OsVersion} • {summary.Architecture}";
            CpuName = summary.Cpu;
            GpuName = summary.Gpu;
            Machine = summary.MachineName;
            RamTotalText = ByteSize.Format(summary.TotalRamBytes);
        }

        Refresh();
        _timer ??= CreateTimer(dispatcher);
        _timer.Start();
    }

    public void Stop() => _timer?.Stop();

    private DispatcherQueueTimer CreateTimer(DispatcherQueue dispatcher)
    {
        var timer = dispatcher.CreateTimer();
        timer.Interval = TimeSpan.FromSeconds(2);
        timer.Tick += (_, _) => Refresh();
        return timer;
    }

    private void Refresh()
    {
        var m = info.Sample();
        CpuPercent = m.CpuPercent;
        RamPercent = m.RamPercent;
        DiskPercent = m.DiskPercent;
        CpuText = $"{m.CpuPercent:0}%";
        RamText = $"{ByteSize.Format(m.RamUsedBytes)} / {ByteSize.Format(m.RamTotalBytes)} ({m.RamPercent:0}%)";
        DiskText = $"{m.DriveName} {ByteSize.Format(m.DiskFreeBytes)} free of {ByteSize.Format(m.DiskTotalBytes)}";
    }
}
