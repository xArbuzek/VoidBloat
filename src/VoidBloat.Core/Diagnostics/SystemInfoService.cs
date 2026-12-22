using System.Management;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using VoidBloat.Core.Reg;

namespace VoidBloat.Core.Diagnostics;

public sealed record SystemSummary(string OsName, string OsVersion, string Architecture, string Cpu, string Gpu, long TotalRamBytes, string MachineName);

public sealed record LiveMetrics(
    double CpuPercent, double RamPercent, long RamUsedBytes, long RamTotalBytes,
    double DiskPercent, long DiskFreeBytes, long DiskTotalBytes, string DriveName);

public static class ByteSize
{
    public static string Format(long bytes) => bytes >= 1L << 30
        ? $"{bytes / (double)(1L << 30):0.0} GB"
        : $"{bytes / (double)(1L << 20):0} MB";
}

/// <summary>Reads static system information and samples live CPU/RAM/disk usage using plain Win32 APIs (no background threads).</summary>
public sealed class SystemInfoService(IRegistryAccessor registry)
{
    private ulong _prevIdle, _prevTotal;

    public SystemSummary GetSummary()
    {
        const string nt = @"SOFTWARE\Microsoft\Windows NT\CurrentVersion";
        var product = registry.GetValue(RegHive.LocalMachine, nt, "ProductName")?.Data ?? "Windows";
        var display = registry.GetValue(RegHive.LocalMachine, nt, "DisplayVersion")?.Data
                      ?? registry.GetValue(RegHive.LocalMachine, nt, "ReleaseId")?.Data ?? "";
        var build = registry.GetValue(RegHive.LocalMachine, nt, "CurrentBuild")?.Data ?? "0";
        var ubr = registry.GetValue(RegHive.LocalMachine, nt, "UBR")?.Data ?? "0";

        // Windows 11 still reports "Windows 10 ..." in ProductName; build 22000+ is Windows 11.
        if (int.TryParse(build, out var b) && b >= 22000) product = product.Replace("Windows 10", "Windows 11");

        var cpu = registry.GetValue(RegHive.LocalMachine, @"HARDWARE\DESCRIPTION\System\CentralProcessor\0", "ProcessorNameString")?.Data?.Trim()
                  ?? "Unknown CPU";

        return new SystemSummary(product, $"{display} (build {build}.{ubr})".Trim(),
            RuntimeInformation.OSArchitecture.ToString(), cpu, ReadGpuNames(), ReadTotalRam(), Environment.MachineName);
    }

    public LiveMetrics Sample()
    {
        var mem = new MemoryStatusEx();
        GlobalMemoryStatusEx(mem);
        var used = (long)(mem.ullTotalPhys - mem.ullAvailPhys);

        var root = Path.GetPathRoot(Environment.SystemDirectory) ?? "C:\\";
        var drive = new DriveInfo(root);
        var diskUsed = drive.TotalSize - drive.AvailableFreeSpace;

        return new LiveMetrics(SampleCpu(), mem.dwMemoryLoad, used, (long)mem.ullTotalPhys,
            drive.TotalSize == 0 ? 0 : diskUsed * 100.0 / drive.TotalSize, drive.AvailableFreeSpace, drive.TotalSize, drive.Name);
    }

    private double SampleCpu()
    {
        if (!GetSystemTimes(out var idle, out var kernel, out var user)) return 0;
        var idleT = ToUlong(idle);
        var total = ToUlong(kernel) + ToUlong(user); // kernel time already includes idle time
        var dIdle = idleT - _prevIdle;
        var dTotal = total - _prevTotal;
        var first = _prevTotal == 0;
        _prevIdle = idleT;
        _prevTotal = total;
        return first || dTotal == 0 ? 0 : Math.Clamp((dTotal - dIdle) * 100.0 / dTotal, 0, 100);
    }

    private static long ReadTotalRam()
    {
        var mem = new MemoryStatusEx();
        return GlobalMemoryStatusEx(mem) ? (long)mem.ullTotalPhys : 0;
    }

    private static string ReadGpuNames()
    {
        try
        {
            using var searcher = new ManagementObjectSearcher("SELECT Name FROM Win32_VideoController");
            var names = searcher.Get().Cast<ManagementBaseObject>()
                .Select(o => o["Name"]?.ToString()).Where(n => !string.IsNullOrWhiteSpace(n)).ToArray();
            return names.Length > 0 ? string.Join(", ", names) : "Unknown GPU";
        }
        catch
        {
            return "Unknown GPU";
        }
    }

    private static ulong ToUlong(FILETIME ft) => ((ulong)(uint)ft.dwHighDateTime << 32) | (uint)ft.dwLowDateTime;

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GetSystemTimes(out FILETIME idle, out FILETIME kernel, out FILETIME user);

    [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    private static extern bool GlobalMemoryStatusEx([In, Out] MemoryStatusEx buffer);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
    private sealed class MemoryStatusEx
    {
        public uint dwLength = (uint)Marshal.SizeOf<MemoryStatusEx>();
        public uint dwMemoryLoad;
        public ulong ullTotalPhys, ullAvailPhys, ullTotalPageFile, ullAvailPageFile, ullTotalVirtual, ullAvailVirtual, ullAvailExtendedVirtual;
    }
}
