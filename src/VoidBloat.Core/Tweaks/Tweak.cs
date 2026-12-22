using VoidBloat.Core.Reg;

namespace VoidBloat.Core.Tweaks;

public enum TweakCategory { Privacy, Performance, Gaming, Interface, Network, Services, Updates }

public enum RiskLevel { Safe, Moderate, Advanced }

/// <summary>One registry value that a tweak sets.</summary>
/// <param name="RequireExistingKey">
/// When true the change is skipped (not applicable) if the key does not exist.
/// Used for services so we never create bogus service keys.
/// </param>
public sealed record RegistryChange(
    RegHive Hive, string SubKey, string Name, RegValue Desired, bool RequireExistingKey = false)
{
    public string Path => $"{(Hive == RegHive.CurrentUser ? "HKCU" : "HKLM")}\\{SubKey}\\{Name}";
}

/// <summary>A user-facing optimisation. Every tweak is a set of reversible registry changes.</summary>
public sealed record Tweak(
    string Id,
    string Name,
    string Description,
    string Consequences,
    TweakCategory Category,
    RiskLevel Risk,
    IReadOnlyList<RegistryChange> Changes)
{
    /// <summary>True if any change writes to HKLM (needs an elevated process).</summary>
    public bool RequiresAdmin => Changes.Any(c => c.Hive == RegHive.LocalMachine);
}
