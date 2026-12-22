using System.Text.Json;
using System.Text.RegularExpressions;
using VoidBloat.Core.Logging;
using VoidBloat.Core.Platform;
using VoidBloat.Core.Tweaks;

namespace VoidBloat.Core.Debloat;

/// <summary>
/// Finds and removes catalogue apps through the official Appx cmdlets.
/// Safety: only catalogue apps are listed, protected packages are refused, framework and non-removable packages are filtered out,
/// and package names are validated before they are placed in a PowerShell script.
/// Note: unlike registry tweaks, app removal is not reversible by VoidBloat (apps are reinstalled from the Microsoft Store).
/// </summary>
public sealed class DebloatService(IPowerShellRunner powerShell, IPrivilegeChecker privileges, IAppLogger log)
{
    private static readonly Regex SafeName = new(@"^[A-Za-z0-9][A-Za-z0-9._\-]*$", RegexOptions.Compiled);

    public async Task<IReadOnlyList<InstalledApp>> ScanAsync(CancellationToken ct = default)
    {
        var allUsers = privileges.IsAdministrator ? " -AllUsers" : "";
        var script = $"$p = @(Get-AppxPackage{allUsers} | Where-Object {{ -not $_.NonRemovable -and -not $_.IsFramework }} | Select-Object Name,PackageFullName); " +
                     "ConvertTo-Json -InputObject $p -Compress";

        var result = await powerShell.RunAsync(script, ct).ConfigureAwait(false);
        if (result.ExitCode != 0)
            throw new InvalidOperationException("Could not list installed apps: " + FirstLine(result.StdErr));
        if (string.IsNullOrWhiteSpace(result.StdOut)) return Array.Empty<InstalledApp>();

        using var doc = JsonDocument.Parse(result.StdOut);
        var elements = doc.RootElement.ValueKind == JsonValueKind.Array
            ? doc.RootElement.EnumerateArray().ToList()
            : new List<JsonElement> { doc.RootElement };

        var found = new Dictionary<string, InstalledApp>(StringComparer.OrdinalIgnoreCase);
        foreach (var el in elements)
        {
            var name = el.GetProperty("Name").GetString();
            var full = el.GetProperty("PackageFullName").GetString();
            if (name is null || full is null || found.ContainsKey(name)) continue;

            var definition = DebloatCatalog.Find(name);
            if (definition is not null) found[name] = new InstalledApp(definition, name, full);
        }

        log.Info($"Debloat scan found {found.Count} removable catalogue app(s).");
        return found.Values.OrderBy(a => a.Definition.Category).ThenBy(a => a.Definition.DisplayName).ToList();
    }

    public async Task<IReadOnlyList<RemovalResult>> RemoveAsync(
        IReadOnlyList<InstalledApp> apps, IProgress<ApplyProgress>? progress = null, CancellationToken ct = default)
    {
        var results = new List<RemovalResult>();
        for (var i = 0; i < apps.Count; i++)
        {
            if (ct.IsCancellationRequested) break;
            var app = apps[i];
            progress?.Report(new ApplyProgress(i, apps.Count, app.Definition.DisplayName));
            results.Add(await RemoveOneAsync(app, ct).ConfigureAwait(false));
        }
        progress?.Report(new ApplyProgress(results.Count, apps.Count, "Done"));
        return results;
    }

    private async Task<RemovalResult> RemoveOneAsync(InstalledApp app, CancellationToken ct)
    {
        var name = app.PackageName;
        if (!SafeName.IsMatch(name) || DebloatCatalog.IsProtected(name))
        {
            log.Warn($"Refused to remove '{name}': protected or invalid package name.");
            return new RemovalResult(name, RemovalOutcome.Skipped, "Protected or invalid package name.");
        }

        var script = privileges.IsAdministrator
            ? $"$ErrorActionPreference = 'Stop'; Get-AppxPackage -AllUsers -Name '{name}' | Remove-AppxPackage -AllUsers; " +
              $"Get-AppxProvisionedPackage -Online | Where-Object {{ $_.DisplayName -eq '{name}' }} | Remove-AppxProvisionedPackage -Online | Out-Null"
            : $"$ErrorActionPreference = 'Stop'; Get-AppxPackage -Name '{name}' | Remove-AppxPackage";

        try
        {
            var result = await powerShell.RunAsync(script, ct).ConfigureAwait(false);
            if (result.ExitCode == 0)
            {
                log.Info($"Removed app '{name}' ({app.Definition.DisplayName}).");
                return new RemovalResult(name, RemovalOutcome.Removed, "Removed.");
            }

            var message = FirstLine(result.StdErr);
            log.Error($"Failed to remove '{name}': {message}");
            return new RemovalResult(name, RemovalOutcome.Failed, message);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            log.Error($"Failed to remove '{name}'.", ex);
            return new RemovalResult(name, RemovalOutcome.Failed, ex.Message);
        }
    }

    private static string FirstLine(string text) =>
        text.Split('\n', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault()?.Trim() ?? "unknown error";
}
