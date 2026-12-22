using System.Diagnostics;
using VoidBloat.Core.Logging;
using VoidBloat.Core.Reg;

namespace VoidBloat.Core.Startup;

/// <summary>
/// Lists startup programs from the Run keys and Startup folders and enables/disables them using the same
/// non-destructive "StartupApproved" markers that Task Manager uses. Nothing is deleted, so toggling is fully reversible.
/// </summary>
public sealed class StartupService(IRegistryAccessor registry, IAppLogger log, bool includeFolders = true)
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string Run32Key = @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Run";
    private const string Approved = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved";

    private sealed record RegistryLocation(StartupSource Source, RegHive Hive, string RunKey, string ApprovedKey, string Label);

    private static readonly RegistryLocation[] RegistryLocations =
    {
        new(StartupSource.RegistryCurrentUser, RegHive.CurrentUser, RunKey, Approved + @"\Run", "Registry (current user)"),
        new(StartupSource.RegistryMachine, RegHive.LocalMachine, RunKey, Approved + @"\Run", "Registry (all users)"),
        new(StartupSource.RegistryMachine32, RegHive.LocalMachine, Run32Key, Approved + @"\Run32", "Registry (all users, 32-bit)"),
    };

    private const string EnabledMarker = "020000000000000000000000";

    public IReadOnlyList<StartupItem> GetItems()
    {
        var items = new List<StartupItem>();

        foreach (var loc in RegistryLocations)
        {
            foreach (var name in registry.GetValueNames(loc.Hive, loc.RunKey))
            {
                var command = registry.GetValue(loc.Hive, loc.RunKey, name)?.Data ?? "";
                var path = CommandLine.ExtractExecutable(command) ?? "";
                items.Add(new StartupItem(name, command, loc.Source, loc.Label, path, PublisherOf(path),
                    IsApproved(loc.Hive, loc.ApprovedKey, name)));
            }
        }

        if (includeFolders)
        {
            AddFolderItems(items, Environment.GetFolderPath(Environment.SpecialFolder.Startup), StartupSource.FolderUser, "Startup folder (current user)");
            AddFolderItems(items, Environment.GetFolderPath(Environment.SpecialFolder.CommonStartup), StartupSource.FolderCommon, "Startup folder (all users)");
        }

        return items.OrderBy(i => i.Name, StringComparer.OrdinalIgnoreCase).ToList();
    }

    public void SetEnabled(StartupItem item, bool enabled)
    {
        var (hive, key) = ApprovedTarget(item.Source);
        var marker = enabled
            ? EnabledMarker
            : "03000000" + Convert.ToHexString(BitConverter.GetBytes(DateTime.UtcNow.ToFileTimeUtc()));

        registry.SetValue(hive, key, item.Name, new RegValue(RegType.Binary, marker));
        log.Info($"Startup item '{item.Name}' ({item.Location}) {(enabled ? "enabled" : "disabled")}.");
    }

    private static (RegHive Hive, string Key) ApprovedTarget(StartupSource source) => source switch
    {
        StartupSource.RegistryCurrentUser => (RegHive.CurrentUser, Approved + @"\Run"),
        StartupSource.RegistryMachine => (RegHive.LocalMachine, Approved + @"\Run"),
        StartupSource.RegistryMachine32 => (RegHive.LocalMachine, Approved + @"\Run32"),
        StartupSource.FolderUser => (RegHive.CurrentUser, Approved + @"\StartupFolder"),
        _ => (RegHive.LocalMachine, Approved + @"\StartupFolder"),
    };

    /// <summary>No marker means enabled. An odd first byte (0x03) means disabled; 0x02/0x06 mean enabled.</summary>
    private bool IsApproved(RegHive hive, string approvedKey, string name)
    {
        if (registry.GetValue(hive, approvedKey, name) is not { } value || value.Type != RegType.Binary || value.Data.Length < 2)
            return true;
        return (Convert.ToByte(value.Data[..2], 16) & 1) == 0;
    }

    private void AddFolderItems(List<StartupItem> items, string folder, StartupSource source, string label)
    {
        if (string.IsNullOrEmpty(folder) || !Directory.Exists(folder)) return;
        var (hive, key) = ApprovedTarget(source);

        foreach (var file in Directory.EnumerateFiles(folder))
        {
            var fileName = Path.GetFileName(file);
            if (fileName.Equals("desktop.ini", StringComparison.OrdinalIgnoreCase)) continue;

            var target = file.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase) ? ResolveShortcut(file) ?? file : file;
            items.Add(new StartupItem(fileName, target, source, label, target, PublisherOf(target), IsApproved(hive, key, fileName)));
        }
    }

    private static string PublisherOf(string path)
    {
        try
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) return "Unknown publisher";
            var company = FileVersionInfo.GetVersionInfo(path).CompanyName;
            return string.IsNullOrWhiteSpace(company) ? "Unknown publisher" : company.Trim();
        }
        catch
        {
            return "Unknown publisher";
        }
    }

    private static string? ResolveShortcut(string lnkPath)
    {
        try
        {
            var type = Type.GetTypeFromProgID("WScript.Shell");
            if (type is null) return null;
            dynamic shell = Activator.CreateInstance(type)!;
            dynamic shortcut = shell.CreateShortcut(lnkPath);
            string target = shortcut.TargetPath;
            return string.IsNullOrWhiteSpace(target) ? null : target;
        }
        catch
        {
            return null;
        }
    }
}
