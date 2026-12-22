using System.Diagnostics;
using System.Text;

namespace VoidBloat.Core.Platform;

public sealed record ProcessResult(int ExitCode, string StdOut, string StdErr);

public interface IPowerShellRunner
{
    Task<ProcessResult> RunAsync(string script, CancellationToken ct = default);
}

/// <summary>
/// Runs a script in Windows PowerShell 5.1 (present on every Windows 10/11 install).
/// The script is passed as -EncodedCommand so no quoting or injection issues can occur.
/// </summary>
public sealed class PowerShellRunner : IPowerShellRunner
{
    public async Task<ProcessResult> RunAsync(string script, CancellationToken ct = default)
    {
        var full = "try { [Console]::OutputEncoding = [System.Text.Encoding]::UTF8 } catch { }; " + script;
        var encoded = Convert.ToBase64String(Encoding.Unicode.GetBytes(full));
        var psi = new ProcessStartInfo("powershell.exe",
            $"-NoLogo -NoProfile -NonInteractive -ExecutionPolicy Bypass -EncodedCommand {encoded}")
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
        };

        using var process = Process.Start(psi) ?? throw new InvalidOperationException("Failed to start powershell.exe.");
        var stdout = process.StandardOutput.ReadToEndAsync(ct);
        var stderr = process.StandardError.ReadToEndAsync(ct);
        await process.WaitForExitAsync(ct).ConfigureAwait(false);
        return new ProcessResult(process.ExitCode, await stdout.ConfigureAwait(false), await stderr.ConfigureAwait(false));
    }
}
