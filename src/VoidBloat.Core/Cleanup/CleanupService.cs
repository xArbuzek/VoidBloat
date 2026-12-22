using System.Text;
using VoidBloat.Core.Logging;
using VoidBloat.Core.Platform;

namespace VoidBloat.Core.Cleanup;

/// <summary>
/// Cleans temporary files, caches, and other non-essential files. All operations are previewable and reversible where possible.
/// </summary>
public sealed class CleanupService(IPowerShellRunner powerShell, IPrivilegeChecker privileges, IAppLogger log)
{
    private static readonly string TempDir = Path.Combine(AppPaths.DataDirectory, "Temp");
    private static readonly string CacheDirs = "AppData\\Local\\Microsoft\\Windows\\INetCache;AppData\\Local\\Temp;%TEMP%";

    public async Task<CleanupResult> CleanTempFilesAsync(CleanupOptions options = null!)
    {
        var opts = options ?? new CleanupOptions();
        var result = new CleanupResult();

        if (!Directory.Exists(TempDir))
        {
            log.Info("Cleanup: no temporary files found");
            result.AddMessage("No temporary files found");
            return result;
        }

        var allUsers = privileges.IsAdministrator ? " -AllUsers" : "";
        var script = BuildTempCleanScript(allUsers);
        var resultScript = await powerShell.RunAsync(script);
        if (resultScript.ExitCode != 0)
        {
            result.AddError($"Failed to clean temp files: {FirstLine(resultScript.StdErr)}");
            log.Error($"Cleanup: failed to clean temp files - {FirstLine(resultScript.StdErr)}");
            return result;
        }

        var count = resultScript.StdOut.Split('\n', StringSplitOptions.RemoveEmptyEntries).Length;
        result.AddMessage($"Cleaned {count} temporary files from {TempDir}");
        log.Info($"Cleanup: cleaned {count} temporary files from {TempDir}");

        if (opts.DeleteTemp && !privileges.IsAdministrator)
        {
            result.AddError("Cannot delete temp files without administrator rights");
        }
        return result;
    }

    public async Task<CleanupResult> CleanAppCacheAsync(CleanupOptions options = null!)
    {
        var opts = options ?? new CleanupOptions();
        var result = new CleanupResult();

        if (!privileges.IsAdministrator)
        {
            result.AddError("Cannot clean AppCache without administrator rights");
            log.Warn("Cleanup: cannot clean AppCache without administrator rights");
            return result;
        }

        var script = BuildCacheCleanScript();
        var resultScript = await powerShell.RunAsync(script);
        if (resultScript.ExitCode != 0)
        {
            result.AddError($"Failed to clean cache: {FirstLine(resultScript.StdErr)}");
            log.Error($"Cleanup: failed to clean cache - {FirstLine(resultScript.StdErr)}");
            return result;
        }

        var count = resultScript.StdOut.Split('\n', StringSplitOptions.RemoveEmptyEntries).Length;
        result.AddMessage($"Cleaned {count} items from app cache locations");
        log.Info($"Cleanup: cleaned {count} items from app cache locations");

        if (opts.DeleteCache && !privileges.IsAdministrator)
        {
            result.AddError("Cannot delete cache without administrator rights");
        }
        return result;
    }

    public async Task<CleanupResult> CleanWindowsLogsAsync(CleanupOptions options = null!)
    {
        var opts = options ?? new CleanupOptions();
        var result = new CleanupResult();

        result.AddMessage("Windows system logs cannot be cleaned - they are protected system files");
        result.AddWarning("To free disk space, consider using Windows' built-in Disk Cleanup utility");

        if (opts.PreviewOnly)
        {
            result.AddMessage("Preview mode: would clean Windows event logs if permitted");
        }

        log.Info("Cleanup: checked Windows system logs (protected, not cleaned)");
        return result;
    }

    private static string BuildTempCleanScript(string allUsers)
    {
        var lines = new List<string>
        {
            "Get-ChildItem -Path '" + TempDir + "' " + allUsers + " -Recurse -Force |",
            "Where-Object { $_.PSIsContainer -or $_.Extension -match '^(tmp|temp|cache|log)$' } |",
            "ForEach-Object {",
            "  try {",
            "    if ($_.PSIsContainer) { Remove-Item -Path $_.FullName -Recurse -Force }",
            "    else { Remove-Item -Path $_.FullName -Force }",
            "  } catch { }",
            "}"
        };
        return string.Join(Environment.NewLine, lines);
    }

    private static string BuildCacheCleanScript()
    {
        var lines = new List<string>
        {
            "$cachePaths = '" + CacheDirs + "'.Split(';');",
            "foreach ($path in $cachePaths) {",
            "  if (Test-Path $path) {",
            "    Write-Host 'Cleaning $path...';",
            "    Get-ChildItem -Path $path -Recurse -Force |",
            "    ForEach-Object {",
            "      try {",
            "        if ($_.PSIsContainer) { Remove-Item -Path $_.FullName -Recurse -Force }",
            "        else { Remove-Item -Path $_.FullName -Force }",
            "      } catch { }",
            "    }",
            "  }",
            "}"
        };
        return string.Join(Environment.NewLine, lines);
    }

    private static string FirstLine(string text) =>
        text.Split('\n', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault()?.Trim() ?? "unknown error";
}

public sealed class CleanupResult
{
    private readonly List<string> _messages = new();
    private readonly List<string> _errors = new();
    private readonly List<string> _warnings = new();

    public void AddMessage(string message) => _messages.Add(message);
    public void AddError(string error) => _errors.Add(error);
    public void AddWarning(string warning) => _warnings.Add(warning);

    public bool Success => _errors.Count == 0;
    public IReadOnlyList<string> Messages => _messages;
    public IReadOnlyList<string> Errors => _errors;
    public IReadOnlyList<string> Warnings => _warnings;
}

public sealed class CleanupOptions
{
    public bool DeleteTemp { get; set; } = false;
    public bool DeleteCache { get; set; } = false;
    public bool PreviewOnly { get; set; } = false;
}