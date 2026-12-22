using VoidBloat.Core.Journal;
using VoidBloat.Core.Logging;
using VoidBloat.Core.Platform;
using VoidBloat.Core.Reg;

namespace VoidBloat.Core.Tweaks;

public enum PlanStatus { Pending, AlreadyApplied, NotApplicable }

public sealed record PlannedChange(Tweak Tweak, RegistryChange Change, RegValue? Current, PlanStatus Status);

public enum TweakOutcome { Applied, AlreadyApplied, Skipped, Failed }

public sealed record TweakResult(string TweakId, TweakOutcome Outcome, string Message);

public sealed record ApplyOptions(bool CreateRestorePoint = true, bool AbortIfRestorePointFails = false);

public sealed record ApplyProgress(int Completed, int Total, string Current);

public sealed record ApplyReport(Guid? SessionId, IReadOnlyList<TweakResult> Results, string? RestorePointMessage, bool Aborted);

public sealed record RevertReport(int Restored, int Failed, string Message);

/// <summary>
/// Plans, applies and reverts tweaks. Guarantees:
/// 1) the previous value of every touched registry value is journaled to disk BEFORE it is changed;
/// 2) if a tweak fails half-way, its own changes are rolled back;
/// 3) nothing is changed that the user has not been able to preview via <see cref="Plan"/>.
/// </summary>
public sealed class TweakEngine(
    IRegistryAccessor registry,
    ChangeJournal journal,
    IRestorePointService restorePoints,
    IPrivilegeChecker privileges,
    IAppLogger log)
{
    /// <summary>Computes what would change, without changing anything.</summary>
    public IReadOnlyList<PlannedChange> Plan(IEnumerable<Tweak> tweaks)
    {
        var plan = new List<PlannedChange>();
        foreach (var tweak in tweaks)
        {
            foreach (var change in tweak.Changes)
            {
                if (change.RequireExistingKey && !registry.KeyExists(change.Hive, change.SubKey))
                {
                    plan.Add(new PlannedChange(tweak, change, null, PlanStatus.NotApplicable));
                    continue;
                }

                var current = registry.GetValue(change.Hive, change.SubKey, change.Name);
                var status = current is { } v && v == change.Desired ? PlanStatus.AlreadyApplied : PlanStatus.Pending;
                plan.Add(new PlannedChange(tweak, change, current, status));
            }
        }
        return plan;
    }

    public async Task<ApplyReport> ApplyAsync(
        IReadOnlyList<Tweak> tweaks, ApplyOptions options,
        IProgress<ApplyProgress>? progress = null, CancellationToken ct = default)
    {
        var plan = Plan(tweaks).ToLookup(p => p.Tweak.Id);
        var willChange = tweaks.Any(t => plan[t.Id].Any(p => p.Status == PlanStatus.Pending)
                                         && (!t.RequiresAdmin || privileges.IsAdministrator));

        string? restoreMessage = null;
        if (willChange && options.CreateRestorePoint)
        {
            if (privileges.IsAdministrator)
            {
                var outcome = await restorePoints.CreateAsync("VoidBloat: before applying tweaks", ct).ConfigureAwait(false);
                restoreMessage = outcome.Message;
                log.Info("Restore point: " + outcome.Message);
                if (!outcome.Success && options.AbortIfRestorePointFails)
                    return new ApplyReport(null, Array.Empty<TweakResult>(), restoreMessage, Aborted: true);
            }
            else
            {
                restoreMessage = "Restore point skipped: administrator rights are required.";
                log.Warn(restoreMessage);
                if (options.AbortIfRestorePointFails)
                    return new ApplyReport(null, Array.Empty<TweakResult>(), restoreMessage, Aborted: true);
            }
        }

        var session = new ApplySession();
        var results = new List<TweakResult>();
        var done = 0;
        log.Info($"Apply session {session.Id:N} started with {tweaks.Count} tweak(s).");

        foreach (var tweak in tweaks)
        {
            if (ct.IsCancellationRequested)
            {
                log.Warn("Apply cancelled by user; remaining tweaks were not applied.");
                break;
            }

            progress?.Report(new ApplyProgress(done, tweaks.Count, tweak.Name));
            var planned = plan[tweak.Id].ToList();
            results.Add(await Task.Run(() => ApplyOne(tweak, planned, session), CancellationToken.None).ConfigureAwait(false));
            done++;
        }

        progress?.Report(new ApplyProgress(done, tweaks.Count, "Done"));
        log.Info($"Apply session {session.Id:N} finished.");
        return new ApplyReport(session.Entries.Count > 0 ? session.Id : null, results, restoreMessage, Aborted: false);
    }

    private TweakResult ApplyOne(Tweak tweak, List<PlannedChange> planned, ApplySession session)
    {
        var pending = planned.Where(p => p.Status == PlanStatus.Pending).ToList();
        if (pending.Count == 0)
        {
            return planned.All(p => p.Status == PlanStatus.AlreadyApplied)
                ? new TweakResult(tweak.Id, TweakOutcome.AlreadyApplied, "Already applied.")
                : new TweakResult(tweak.Id, TweakOutcome.Skipped, "Not applicable on this system.");
        }

        if (tweak.RequiresAdmin && !privileges.IsAdministrator)
        {
            log.Warn($"Skipped '{tweak.Id}': requires administrator rights.");
            return new TweakResult(tweak.Id, TweakOutcome.Skipped, "Requires administrator rights.");
        }

        // Journal first, change second: even a crash mid-apply leaves enough information to undo.
        var entry = new JournalEntry(tweak.Id, pending.Select(p => Capture(p.Change)).ToList());
        session.Entries.Add(entry);
        journal.Save(session);

        try
        {
            foreach (var p in pending)
            {
                registry.SetValue(p.Change.Hive, p.Change.SubKey, p.Change.Name, p.Change.Desired);
                log.Info($"Set {p.Change.Path} = {p.Change.Desired} (was {p.Current?.ToString() ?? "not set"}) [{tweak.Id}]");
            }
            return new TweakResult(tweak.Id, TweakOutcome.Applied, "Applied.");
        }
        catch (Exception ex)
        {
            log.Error($"Failed to apply '{tweak.Id}'. Rolling back its changes.", ex);
            RestoreAll(entry.Snapshots);
            session.Entries.Remove(entry);
            journal.Save(session);
            return new TweakResult(tweak.Id, TweakOutcome.Failed, ex.Message);
        }
    }

    /// <summary>The newest apply session that has not been reverted yet (only this one is safe to undo).</summary>
    public ApplySession? LatestRevertableSession() =>
        journal.List().FirstOrDefault(s => !s.Reverted && s.Entries.Count > 0);

    public Task<RevertReport> RevertAsync(Guid sessionId) => Task.Run(() =>
    {
        var session = journal.Load(sessionId);
        if (session is null) return new RevertReport(0, 0, "Session not found.");
        if (session.Reverted) return new RevertReport(0, 0, "Session was already reverted.");

        var restored = 0;
        var failed = 0;
        foreach (var entry in Enumerable.Reverse(session.Entries))
        {
            foreach (var snapshot in Enumerable.Reverse(entry.Snapshots))
            {
                if (TryRestore(snapshot)) restored++; else failed++;
            }
        }

        session.Reverted = failed == 0;
        journal.Save(session);
        log.Info($"Revert of session {sessionId:N}: {restored} restored, {failed} failed.");
        return new RevertReport(restored, failed,
            failed == 0 ? $"Reverted {restored} setting(s)." : $"Reverted {restored} setting(s); {failed} could not be restored (see log).");
    });

    private RegistrySnapshot Capture(RegistryChange change)
    {
        var current = registry.GetValue(change.Hive, change.SubKey, change.Name);
        return new RegistrySnapshot(change.Hive, change.SubKey, change.Name,
            current.HasValue, current?.Type, current?.Data);
    }

    private void RestoreAll(IEnumerable<RegistrySnapshot> snapshots)
    {
        foreach (var s in snapshots.Reverse()) TryRestore(s);
    }

    private bool TryRestore(RegistrySnapshot s)
    {
        try
        {
            if (s.Existed && s.PreviousType is { } type && s.PreviousData is not null)
                registry.SetValue(s.Hive, s.SubKey, s.Name, new RegValue(type, s.PreviousData));
            else
                registry.DeleteValue(s.Hive, s.SubKey, s.Name);
            return true;
        }
        catch (Exception ex)
        {
            log.Error($"Could not restore {s.Hive}\\{s.SubKey}\\{s.Name}.", ex);
            return false;
        }
    }
}
