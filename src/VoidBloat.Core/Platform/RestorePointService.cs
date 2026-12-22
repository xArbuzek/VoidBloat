namespace VoidBloat.Core.Platform;

public sealed record OperationOutcome(bool Success, string Message);

public interface IRestorePointService
{
    Task<OperationOutcome> CreateAsync(string description, CancellationToken ct = default);
}

/// <summary>
/// Creates a System Restore point with Checkpoint-Computer. Requires administrator rights and enabled System Protection.
/// Note: by default Windows creates at most one restore point per 24 hours and may skip additional requests.
/// </summary>
public sealed class RestorePointService(IPowerShellRunner powerShell) : IRestorePointService
{
    public async Task<OperationOutcome> CreateAsync(string description, CancellationToken ct = default)
    {
        var safe = description.Replace("'", "''");
        var script = $"Checkpoint-Computer -Description '{safe}' -RestorePointType 'MODIFY_SETTINGS' -ErrorAction Stop";
        try
        {
            var result = await powerShell.RunAsync(script, ct).ConfigureAwait(false);
            if (result.ExitCode == 0)
                return new OperationOutcome(true, "Restore point requested (Windows may skip it if one was created in the last 24 hours).");

            var firstLine = result.StdErr.Split('\n', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault()?.Trim() ?? "unknown error";
            return new OperationOutcome(false, $"Could not create a restore point: {firstLine}. System Protection may be turned off.");
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return new OperationOutcome(false, $"Could not create a restore point: {ex.Message}");
        }
    }
}
