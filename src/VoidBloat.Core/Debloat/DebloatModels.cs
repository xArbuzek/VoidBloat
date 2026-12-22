using VoidBloat.Core.Tweaks;

namespace VoidBloat.Core.Debloat;

/// <summary>A known, safe-to-remove app. Only apps listed in <see cref="DebloatCatalog"/> are ever offered.</summary>
public sealed record DebloatApp(
    string DisplayName, string PackagePattern, string Category, RiskLevel Risk, string Description, string Consequences);

/// <summary>A catalogue entry that is actually installed on this PC.</summary>
public sealed record InstalledApp(DebloatApp Definition, string PackageName, string PackageFullName);

public enum RemovalOutcome { Removed, Skipped, Failed }

public sealed record RemovalResult(string PackageName, RemovalOutcome Outcome, string Message);
