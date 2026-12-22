namespace VoidBloat.Core.Tweaks;

/// <summary>
/// Named presets that simply pre-select tweaks. A profile never applies anything by itself:
/// the user always reviews the exact changes before applying.
/// Profiles never include Advanced tweaks – those must be ticked deliberately.
/// (The 'Minimal Windows' profile arrives together with the Debloat integration.)
/// </summary>
public static class TweakProfiles
{
    public static IReadOnlyList<string> Names { get; } = new[] { "Essential", "Balanced", "Privacy", "Performance", "Gaming" };

    public static IReadOnlySet<string> GetTweakIds(string profile) => profile switch
    {
        // All Safe tweaks except purely visual preferences (those are a matter of taste).
        "Essential" => Set(TweakCatalog.All
            .Where(t => t.Risk == RiskLevel.Safe && t.Category != TweakCategory.Interface)
            .Select(t => t.Id).ToArray()),

        "Balanced" => Set("privacy.advertising-id", "privacy.tailored-experiences", "privacy.app-launch-tracking",
                          "privacy.suggested-content", "privacy.web-search", "privacy.lockscreen-ads", "privacy.welcome-prompts",
                          "gaming.game-mode", "perf.startup-delay", "ui.file-extensions"),

        "Privacy" => Set(TweakCatalog.All
            .Where(t => t.Category == TweakCategory.Privacy && t.Risk != RiskLevel.Advanced)
            .Select(t => t.Id)
            .Concat(new[] { "services.diagtrack", "updates.delivery-optimization" }).ToArray()),

        "Performance" => Set("perf.transparency", "perf.animations", "perf.startup-delay", "perf.menu-delay",
                             "gaming.game-mode", "gaming.game-dvr"),

        "Gaming" => Set("gaming.game-mode", "gaming.game-dvr", "gaming.game-bar-controller", "gaming.pointer-precision",
                        "gaming.sticky-keys", "perf.transparency"),

        _ => new HashSet<string>(),
    };

    private static HashSet<string> Set(params string[] ids) => new(ids);
}
